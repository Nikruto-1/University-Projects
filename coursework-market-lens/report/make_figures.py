from pathlib import Path
import json
import matplotlib
matplotlib.use('Agg')
import matplotlib.pyplot as plt
from matplotlib import font_manager
from matplotlib.patches import FancyBboxPatch
import numpy as np,pandas as pd,duckdb,joblib
from sklearn.metrics import roc_curve
ROOT=Path(__file__).resolve().parents[1];OUT=ROOT/'results/figures';OUT.mkdir(exist_ok=True)
font_manager.fontManager.addfont(r'C:\Windows\Fonts\times.ttf')
plt.rcParams.update({'font.family':'Times New Roman','font.size':11,'axes.spines.top':False,'axes.spines.right':False,'figure.facecolor':'white','axes.prop_cycle':plt.cycler(color=['#777777','#1b7668','#517daa'])})
d=json.loads((ROOT/'results/experiment.json').read_text('utf-8'));pred=pd.read_parquet(ROOT/'data/predictions-v246.parquet');names={'baseline':'Базова частота','logistic':'Логістична регресія','forest':'Випадковий ліс'}
def save(name):plt.tight_layout();plt.savefig(OUT/(name+'.png'),dpi=200,bbox_inches='tight');plt.close()
def diagram(name,boxes,arrows):
 fig,ax=plt.subplots(figsize=(9,4));ax.set_xlim(0,10);ax.set_ylim(0,5);ax.axis('off')
 for x,y,w,h,t in boxes:
  ax.add_patch(FancyBboxPatch((x,y),w,h,boxstyle='round,pad=.06',facecolor='#f4f6f5',edgecolor='#526b63'));ax.text(x+w/2,y+h/2,t,ha='center',va='center',fontsize=11)
 for x,y,xx,yy in arrows:ax.annotate('',xy=(xx,yy),xytext=(x,y),arrowprops={'arrowstyle':'->','color':'#526b63'})
 save(name)
diagram('architecture',[(.1,3.1,2.7,1.1,'Конвеєр Python\nОчищення, ознаки, моделі'),(3.6,3.1,2.7,1.1,'Parquet + JSON\nВерсія 246, результати'),(7.1,3.1,2.7,1.1,'FastAPI\nІсторичний інференс'),(3.6,.6,2.7,1.1,'Finnhub\nREST + WebSocket'),(7.1,.6,2.7,1.1,'Браузер\nАрхів і живі події')],[(2.8,3.65,3.6,3.65),(6.3,3.65,7.1,3.65),(8.45,3.1,8.45,1.7),(6.3,1.15,7.1,1.15)])
diagram('pipeline',[(.1,3.1,2.7,1,'CSV v246\nSHA-256'),(3.6,3.1,2.7,1,'Валідні OHLCV\nУнікальний ключ'),(7.1,3.1,2.7,1,'Річний Parquet\nZstandard'),(.1,.6,2.7,1,'Прогнози й метрики\nНезалежна перевірка'),(3.6,.6,2.7,1,'Часовий поділ\nНавчальна ціль до межі'),(7.1,.6,2.7,1,'11 ознак\nОкремо за тикером')],[(2.8,3.6,3.6,3.6),(6.3,3.6,7.1,3.6),(8.45,3.1,8.45,1.6),(7.1,1.1,6.3,1.1),(3.6,1.1,2.8,1.1)])
diagram('live-flow',[(.1,2.1,2.7,1.2,'Finnhub\nОдин WebSocket'),(3.6,2.1,2.7,1.2,'Серверний LiveHub\nПеревірка й маршрутизація'),(7.1,3.2,2.7,1,'Браузер A\nВласна підписка SSE'),(7.1,.9,2.7,1,'Браузер B\nВласна підписка SSE')],[(2.8,2.7,3.6,2.7),(6.3,2.7,7.1,3.7),(6.3,2.7,7.1,1.4)])
with duckdb.connect() as con:
 yearly=con.execute("SELECT year,count(*) n FROM read_parquet(?,hive_partitioning=true) GROUP BY year ORDER BY year",[str(ROOT/'data/lake-v246/*/*.parquet')]).fetchdf()
 history=con.execute("SELECT date,symbol,close FROM read_parquet(?,hive_partitioning=true) WHERE year>=2020 AND symbol IN ('AAPL','MSFT','NVDA','TSLA') ORDER BY symbol,date",[str(ROOT/'data/lake-v246/*/*.parquet')]).fetchdf()
