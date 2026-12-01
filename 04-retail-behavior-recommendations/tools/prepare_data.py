from pathlib import Path
import csv,collections,datetime as dt,json,gzip,hashlib
import argparse
parser=argparse.ArgumentParser(description='Reproduce the fixed training-selected Retailrocket slice.')
parser.add_argument('--events',required=True,type=Path)
parser.add_argument('--output',type=Path,default=Path(__file__).resolve().parents[1]/'data')
args=parser.parse_args();D=args.output;D.mkdir(parents=True,exist_ok=True);S=D.parent;raw=args.events;assert hashlib.sha256(raw.read_bytes()).hexdigest()=='3745aa83238b1e6d44d8fda209807899f420084398f94ddf745f3cbcfecbf9e7'
millis=lambda s:int(dt.datetime.fromisoformat(s).replace(tzinfo=dt.timezone.utc).timestamp()*1000)
train_end=millis('2015-08-01');validation_end=millis('2015-08-15');end=millis('2015-09-01')
pop=collections.Counter();count=0
with raw.open(newline='',encoding='utf-8') as f:
 for r in csv.DictReader(f):
  count+=1
  if int(r['timestamp'])<train_end:pop[int(r['itemid'])]+=1
items={i for i,n in sorted(pop.items(),key=lambda v:(-v[1],v[0]))[:300]}
user_counts=collections.Counter();user_items=collections.defaultdict(set)
with raw.open(newline='',encoding='utf-8') as f:
 for r in csv.DictReader(f):
  u=int(r['visitorid']);i=int(r['itemid'])
  if i in items and int(r['timestamp'])<train_end:user_counts[u]+=1;user_items[u].add(i)
users={u for u,n in sorted(user_counts.items(),key=lambda v:(-v[1],v[0])) if len(user_items[u])>=3}
users=set(sorted(users,key=lambda u:(-user_counts[u],u))[:600]);rows=[]
with raw.open(newline='',encoding='utf-8') as f:
 for r in csv.DictReader(f):
  if int(r['visitorid']) in users and int(r['itemid']) in items and int(r['timestamp'])<end:rows.append(r)
rows.sort(key=lambda r:(int(r['timestamp']),int(r['visitorid']),int(r['itemid']),r['event'],r['transactionid']))
import io
buf=io.StringIO(newline='');w=csv.DictWriter(buf,fieldnames=['timestamp','visitorid','event','itemid','transactionid'],lineterminator='\n');w.writeheader();w.writerows(rows);payload=buf.getvalue().encode('utf-8')
compressed=gzip.compress(payload,mtime=0);(D/'events.csv.gz').write_bytes(compressed)
meta={'dataset':'Retailrocket recommender system dataset','author':'Retail Rocket / Roman Zykov','url':'https://www.kaggle.com/datasets/retailrocket/ecommerce-dataset','version':2,'license':'CC BY-NC-SA 4.0','licenseUrl':'https://creativecommons.org/licenses/by-nc-sa/4.0/','sourceFile':'events.csv','sourceSha256':hashlib.sha256(raw.read_bytes()).hexdigest(),'sourceBytes':raw.stat().st_size,'sourceRows':count,'sliceSha256':hashlib.sha256(payload).hexdigest(),'sliceGzipSha256':hashlib.sha256(compressed).hexdigest(),'sliceBytes':len(payload),'gzipBytes':len(compressed),'sliceRows':len(rows),'users':len(users),'items':len({int(r['itemid']) for r in rows if int(r['timestamp'])<train_end}),'selectedTrainingItemLimit':300,'trainEnd':train_end,'validationEnd':validation_end,'testEnd':end,'cutoffsUtc':['2015-08-01','2015-08-15','2015-09-01'],'selection':'Top300 items by pre-August event count, then top600 visitors with at least3 distinct selected items before August; deterministic count DESC / ID ASC. Keep only their events before September1. Cohort and catalogue selection use TRAIN ONLY. This is an active-user/popular-item slice, not an unbiased full-dataset benchmark.','modifications':'Filtered rows, sorted by timestamp and stable tie keys, lossless deterministic gzip. Event columns and source values preserved. Runtime removes exact full-row duplicates only. No item properties, prices or product names invented.','events':dict(collections.Counter(r['event'] for r in rows)),'periodRows':[sum(int(r['timestamp'])<train_end for r in rows),sum(train_end<=int(r['timestamp'])<validation_end for r in rows),sum(validation_end<=int(r['timestamp'])<end for r in rows)]}
(D/'provenance.json').write_text(json.dumps(meta,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
(S/'.gitattributes').write_text('data/* -text\n',encoding='utf-8')
print(json.dumps(meta,ensure_ascii=False))
