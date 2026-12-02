"""Reproducible historical research pipeline. No live quotes or trading execution."""
from pathlib import Path
import argparse, hashlib, json, os, platform, time, urllib.request, zipfile, shutil
import duckdb, joblib, numpy as np, pandas as pd
from sklearn.pipeline import make_pipeline
from sklearn.preprocessing import StandardScaler
from sklearn.linear_model import LogisticRegression
from sklearn.ensemble import RandomForestClassifier
from sklearn.metrics import accuracy_score, balanced_accuracy_score, roc_auc_score, brier_score_loss, log_loss, confusion_matrix

ROOT=Path(__file__).resolve().parent
SOURCE='https://www.kaggle.com/api/v1/datasets/download/darkmatternet/s-and-p-500-stocks-25-years-of-data-updated-daily?datasetVersionNumber=246'
LAKE=ROOT/'data/lake-v246'
FEATURE_PATH=ROOT/'data/features-v246.parquet'
PREDICTION_PATH=ROOT/'data/predictions-v246.parquet'
YEARS=[2020,2022,2025]
TEST_YEAR=2025
FEATURES=['return_1','return_5','return_10','return_20','volatility_5','volatility_20','ma_gap_5','ma_gap_20','intraday_return','daily_range','volume_ratio_20']
NAMES={'baseline':'Базова частота','logistic':'Логістична регресія','forest':'Випадковий ліс'}

def write_json(path,obj):
    path.parent.mkdir(parents=True,exist_ok=True)
    path.write_text(json.dumps(obj,ensure_ascii=False,indent=2,allow_nan=False),encoding='utf-8')

def build_features(frame):
    parts=[]
    for symbol,g in frame.groupby('symbol',sort=True):
        g=g.sort_values('date').copy(); c=g.close; r=c.pct_change(fill_method=None)
        for n in [1,5,10,20]:g[f'return_{n}']=c.pct_change(n,fill_method=None)
        for n in [5,20]:
            g[f'volatility_{n}']=r.rolling(n,min_periods=n).std(ddof=1)
            g[f'ma_gap_{n}']=c/c.rolling(n,min_periods=n).mean()-1
        g['intraday_return']=c/g.open-1;g['daily_range']=(g.high-g.low)/c
        g['volume_ratio_20']=g.volume/g.volume.rolling(20,min_periods=20).mean()-1
        g['target_date']=g.date.shift(-1);g['next_return']=c.shift(-1)/c-1
        g['target']=(g.next_return>0).astype('int8')
        # Last row has unknown future target; it remains available for an unscored forecast.
        g.loc[g.next_return.isna(),'target']=-1
        parts.append(g)
    return pd.concat(parts,ignore_index=True).replace([np.inf,-np.inf],np.nan).dropna(subset=FEATURES).sort_values(['date','symbol']).reset_index(drop=True)

def models():
    return {'logistic':make_pipeline(StandardScaler(),LogisticRegression(C=1,max_iter=400,random_state=42)),
            'forest':RandomForestClassifier(n_estimators=100,max_depth=8,min_samples_leaf=100,max_features='sqrt',n_jobs=min(4,os.cpu_count() or 1),random_state=42)}

def metrics(y,p):
    pred=(p>=.5).astype(int)
    return {'accuracy':float(accuracy_score(y,pred)),'balanced_accuracy':float(balanced_accuracy_score(y,pred)),
            'roc_auc':float(roc_auc_score(y,p)) if len(np.unique(y))==2 else None,
            'brier':float(brier_score_loss(y,p)),'log_loss':float(log_loss(y,p,labels=[0,1])),
            'confusion':confusion_matrix(y,pred,labels=[0,1]).tolist(),'rows':len(y),'up_rate':float(np.mean(y))}

