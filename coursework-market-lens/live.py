"""Optional Finnhub adapter: a single shared upstream WebSocket, server-side key."""
import asyncio, json, math, os, re, time
from contextlib import suppress
from datetime import datetime, timezone
from urllib.parse import quote
import httpx
from dotenv import load_dotenv
from fastapi import APIRouter, HTTPException, Request
from fastapi.responses import StreamingResponse
from websockets.asyncio.client import connect
from pipeline import ROOT

load_dotenv(ROOT/'.env',override=False)
router=APIRouter(prefix='/api/live')
def key():return os.getenv('FINNHUB_API_KEY','').strip()
def parse_symbols(raw):
    values=list(dict.fromkeys(x.strip().upper() for x in raw.split(',') if x.strip()))
    if not 1<=len(values)<=10 or any(not re.fullmatch(r'[A-Z][A-Z0-9.\-]{0,11}',s) for s in values):
        raise HTTPException(422,'Вкажіть від 1 до 10 біржових тикерів, наприклад AAPL,MSFT,NVDA')
    return values

def normalize_trade(item):
    try:
        symbol=str(item['s']);price=float(item['p']);stamp=int(item['t']);volume=float(item.get('v',0))
        if not re.fullmatch(r'[A-Z][A-Z0-9.\-]{0,11}',symbol) or not math.isfinite(price) or price<=0 or not math.isfinite(volume) or volume<0 or stamp<=0:return None
        return {'type':'trade','symbol':symbol,'price':price,'volume':volume,'timestamp_ms':stamp,
                'timestamp_utc':datetime.fromtimestamp(stamp/1000,timezone.utc).isoformat(),'received_ms':int(time.time()*1000),'source':'Finnhub'}
    except (ValueError,TypeError,KeyError,OverflowError,OSError):return None

class LiveHub:
    def __init__(self):
        self.clients={};self.task=None;self.lock=asyncio.Lock();self.changed=asyncio.Event();self.counter=0
    async def add(self,symbols):
        async with self.lock:
            union=set(symbols).union(*(s for s,q in self.clients.values()))
            if len(union)>40 or len(self.clients)>=20:raise HTTPException(429,'Досягнуто локальний ліміт підписок. Зупиніть зайві вкладки.')
            self.counter+=1;ident=self.counter;q=asyncio.Queue(maxsize=200);self.clients[ident]=(set(symbols),q);self.changed.set()
            if self.task is None or self.task.done():self.task=asyncio.create_task(self.run())
            return ident,q
    async def remove(self,ident):
        async with self.lock:self.clients.pop(ident,None);self.changed.set()
    def broadcast(self,event):
        for symbols,q in list(self.clients.values()):
            if event['type']=='trade' and event['symbol'] not in symbols:continue
            if q.full():
                with suppress(asyncio.QueueEmpty):q.get_nowait()
            q.put_nowait(event)
    async def run(self):
        retries=0
        while self.clients:
            try:
                # Finnhub specifies token in the WebSocket URL. Never return or log this URL.
                async with connect('wss://ws.finnhub.io?token='+quote(key(),safe=''),open_timeout=15,ping_interval=20,max_size=1_000_000) as ws:
                    active=set();self.broadcast({'type':'status','status':'connected','message':'З’єднано з Finnhub; очікуємо біржові події.'})
                    while self.clients:
                        desired=set().union(*(s for s,q in self.clients.values()))
                        for symbol in active-desired:await ws.send(json.dumps({'type':'unsubscribe','symbol':symbol}))
                        for symbol in desired-active:await ws.send(json.dumps({'type':'subscribe','symbol':symbol}))
                        active=desired;self.changed.clear()
                        receive=asyncio.create_task(ws.recv());change=asyncio.create_task(self.changed.wait())
                        done,pending=await asyncio.wait([receive,change],timeout=15,return_when=asyncio.FIRST_COMPLETED)
                        for task in pending:task.cancel()
                        await asyncio.gather(*pending,return_exceptions=True)
                        if receive in done:
                            payload=json.loads(receive.result())
                            if payload.get('type')=='error':
                                self.broadcast({'type':'status','status':'error','message':'Провайдер відхилив запит. Перевірте ключ, тариф і доступ до тикера.'});return
                            if payload.get('type')=='trade':
                                retries=0
                                for item in payload.get('data',[]):
                                    trade=normalize_trade(item)
                                    if trade:self.broadcast(trade)
            except asyncio.CancelledError:raise
            except Exception:
                retries+=1
                if retries>4:
                    self.broadcast({'type':'status','status':'error','message':'Потік недоступний. Перевірте мережу або ключ і підключіться повторно.'});return
                self.broadcast({'type':'status','status':'reconnecting','message':'З’єднання перервано. Повторне підключення…'})
                try:await asyncio.wait_for(self.changed.wait(),timeout=min(2**retries,30))
                except asyncio.TimeoutError:pass