fig,ax=plt.subplots(figsize=(8,4));ax.bar(yearly.year,yearly.n/1000,color='#517e70');ax.set_ylabel('Тисяч рядків');ax.set_xlabel('Рік');save('coverage')
fig,ax=plt.subplots(figsize=(8,4))
for sym,g in history.groupby('symbol'):ax.plot(g.date,g.close/g.close.iloc[0],label=sym,linewidth=1)
ax.set_ylabel('Індекс ціни, перша дата = 1');ax.set_xlabel('Дата');ax.legend();save('prices')
fig,ax=plt.subplots(figsize=(8,4))
for name in names:ax.plot([f['year'] for f in d['folds']],[f['models'][name]['balanced_accuracy'] for f in d['folds']],marker='o',label=names[name])
ax.axhline(.5,color='gray',linestyle='--',linewidth=.8);ax.set_ylim(.47,.55);ax.set_xticks([f['year'] for f in d['folds']]);ax.set_ylabel('Balanced accuracy');ax.legend();save('metrics-years')
fig,ax=plt.subplots(figsize=(8,4))
for name,g in pred.groupby('model'):
 fpr,tpr,_=roc_curve(g.target,g.probability);ax.plot(fpr,tpr,label=names[name],linewidth=1)
ax.plot([0,1],[0,1],'--',color='gray',linewidth=.8);ax.set_xlabel('Частка хибнопозитивних');ax.set_ylabel('Частка істиннопозитивних');ax.legend();save('roc')
fig,axes=plt.subplots(1,3,figsize=(10,3.6))
for ax,(name,m) in zip(axes,d['folds'][-1]['models'].items()):
 cm=np.array(m['confusion']);ax.imshow(cm,cmap='Greys',vmin=0);ax.set_title(names[name]);ax.set_xticks([0,1],['Не зростає','Зростає']);ax.set_yticks([0,1],['Не зростає','Зростає']);ax.set_xlabel('Прогноз');ax.set_ylabel('Факт')
 for i in range(2):
  for j in range(2):ax.text(j,i,str(cm[i,j]),ha='center',va='center',color='white' if cm[i,j]>cm.max()/2 else 'black',fontsize=11)
save('confusion')
fig,ax=plt.subplots(figsize=(8,4))
for name,g in pred.groupby('model'):
 t=g.assign(month=g.date.dt.month,correct=((g.probability>=.5).astype(int)==g.target)).groupby('month').correct.mean();ax.plot(t.index,t.values,marker='o',label=names[name],linewidth=1)
ax.set_xticks(range(1,13));ax.set_xlabel('Місяць 2025 року');ax.set_ylabel('Accuracy');ax.legend();save('monthly')
fig,ax=plt.subplots(figsize=(8,3))
for i,(name,ci) in enumerate(d['bootstrap'].items()):
 lo,hi=np.array(ci['ci95'])*100;v=ci['daily_macro_accuracy_delta']*100;ax.errorbar(v,i,xerr=[[v-lo],[hi-v]],fmt='o',capsize=5,color='#1b7668')
ax.axvline(0,color='gray',linestyle='--');ax.set_yticks([0,1],[names[k] for k in d['bootstrap']]);ax.set_xlabel('Різниця середньоденної точності, відсоткові пункти');save('bootstrap')
fig,axes=plt.subplots(1,2,figsize=(9,3.5));axes[0].bar(['CSV','Parquet'],[d['csv_bytes']/1048576,d['parquet_bytes']/1048576],color=['#999','#1b7668']);axes[0].set_ylabel('МіБ');axes[1].bar(['CSV','Parquet'],[d['query_timings'][k]['median_ms'] for k in ['csv','parquet']],color=['#999','#1b7668']);axes[1].set_ylabel('Медіана запиту, мс');save('storage')
m=joblib.load(ROOT/'models/logistic.joblib');features=m.steps[0][1].n_features_in_;co=m.steps[1][1].coef_[0];labels=json.loads((ROOT/'models/manifest.json').read_text())['features'];order=np.argsort(np.abs(co))
fig,ax=plt.subplots(figsize=(8,4.7));ax.barh(np.array(labels)[order],co[order],color=['#1b7668' if x>=0 else '#999' for x in co[order]]);ax.axvline(0,color='gray',linewidth=.7);ax.set_xlabel('Коефіцієнт стандартизованої ознаки');save('coefficients')
print('Figures generated:',len(list(OUT.glob('*.png'))))