def run(raw_path=None):
    for d in ['data/raw','data/lake-v246','models','results']: (ROOT/d).mkdir(parents=True,exist_ok=True)
    raw=ROOT/'data/raw/sp500-v246.csv'
    if raw_path:raw.write_bytes(Path(raw_path).read_bytes())
    elif not raw.exists():
        archive=ROOT/'data/raw/kaggle-v246.zip';urllib.request.urlretrieve(SOURCE,archive)
        with zipfile.ZipFile(archive) as z:
            name=next(x for x in z.namelist() if x.endswith('sp500_stocks.csv'))
            with z.open(name) as src,raw.open('wb') as dst:shutil.copyfileobj(src,dst)
            name=next(x for x in z.namelist() if x.endswith('sp500_companies.csv'))
            with z.open(name) as src,(ROOT/'data/companies.csv').open('wb') as dst:shutil.copyfileobj(src,dst)
    raw_df=pd.read_csv(raw,parse_dates=['date']).rename(columns={'Name':'symbol'})
    before=len(raw_df);missing=raw_df.isna().sum().to_dict();dup=int(raw_df.duplicated(['symbol','date']).sum())
    df=raw_df.drop_duplicates(['symbol','date']).dropna(subset=['date','symbol','open','high','low','close','volume']).copy()
    # Adjusted prices contain machine-precision differences at equal OHLC levels.
    # Preserve them without rewriting prices; reject material inconsistencies only.
    tolerance=df[['open','high','low','close']].abs().max(axis=1).clip(lower=1)*1e-8
    strict=(df.high>=df[['open','close','low']].max(axis=1))&(df.low<=df[['open','close','high']].min(axis=1))
    valid=(df[['open','high','low','close']]>0).all(axis=1)&(df.volume>=0)&(df.high>=df.low)&(df.high+tolerance>=df[['open','close','low']].max(axis=1))&(df.low-tolerance<=df[['open','close','high']].min(axis=1))
    rounding_only=int((valid&~strict).sum())
    invalid=int((~valid).sum());df=df.loc[valid].sort_values(['symbol','date']).reset_index(drop=True)
    t=time.perf_counter()
    for year,g in df.groupby(df.date.dt.year):
        dest=LAKE/f'year={year}';dest.mkdir(exist_ok=True)
        g.to_parquet(dest/'prices.parquet',index=False,compression='zstd',row_group_size=32768)
    feature_df=build_features(df);feature_df.to_parquet(FEATURE_PATH,index=False,compression='zstd')
    etl_seconds=time.perf_counter()-t
    con=duckdb.connect();con.execute('SET threads=4')
    timings={}
    csv_sql="SELECT symbol,count(*) n,avg(close) mean_close FROM read_csv_auto(?) WHERE date >= DATE '2025-01-01' GROUP BY symbol ORDER BY symbol"
    par_sql="SELECT symbol,count(*) n,avg(close) mean_close FROM read_parquet(?, hive_partitioning=true) WHERE year=2025 GROUP BY symbol ORDER BY symbol"
    # Compare identical valid rows, avoiding unfair raw-CSV null filtering differences.
    clean_csv=ROOT/'data/raw/clean-v246.csv';df.to_csv(clean_csv,index=False)
    outputs={}
    for name,query,path in [('csv',csv_sql,str(clean_csv)),('parquet',par_sql,str(LAKE/'*/*.parquet'))]:
        if name=='csv':query=query.replace("date >= DATE '2025-01-01'","date >= DATE '2025-01-01' AND date < DATE '2026-01-01'")
        con.execute(query,[path]).fetchall();ts=[]
        for _ in range(7):
            start=time.perf_counter();out=con.execute(query,[path]).fetchall();ts.append((time.perf_counter()-start)*1000)
        outputs[name]=out;timings[name]={'median_ms':float(np.median(ts)),'p95_ms':float(np.percentile(ts,95)),'runs':ts}
    assert [r[:2] for r in outputs['csv']]==[r[:2] for r in outputs['parquet']]
    assert np.allclose([r[2] for r in outputs['csv']],[r[2] for r in outputs['parquet']],rtol=1e-12)
    plan=con.execute("EXPLAIN SELECT symbol,date,close FROM read_parquet(?,hive_partitioning=true) WHERE year=2025 AND symbol='AAPL'",[str(LAKE/'*/*.parquet')]).fetchall()
    (ROOT/'results/query-plan.txt').write_text('\n'.join(str(x[1]) for x in plan),'utf-8')
    con.close()
    scored=feature_df.loc[feature_df.target>=0].copy();folds=[];predictions=[]
    for year in YEARS:
        begin=pd.Timestamp(f'{year}-01-01');end=pd.Timestamp(f'{year+1}-01-01')
        train=scored.loc[(scored.date>=pd.Timestamp(f'{year-5}-01-01'))&(scored.date<begin)&(scored.target_date<begin)]
        test=scored.loc[(scored.date>=begin)&(scored.date<end)&(scored.target_date<end)]
        assert train.target_date.max()<test.date.min()
        x=train[FEATURES].to_numpy();xt=test[FEATURES].to_numpy();y=test.target.to_numpy();prior=float(train.target.mean())
        fold={'year':year,'role':'test' if year==TEST_YEAR else 'development','train_rows':len(train),'test_rows':len(test),'train_start':str(train.date.min().date()),
              'train_last_feature_date':str(train.date.max().date()),'train_last_target_date':str(train.target_date.max().date()),
              'test_start':str(test.date.min().date()),'test_end':str(test.date.max().date()),'models':{}}
        model_set=models()
        for name in ['baseline','logistic','forest']:
            start=time.perf_counter()
            if name=='baseline':p=np.full(len(test),prior);fitted=None
            else:
                fitted=model_set[name].fit(x,train.target.to_numpy());p=fitted.predict_proba(xt)[:,1]
            fit_seconds=time.perf_counter()-start
            fold['models'][name]={**metrics(y,p),'fit_predict_seconds':fit_seconds}
            if year==TEST_YEAR:
                if fitted is not None:joblib.dump(fitted,ROOT/f'models/{name}.joblib')
                out=test[['date','symbol','target_date','close','next_return','target']].copy();out['model']=name;out['probability']=p;predictions.append(out)
        if year==TEST_YEAR:write_json(ROOT/'models/manifest.json',{'trained_before':f'{TEST_YEAR}-01-01','training_start':fold['train_start'],'training_target_max':fold['train_last_target_date'],'prior':prior,'features':FEATURES,'seed':42,'model_parameters':{k:v.get_params() for k,v in model_set.items() if k=='forest'}})
        folds.append(fold)
    pd.concat(predictions,ignore_index=True).to_parquet(PREDICTION_PATH,index=False,compression='zstd')
    # Paired moving-block bootstrap over trading-date aggregates, not independent stock rows.
    pp=predictions[0][['date','target']].copy();yy=pp.target.to_numpy()
    daily={}
    for name,part in zip(['baseline','logistic','forest'],predictions):
        daily[name]=pd.DataFrame({'date':part.date,'correct':((part.probability.to_numpy()>=.5)==yy).astype(float)}).groupby('date').correct.mean()
    rng=np.random.default_rng(42);n=len(daily['baseline']);intervals={}
    for name in ['logistic','forest']:
        delta=(daily[name]-daily['baseline']).to_numpy();boot=[]
        for _ in range(1000):
            starts=rng.integers(0,n,size=int(np.ceil(n/5)));idx=np.concatenate([(s+np.arange(5))%n for s in starts])[:n];boot.append(float(delta[idx].mean()))
        intervals[name]={'daily_macro_accuracy_delta':float(delta.mean()),'ci95':np.quantile(boot,[.025,.975]).tolist(),'block_sessions':5,'repetitions':1000}
    summary={'source':SOURCE,'source_sha256':hashlib.sha256(raw.read_bytes()).hexdigest(),'archive_period':[str(df.date.min().date()),str(df.date.max().date())],
             'raw_rows':before,'clean_rows':len(df),'symbols':int(df.symbol.nunique()),'missing':{k:int(v) for k,v in missing.items()},'duplicate_keys':dup,'invalid_ohlcv_rows':invalid,
             'removed_rows':before-len(df),'rounding_only_preserved':rounding_only,'ohlc_relative_tolerance':1e-8,'feature_rows':len(feature_df),'features':FEATURES,'etl_seconds':etl_seconds,
             'csv_bytes':clean_csv.stat().st_size,'parquet_bytes':sum(p.stat().st_size for p in LAKE.rglob('*.parquet')),
             'query_timings':timings,'folds':folds,'bootstrap':intervals,'test_year':TEST_YEAR,'dataset_version':246,'training_window_years':5,
             'environment':{'python':platform.python_version(),'cpu':platform.processor(),'logical_cpus':os.cpu_count(),'duckdb':duckdb.__version__},
             'limitations':['Pinned Kaggle snapshot v246, not live quotes','Current membership introduces survivorship bias','Corporate-action adjustment not independently verified; not point-in-time prices','Single-node parallel processing, not a distributed cluster','No investment recommendations or profit claims','No hyperparameter selection on the 2025 test set']}
    write_json(ROOT/'results/experiment.json',summary)
    catalog=df.groupby('symbol').agg(start=('date','min'),end=('date','max'),rows=('date','size')).reset_index();catalog['start']=catalog.start.dt.strftime('%Y-%m-%d');catalog['end']=catalog.end.dt.strftime('%Y-%m-%d')
    companies_path=ROOT/'data/companies.csv'
    if companies_path.exists():
        companies=pd.read_csv(companies_path);catalog=catalog.merge(companies[['symbol','company','sector']],on='symbol',how='left');catalog=catalog.fillna('Не вказано')
    write_json(ROOT/'data/catalog.json',catalog.to_dict('records'))
    print(json.dumps({k:summary[k] for k in ['raw_rows','clean_rows','symbols','feature_rows','archive_period']},indent=2))
    for f in folds:print(f['year'],{k:round(v['balanced_accuracy'],4) for k,v in f['models'].items()})

if __name__=='__main__':
    ap=argparse.ArgumentParser();ap.add_argument('--raw');args=ap.parse_args();run(args.raw)