hub=LiveHub();quote_lock=asyncio.Lock();quote_cache={};last_call=0.

@router.get('/config')
async def config():return {'configured':bool(key()),'provider':'Finnhub','stream':'WebSocket → server → SSE','max_symbols':10,'note':'Доступність та затримка залежать від ринку, тарифу й активності торгів. Показується час самої біржової події.'}

@router.get('/quote')
async def snapshot(symbol:str='AAPL'):
    global last_call
    symbol=parse_symbols(symbol)[0]
    if not key():raise HTTPException(503,'Ключ Finnhub не налаштовано. Додайте FINNHUB_API_KEY до локального .env і перезапустіть сервер.')
    async with quote_lock:
        cached=quote_cache.get(symbol)
        if cached and time.monotonic()-cached[0]<15:return cached[1]
        await asyncio.sleep(max(0,1.3-(time.monotonic()-last_call)));last_call=time.monotonic()
        try:
            async with httpx.AsyncClient(timeout=12) as client:
                response=await client.get('https://finnhub.io/api/v1/quote',params={'symbol':symbol},headers={'X-Finnhub-Token':key()})
            if response.status_code==429:raise HTTPException(429,'Ліміт запитів Finnhub. Спробуйте пізніше.')
            if response.status_code in [401,403]:raise HTTPException(502,'Finnhub не дозволив доступ. Перевірте ключ і тариф.')
            if response.status_code!=200:raise HTTPException(502,'Сервіс котирувань тимчасово недоступний.')
            d=response.json();event=normalize_trade({'s':symbol,'p':d.get('c'),'t':int(d.get('t',0))*1000,'v':0})
            if event is None:raise HTTPException(404,'Провайдер не повернув котирування для цього тикера.')
            event['type']='snapshot';event['previous_close']=float(d['pc']) if d.get('pc') else None
            quote_cache[symbol]=(time.monotonic(),event);return event
        except HTTPException:raise
        except Exception:raise HTTPException(502,'Не вдалося прочитати котирування Finnhub. Перевірте мережу.') from None

@router.get('/stream')
async def stream(request:Request,symbols:str='AAPL,MSFT,NVDA'):
    values=parse_symbols(symbols)
    if not key():raise HTTPException(503,'Ключ Finnhub не налаштовано')
    ident,q=await hub.add(values)
    async def events():
        try:
            yield 'data: '+json.dumps({'type':'status','status':'connecting','message':'Підключення до потоку…'},ensure_ascii=False)+'\n\n'
            while not await request.is_disconnected():
                try:
                    item=await asyncio.wait_for(q.get(),timeout=15)
                    yield 'data: '+json.dumps(item,ensure_ascii=False,allow_nan=False)+'\n\n'
                    if item.get('status')=='error':break
                except asyncio.TimeoutError:yield ': keepalive\n\n'
        finally:await hub.remove(ident)
    return StreamingResponse(events(),media_type='text/event-stream',headers={'Cache-Control':'no-cache','X-Accel-Buffering':'no'})
