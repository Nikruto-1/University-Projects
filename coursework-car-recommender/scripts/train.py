"""Reproducible catalogue preparation and grouped price-model experiment.

No buyer behaviour is present: these are price and clustering experiments,
not an evaluation of personal recommendation relevance.
"""
from pathlib import Path
import csv, io, zipfile, json, hashlib, time, sys
import numpy as np
import pandas as pd
import sklearn
from sklearn.compose import ColumnTransformer
from sklearn.preprocessing import OneHotEncoder, StandardScaler
from sklearn.model_selection import GroupShuffleSplit, GroupKFold
from sklearn.base import clone
from sklearn.linear_model import Ridge
from sklearn.ensemble import RandomForestRegressor
from sklearn.cluster import KMeans
from sklearn.metrics import mean_absolute_error, mean_squared_error, r2_score, silhouette_score

ROOT=Path(__file__).resolve().parents[1]
NUM=['year','mileage','engineSize','mpg','tax']
CAT=['brand','model','transmission','fuelType']
FILES={'audi.csv':'Audi','bmw.csv':'BMW','ford.csv':'Ford','hyundi.csv':'Hyundai','merc.csv':'Mercedes-Benz','skoda.csv':'Skoda','toyota.csv':'Toyota','vauxhall.csv':'Vauxhall','vw.csv':'Volkswagen'}
def save(path,obj):
    path.write_text(json.dumps(obj,ensure_ascii=False,allow_nan=False,separators=(',',':')),'utf-8')
def metrics(y,p):
    return dict(mae=float(mean_absolute_error(y,p)),rmse=float(np.sqrt(mean_squared_error(y,p))),r2=float(r2_score(y,p)),medianAbsoluteError=float(np.median(np.abs(y-p))))
