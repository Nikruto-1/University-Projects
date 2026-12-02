"""Offline provider-contract tests. Test events are synthetic and never exposed as live prices."""
import asyncio, json, os
from unittest.mock import patch
from fastapi import HTTPException
import live

checks=[]
def check(n,x):
    if not x:raise AssertionError(n)
    checks.append(n)

async def run():
    check('symbols normalized and deduplicated',live.parse_symbols('aapl,MSFT,aapl')==['AAPL','MSFT'])
    for bad in ['',"AAPL';DROP",','.join('T'+str(i) for i in range(11))]:
        try:live.parse_symbols(bad);check('bad symbol rejected '+bad,False)
        except HTTPException as e:check('bad symbol rejected',e.status_code==422)
    valid={'s':'AAPL','p':120.5,'t':1700000000000,'v':10}
    check('provider event mapping',live.normalize_trade(valid)['price']==120.5)
    for change in [{'p':float('nan')},{'p':-1},{'v':-2},{'t':0},{'s':'<script>'}]:check('invalid event rejected',live.normalize_trade(valid|change) is None)
    check('missing event rejected',live.normalize_trade({}) is None)
    class Socket:
        def __init__(self):self.sent=[];self.inbox=asyncio.Queue()
        async def send(self,s):self.sent.append(json.loads(s))
        async def recv(self):return await self.inbox.get()
    socket=Socket();connections=[]
    class Context:
        async def __aenter__(self):connections.append(1);return socket
        async def __aexit__(self,*args):return False
    hub=live.LiveHub()
    with patch.object(live,'connect',lambda *a,**kw:Context()):
        i,q=await hub.add(['AAPL']);j,q2=await hub.add(['MSFT'])
        await asyncio.sleep(.05)
        await socket.inbox.put(json.dumps({'type':'trade','data':[valid,valid|{'s':'MSFT'}]}))
        await asyncio.sleep(.05)
        a=[];b=[]
        while not q.empty():a.append(q.get_nowait())
        while not q2.empty():b.append(q2.get_nowait())
        check('single shared upstream',len(connections)==1)
        check('subscriptions multiplexed',{r['symbol'] for r in socket.sent if r['type']=='subscribe'}=={'AAPL','MSFT'})
        check('client A receives only AAPL',[r['symbol'] for r in a if r['type']=='trade']==['AAPL'])
        check('client B receives only MSFT',[r['symbol'] for r in b if r['type']=='trade']==['MSFT'])
        await hub.remove(i);await hub.remove(j);await asyncio.wait_for(hub.task,2)
        check('disconnect releases clients',not hub.clients)
    with patch.dict(os.environ,{'FINNHUB_API_KEY':''}):
        check('missing-key status',(await live.config())['configured'] is False)
        try:await live.snapshot('AAPL');check('missing key rejected',False)
        except HTTPException as e:check('missing key rejected',e.status_code==503)
    secret='synthetic-private-key-never-send'
    class Response:
        status_code=200
        def json(self):return {'c':120.5,'t':1700000000,'pc':119}
    class Client:
        async def __aenter__(self):return self
        async def __aexit__(self,*a):return False
        async def get(self,url,params,headers):
            check('server auth header',headers['X-Finnhub-Token']==secret)
            check('key absent from REST URL',secret not in url)
            return Response()
    live.quote_cache.clear()
    with patch.dict(os.environ,{'FINNHUB_API_KEY':secret}),patch.object(live.httpx,'AsyncClient',lambda **kw:Client()):
        result=await live.snapshot('AAPL');check('REST snapshot normalized',result['type']=='snapshot' and result['price']==120.5)
        check('key never serialized',secret not in json.dumps(result))
        again=await live.snapshot('AAPL');check('snapshot cache',result==again)
    out={'passed':len(checks),'checks':checks,'provider_live_test':False,'note':'Synthetic contract fixtures; actual Finnhub authentication and live trades require the user key.'}
    (live.ROOT/'results/live-verification.json').write_text(json.dumps(out,ensure_ascii=False,indent=2),'utf-8');print(json.dumps({'passed':len(checks),'real_provider':'separate verification; these tests use isolated fixtures'}))

if __name__=='__main__':asyncio.run(run())
