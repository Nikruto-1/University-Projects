from datetime import date
from pathlib import Path
import json, time
import duckdb, joblib, numpy as np
from fastapi import FastAPI, HTTPException, Query
from fastapi.responses import FileResponse
from fastapi.staticfiles import StaticFiles
from pipeline import ROOT, FEATURES, NAMES, LAKE, FEATURE_PATH

app=FastAPI(title='Market Lens',version='1.0.0')
from live import router as live_router
app.include_router(live_router)
catalog=json.loads((ROOT/'data/catalog.json').read_text('utf-8')) if (ROOT/'data/catalog.json').exists() else []
symbols={r['symbol'] for r in catalog}
manifest=json.loads((ROOT/'models/manifest.json').read_text('utf-8')) if (ROOT/'models/manifest.json').exists() else {}
estimators={n:joblib.load(ROOT/f'models/{n}.joblib') for n in ['logistic','forest'] if (ROOT/f'models/{n}.joblib').exists()}
experiment_info=json.loads((ROOT/'results/experiment.json').read_text('utf-8')) if (ROOT/'results/experiment.json').exists() else {}

@app.get('/api/catalog')
def get_catalog():return {'symbols':catalog,'models':NAMES,'feature_names':FEATURES,'period':experiment_info.get('archive_period',[]),'forecast_start':manifest.get('trained_before'),'dataset_version':experiment_info.get('dataset_version')}

@app.get('/api/health')
def health():return {'status':'ok' if len(estimators)==2 and len(symbols)>0 else 'not_prepared','symbols':len(symbols),'models':len(estimators)}

@app.get('/api/experiments')
def experiment():
    p=ROOT/'results/experiment.json'
    if not p.exists():raise HTTPException(503,'Спочатку виконайте pipeline.py')
    return json.loads(p.read_text('utf-8'))

@app.get('/api/analyze')
def analyze(symbol:str='AAPL',asof:date|None=None,window:int=Query(252,ge=30,le=7000),model:str='logistic'):
    start=time.perf_counter();symbol=symbol.upper()
    if symbol not in symbols:raise HTTPException(404,'Тикер відсутній у каталозі')
    if model not in NAMES:raise HTTPException(422,'Невідомий метод')
    low=date.fromisoformat(manifest['trained_before']);high=date.fromisoformat(experiment_info['archive_period'][1]);asof=asof or high
    if not low<=asof<=high:raise HTTPException(422,f'Дата прогнозу має належати періоду {low.isoformat()}–{high.isoformat()}')
    with duckdb.connect() as con:
        con.execute('SET threads=2')
        prices=con.execute("SELECT date,open,high,low,close,volume FROM read_parquet(?,hive_partitioning=true) WHERE symbol=? AND date<=? ORDER BY date DESC LIMIT ?",[str(LAKE/'*/*.parquet'),symbol,asof,window]).fetchdf().sort_values('date')
        row=con.execute('SELECT * FROM read_parquet(?) WHERE symbol=? AND date<=? ORDER BY date DESC LIMIT 1',[str(FEATURE_PATH),symbol,asof]).fetchdf()
    if prices.empty or row.empty:raise HTTPException(422,'Недостатньо історії для обраної дати')
    if str(row.date.iloc[0].date())<manifest['trained_before']:raise HTTPException(422,'Дата передує незалежному періоду прогнозування')
    x=row[FEATURES].to_numpy()
    p=float(manifest['prior']) if model=='baseline' else float(estimators[model].predict_proba(x)[0,1])
    returns=prices.close.pct_change(fill_method=None).dropna()
    close=prices.close.to_numpy();drawdown=close/np.maximum.accumulate(close)-1
    feature_values={f:float(row[f].iloc[0]) for f in FEATURES}
    explanation=[]
    if model=='logistic':
        scaler,clf=estimators[model].steps[0][1],estimators[model].steps[1][1]
        contributions=scaler.transform(x)[0]*clf.coef_[0]
        explanation=sorted([{'feature':f,'contribution':float(v),'value':feature_values[f]} for f,v in zip(FEATURES,contributions)],key=lambda r:abs(r['contribution']),reverse=True)
    target_date=row.target_date.iloc[0];known=not np.isnan(float(row.next_return.iloc[0]))
    result={'symbol':symbol,'requested_date':asof.isoformat(),'feature_date':str(row.date.iloc[0].date()),'model':model,'model_name':NAMES[model],
            'probability_up':p,'direction':'Зростання' if p>=.5 else 'Не зростання','threshold':.5,'trained_before':manifest['trained_before'],
            'actual_next_date':None if not known else str(target_date.date()),'actual_next_return':None if not known else float(row.next_return.iloc[0]),
            'actual_up':None if not known else bool(row.target.iloc[0]),'features':feature_values,'explanation':explanation,
            'statistics':{'observations':len(prices),'period_return':float(close[-1]/close[0]-1),'annualized_volatility':float(returns.std(ddof=1)*np.sqrt(252)),
                          'max_drawdown':float(drawdown.min()),'last_close':float(close[-1]),'average_volume':float(prices.volume.mean())},
            'bars':[{'date':str(r.date.date()),'open':float(r.open),'high':float(r.high),'low':float(r.low),'close':float(r.close),'volume':int(r.volume)} for r in prices.itertuples()],
            'elapsed_ms':(time.perf_counter()-start)*1000,
            'notice':'Історичний дослідницький прогноз після закриття сесії. Фактичний наступний результат показаний окремо та не є входом моделі.'}
    return result

@app.get('/')
def index():return FileResponse(ROOT/'web/index.html')
app.mount('/static',StaticFiles(directory=ROOT/'web'),name='static')
