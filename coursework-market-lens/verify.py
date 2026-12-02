"""Independent numerical, temporal and HTTP checks against the saved research run."""
import json, math, sys
from pathlib import Path
import httpx, joblib, numpy as np, pandas as pd
from pipeline import ROOT, FEATURES, build_features, LAKE, FEATURE_PATH, PREDICTION_PATH

checks=[]
def check(name,condition):
    if not bool(condition):raise AssertionError(name)
    checks.append(name)

df=pd.read_parquet(FEATURE_PATH);pred=pd.read_parquet(PREDICTION_PATH);exp=json.loads((ROOT/'results/experiment.json').read_text('utf-8'))
check('unique feature keys',not df.duplicated(['symbol','date']).any())
check('finite features',np.isfinite(df[FEATURES].to_numpy()).all())
check('nonnegative ranges',(df.daily_range>=0).all())
check('every known label occurs later',(df.loc[df.target>=0].target_date>df.loc[df.target>=0].date).all())
for f in exp['folds']:check('purged chronological boundary '+str(f['year']),f['train_last_target_date']<f['test_start'])
raw=pd.read_parquet(LAKE/'year=2024/prices.parquet');symbol=raw.loc[raw.symbol=='AAPL'].copy()
full=build_features(symbol);cut=symbol.date.sort_values().iloc[150];prefix=build_features(symbol[symbol.date<=cut]);merged=prefix.merge(full,on=['symbol','date'],suffixes=('_prefix','_full'))
for feature in FEATURES:check('future prefix invariance '+feature,np.allclose(merged[feature+'_prefix'],merged[feature+'_full']))
row=full.iloc[100];hist=symbol[symbol.date<=row.date].sort_values('date')
for n in [1,5,10,20]:check('independent return '+str(n),math.isclose(row[f'return_{n}'],hist.close.iloc[-1]/hist.close.iloc[-1-n]-1,rel_tol=1e-12,abs_tol=1e-12))
train=df.loc[(df.target>=0)&(df.date>='2020-01-01')&(df.date<'2025-01-01')&(df.target_date<'2025-01-01')]
scaler=joblib.load(ROOT/'models/logistic.joblib').steps[0][1]
check('scaler only train data',np.allclose(scaler.mean_,train[FEATURES].mean().to_numpy(),rtol=1e-10,atol=1e-12))
for name,g in pred.groupby('model'):
    y=g.target.to_numpy();p=g.probability.to_numpy();z=p>=.5;stored=exp['folds'][-1]['models'][name]
    tp=int(((y==1)&z).sum());tn=int(((y==0)&~z).sum());fp=int(((y==0)&z).sum());fn=int(((y==1)&~z).sum())
    check(name+' confusion',stored['confusion']==[[tn,fp],[fn,tp]])
    check(name+' accuracy',abs(stored['accuracy']-(tp+tn)/len(y))<1e-12)
    check(name+' balanced accuracy',abs(stored['balanced_accuracy']-.5*(tp/(tp+fn)+tn/(tn+fp)))<1e-12)
    check(name+' Brier',abs(stored['brier']-np.mean((p-y)**2))<1e-12)
    clipped=np.clip(p,np.finfo(float).eps,1-np.finfo(float).eps)
    check(name+' log loss',abs(stored['log_loss']-np.mean(-y*np.log(clipped)-(1-y)*np.log(1-clipped)))<1e-12)
    ranks=pd.Series(p).rank(method='average').to_numpy();n1=int(y.sum());n0=len(y)-n1;auc=(ranks[y==1].sum()-n1*(n1+1)/2)/(n1*n0)
    check(name+' independent rank AUC',abs(stored['roc_auc']-auc)<1e-12)
    check(name+' probabilities finite',np.isfinite(p).all() and (p>=0).all() and (p<=1).all())

base=sys.argv[1] if len(sys.argv)>1 else 'http://127.0.0.1:5092'
with httpx.Client(base_url=base,timeout=30) as c:
    check('homepage',c.get('/').status_code==200)
    check('health',c.get('/api/health').json()['status']=='ok')
    check('catalog',len(c.get('/api/catalog').json()['symbols'])==exp['symbols'])
    check('experiments',c.get('/api/experiments').json()['clean_rows']==exp['clean_rows'])
    for query,status in [('symbol=NO_SUCH_TICKER',404),('symbol=AAPL%27%3Bdrop%20table',404),('model=wrong',422),('asof=2099-01-01',422),('asof=2016-01-01',422),('asof=invalid',422),('window=1',422),('window=50000',422)]:
        check('reject '+query,c.get('/api/analyze?'+query).status_code==status)
    for name in ['baseline','logistic','forest']:
        d=c.get('/api/analyze',params={'symbol':'AAPL','asof':'2025-12-29','model':name}).json()
        check(name+' date ceiling',all(b['date']<=d['feature_date']<=d['requested_date'] for b in d['bars']))
        check(name+' future outcome separated',d['actual_next_date']>d['feature_date'])
        check(name+' bounded score',0<=d['probability_up']<=1)
        if name=='logistic':
            m=joblib.load(ROOT/'models/logistic.joblib');z=m.steps[1][1].intercept_[0]+sum(e['contribution'] for e in d['explanation'])
            check('local explanation reconstructs probability',abs(1/(1+math.exp(-z))-d['probability_up'])<1e-12)
        direct=pred[(pred.symbol=='AAPL')&(pred.date==pd.Timestamp('2025-12-29'))&(pred.model==name)]
        # Last feature of a year is purged from experiment, so use an earlier date for equality.
        d=c.get('/api/analyze',params={'symbol':'AAPL','asof':'2025-12-19','model':name}).json()
        direct=pred[(pred.symbol=='AAPL')&(pred.date==pd.Timestamp('2025-12-19'))&(pred.model==name)]
        check(name+' HTTP equals saved experiment',len(direct)==1 and abs(direct.probability.iloc[0]-d['probability_up'])<1e-12)
    d=c.get('/api/analyze?asof=2025-12-28').json();check('weekend selects past session',d['feature_date']=='2025-12-26')
    d=c.get('/api/analyze?asof=2026-11-30').json();check('final date future unknown',d['actual_next_return'] is None)

out={'passed':len(checks),'checks':checks,'independent':'Direct formulas, Mann–Whitney rank AUC, train-only scaler and feature-prefix invariance','base_url':base}
(ROOT/'results/verification.json').write_text(json.dumps(out,ensure_ascii=False,indent=2),'utf-8');print(json.dumps({'passed':len(checks)},indent=2))