def main():
    started=time.perf_counter();source=ROOT/'data/raw/kaggle-uk-cars.zip'
    provenance=json.loads((ROOT/'data/provenance.json').read_text('utf-8'))
    assert hashlib.sha256(source.read_bytes()).hexdigest()==provenance['archive_sha256'],'Unexpected archive'
    rows=[]
    with zipfile.ZipFile(source) as z:
        for file,brand in FILES.items():
            for row in csv.DictReader(io.StringIO(z.read(file).decode('utf-8-sig'))):
                row={k.strip().replace('tax(£)','tax'):v.strip() for k,v in row.items()};row['brand']=brand;rows.append(row)
    frame=pd.DataFrame(rows);raw_count=len(frame);frame=frame.drop_duplicates().copy();duplicates=raw_count-len(frame)
    for c in NUM+['price']:frame[c]=pd.to_numeric(frame[c],errors='coerce')
    finite=np.isfinite(frame[NUM+['price']]).all(axis=1)
    valid=finite & frame.year.between(1980,2020) & frame.price.between(100,300000) & frame.mileage.between(0,1000000) & frame.engineSize.between(.1,8) & frame.mpg.between(1,500) & frame.tax.between(0,3000)
    valid &= frame.transmission.isin(['Manual','Automatic','Semi-Auto']) & frame.fuelType.isin(['Petrol','Diesel','Hybrid','Electric','Other'])
    rejected=len(frame)-int(valid.sum());frame=frame[valid].sort_values(CAT+NUM+['price']).reset_index(drop=True)
    # All observations of the same model/year/engine/fuel/transmission configuration
    # stay together; a random row split would put near-identical configurations on both sides.
    groupcols=['brand','model','year','engineSize','transmission','fuelType']
    groups=frame[groupcols].astype(str).agg('|'.join,axis=1)
    trainval,test=next(GroupShuffleSplit(n_splits=1,test_size=.2,random_state=42).split(frame,groups=groups))
    ti,vi=next(GroupShuffleSplit(n_splits=1,test_size=.2,random_state=43).split(frame.iloc[trainval],groups=groups.iloc[trainval]))
    train,validation=trainval[ti],trainval[vi]
    assert not(set(groups.iloc[train])&set(groups.iloc[validation]) or set(groups.iloc[train])&set(groups.iloc[test]) or set(groups.iloc[validation])&set(groups.iloc[test]))
    preprocessing=ColumnTransformer([('numeric',StandardScaler(),NUM),('category',OneHotEncoder(handle_unknown='ignore',sparse_output=False),CAT)])
    Xtrain=preprocessing.fit_transform(frame.iloc[train]);Xval=preprocessing.transform(frame.iloc[validation]);Xtest=preprocessing.transform(frame.iloc[test])
    y=np.log1p(frame.price.to_numpy());trials=[];fitted={}
    baseline=float(np.median(frame.price.iloc[train]));trials.append(dict(name='Median',validation=metrics(frame.price.iloc[validation],np.full(len(validation),baseline)),trainingSeconds=0))
    for alpha in [10.,100.]:
        t=time.perf_counter();model=Ridge(alpha=alpha).fit(Xtrain,y[train]);name=f'Ridge alpha={alpha:g}';fitted[name]=model
        trials.append(dict(name=name,validation=metrics(frame.price.iloc[validation],np.expm1(model.predict(Xval))),trainingSeconds=time.perf_counter()-t))
    for depth,leaf in [(12,8),(18,5)]:
        t=time.perf_counter();model=RandomForestRegressor(n_estimators=64,max_depth=depth,min_samples_leaf=leaf,max_features=.8,n_jobs=4,random_state=42,bootstrap=True,oob_score=True).fit(Xtrain,y[train]);name=f'Random Forest depth={depth} leaf={leaf}';fitted[name]=model
        trials.append(dict(name=name,validation=metrics(frame.price.iloc[validation],np.expm1(model.predict(Xval))),trainingSeconds=time.perf_counter()-t))
    selected=min([t for t in trials if t['name']!='Median'],key=lambda t:t['validation']['mae'])['name']
    chosen=fitted[selected]
    allX=preprocessing.transform(frame);expected=np.expm1(chosen.predict(allX))
    # Training rows receive out-of-bag estimates rather than fitted in-sample prices.
    if isinstance(chosen,RandomForestRegressor):
        assert np.isfinite(chosen.oob_prediction_).all() and (chosen.oob_prediction_>0).all()
        expected[train]=np.expm1(chosen.oob_prediction_);trainingValuation='out-of-bag'
    else:
        # A training row is priced by a separate model that excluded its whole group.
        for fit,hold in GroupKFold(n_splits=5).split(frame.iloc[train],groups=groups.iloc[train]):
            prep=clone(preprocessing);xx=prep.fit_transform(frame.iloc[train[fit]])
            fold=clone(chosen).fit(xx,y[train[fit]])
            expected[train[hold]]=np.expm1(fold.predict(prep.transform(frame.iloc[train[hold]])))
        trainingValuation='grouped cross-fit'
    testPredictions={'id':[f'C{i+1:06}' for i in test],'actual':frame.price.iloc[test].to_numpy()}
    for trial in trials:
        pred=np.full(len(test),baseline) if trial['name']=='Median' else np.expm1(fitted[trial['name']].predict(Xtest))
        trial['test']=metrics(frame.price.iloc[test],pred)
        testPredictions[trial['name']]=pred
    # Cluster features never use the price label or the raw brand/model identifiers.
    clustercols=['year','mileage','engineSize','mpg'];clusterScaler=StandardScaler().fit(frame.iloc[train][clustercols]);clusterX=clusterScaler.transform(frame[clustercols]);clusterTrials=[];clusterModels={}
    for k in [6,10,14]:
        t=time.perf_counter();km=KMeans(n_clusters=k,n_init=10,random_state=42).fit(clusterX[train]);labels=km.predict(clusterX[validation]);sample=min(1500,len(validation))
        score=float(silhouette_score(clusterX[validation],labels,sample_size=sample,random_state=42)) if len(set(labels))>1 else -1.
        clusterTrials.append(dict(k=k,silhouette=score,inertia=float(km.inertia_),seconds=time.perf_counter()-t));clusterModels[k]=km
    bestK=max(clusterTrials,key=lambda t:t['silhouette'])['k'];km=clusterModels[bestK];clusters=km.predict(clusterX)
    split=np.full(len(frame),'train',dtype=object);split[validation]='validation';split[test]='test'
    catalog=[]
    for i,r in frame.iterrows():
        record=dict(id=f'C{i+1:06}',brand=r.brand,model=r.model,year=int(r.year),price=float(r.price),mileageMiles=float(r.mileage),mileageKm=round(float(r.mileage)*1.609344),transmission=r.transmission,fuel=r.fuelType,tax=float(r.tax),mpg=float(r.mpg),litresPer100Km=round(282.480936/float(r.mpg),3),engineSize=float(r.engineSize),estimatedPrice=round(float(expected[i]),2),cluster=int(clusters[i]),split=split[i],valuationMode=trainingValuation if split[i]=='train' else 'held-out')
        catalog.append(record)
    trees=[]
    for estimator in getattr(chosen,'estimators_',[]):
        tr=estimator.tree_;trees.append(dict(left=tr.children_left.tolist(),right=tr.children_right.tolist(),feature=tr.feature.tolist(),threshold=tr.threshold.tolist(),value=tr.value[:,0,0].tolist()))
    model=dict(name=selected,numeric=NUM,categorical=CAT,mean=preprocessing.named_transformers_['numeric'].mean_.tolist(),scale=preprocessing.named_transformers_['numeric'].scale_.tolist(),categories=[c.tolist() for c in preprocessing.named_transformers_['category'].categories_],trees=trees,clusterMean=clusterScaler.mean_.tolist(),clusterScale=clusterScaler.scale_.tolist(),centers=km.cluster_centers_.tolist())
    model['kind']='ridge' if isinstance(chosen,Ridge) else 'forest'
    if isinstance(chosen,Ridge):model.update(coefficients=chosen.coef_.tolist(),intercept=float(chosen.intercept_))
    reference=[]
    for i in test[:40]:reference.append(dict(car=catalog[i],prediction=float(np.expm1(chosen.predict(allX[i:i+1]))[0])))
    counts={s:int(sum(split==s)) for s in ['train','validation','test']}
    experiment=dict(sourceRows=raw_count,duplicatesRemoved=duplicates,invalidRemoved=rejected,cleanRows=len(frame),brands=sorted(frame.brand.unique()),yearMin=int(frame.year.min()),yearMax=int(frame.year.max()),split=counts,groupKey=groupcols,groupsDisjoint=True,preprocessingFit='train only',seed=42,priceModels=trials,selectedModel=selected,selectionCriterion='minimum validation MAE among all learned candidates; test unused for selection',clusterTrials=clusterTrials,selectedK=bestK,clusterSizes=np.bincount(clusters,minlength=bestK).tolist(),catalogueValuation=trainingValuation+' on train; held-out prediction on validation/test',currency='GBP',priceDate='historical listings published in 2020',sklearn=sklearn.__version__,numpy=np.__version__,pandas=pd.__version__,seconds=time.perf_counter()-started,limitations=['No buyer preference labels: recommendation precision/recall/NDCG cannot be established.','Price estimates do not measure vehicle condition or current market value.','This is a grouped retrospective split, not a time-based market forecast.'])
    save(ROOT/'data/catalog.json',catalog);save(ROOT/'data/model.json',model);save(ROOT/'results/experiment.json',experiment);save(ROOT/'results/reference-predictions.json',reference)
    pd.DataFrame(testPredictions).to_csv(ROOT/'results/test-predictions.csv',index=False)
    print(json.dumps({k:experiment[k] for k in ['cleanRows','split','selectedModel','selectedK','seconds']},ensure_ascii=False),flush=True)
    print(json.dumps(trials,ensure_ascii=False),flush=True)
if __name__=='__main__':main()
