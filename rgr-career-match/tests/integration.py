"""Independent numerical checks and HTTP contract tests. Run against a live app."""
import json, math, pathlib, urllib.request, urllib.error, sys, re, statistics
import numpy as np
ROOT=pathlib.Path(__file__).resolve().parents[1]
BASE=sys.argv[1] if len(sys.argv)>1 else 'http://127.0.0.1:5086/'
checks=[]; requests=0
def check(name,condition):
 if not condition: raise AssertionError(name)
 checks.append(name)
def get(path,body=None,expected=200):
 global requests
 req=urllib.request.Request(BASE+path,data=None if body is None else json.dumps(body).encode(),headers={'Content-Type':'application/json'} if body is not None else {})
 try:
  with urllib.request.urlopen(req) as r: code=r.status; raw=r.read()
 except urllib.error.HTTPError as e:code=e.code;raw=e.read()
 requests+=1;check('HTTP '+path+' '+str(code),code==expected)
 return json.loads(raw) if raw else None
catalog=get('api/catalog');jobs=catalog['jobs'];skills=catalog['skills'];profiles=catalog['resumes']
qrels=json.loads((ROOT/'data/qrels.json').read_text('utf-8'));stored=get('api/evaluation')
check('complete 18x32 author judgments',len(qrels)==18 and all(len(x)==32 for x in qrels.values()))
check('three disjoint scenario splits',all(sum(p['id']==r['id'] for p in profiles)==1 for r in profiles))
def rank(text='C# SQL Git ASP.NET Core',**kwargs):return get('api/rank',dict(resumeText=text,yearsExperience=2,method='hybrid',topK=100,**kwargs))
base=rank();check('ranking finite descending and deterministic ties',all(math.isfinite(x['score']) for x in base['matches']) and base['matches']==sorted(base['matches'],key=lambda x:(-x['score'],x['job']['id'])))
repeat=rank();check('same query reproduces every score',[x['score'] for x in repeat['matches']]==[x['score'] for x in base['matches']])
remote=rank(remoteOnly=True);lookup={x['job']['id']:x for x in base['matches']}
check('remote filter exact subset and no score rescaling',all(x['job']['remote'] and x['score']==lookup[x['job']['id']]['score'] for x in remote['matches']))
for m in base['matches']:
 c=m['components']; expected=.4*c['bm25']+.2*c['lsa']+.3*c['skillCoverage']+.1*c['experience']
 check('hybrid arithmetic '+m['job']['id'],abs(expected-m['score'])<1e-12)
 check('requirements partition '+m['job']['id'],set(m['matched']).isdisjoint(m['missing']) and set(m['matched']+m['missing'])==set(m['job']['required']))
 check('learning exactly missing skills '+m['job']['id'],[x['id'] for x in m['learning']]==m['missing'])
empty=rank('zzzzunknownwordzzzz',confirmedSkills=[]);check('unknown query does not rank by experience alone',all(m['score']==0 for m in empty['matches']))
known=get('api/skills',{'text':'C# csharp ASP.NET Core .NET EF Core CI/CD React TypeScript'});check('aliases preserve technical names',set(known)=={'csharp','aspnet','dotnet','efcore','cicd','react','typescript'})
for patch in [{'resumeText':''},{'resumeText':'a'*16001},{'method':'fake'},{'yearsExperience':-1},{'yearsExperience':51},{'topK':0},{'topK':101},{'confirmedSkills':['unrecognized']}]:
 payload=dict(resumeText='C# SQL',method='hybrid',yearsExperience=2,topK=10);payload.update(patch);get('api/rank',payload,400)
get('api/data/secret',expected=404)
# Independent full-corpus TF-IDF / BM25 and exact numpy eigenspace reconstruction.
aliases=sorted([(a,s['id']) for s in skills for a in set(s['aliases']+[s['id']])],key=lambda x:len(r'(?<![\p{L}\p{N}])'+re.escape(x[0])+r'(?![\p{L}\p{N}])'),reverse=True)
stop=set('і й та з із на у в до за для що це як або the a an and of to in for with from is are using'.split())
def tokens(text):
 s=text.lower()
 for a,k in aliases:s=re.sub(r'(?<![^\W_])'+re.escape(a)+r'(?![^\W_])',' '+k+' ',s,flags=re.I)
 return [t for t in re.findall(r'[^\W_]+',s) if len(t)>1 and t not in stop]
from collections import Counter
counts=[Counter(tokens(' '.join([j['title'],j['description'],' '.join(j['required']),' '.join(j['preferred'])]))) for j in jobs]
vocab=sorted(set().union(*counts));n=len(jobs);df=np.array([sum(t in c for c in counts) for t in vocab]);idf=np.log((n+1)/(df+1))+1
def vector(c):
 a=np.array([(1+math.log(c[t]))*idf[i] if c[t] else 0 for i,t in enumerate(vocab)]);norm=np.linalg.norm(a);return a/norm if norm else a
matrix=np.array([vector(c) for c in counts]);values,vectors=np.linalg.eigh(matrix@matrix.T);v=vectors[:,::-1][:,:12];lam=values[::-1][:12];u=(matrix.T@v)/np.sqrt(lam);latent=matrix@u;latent/=np.linalg.norm(latent,axis=1)[:,None]
query=Counter(tokens('C# SQL Git ASP.NET Core'));q=vector(query);project=q@u;project/=np.linalg.norm(project)
bm=[];avg=np.mean([sum(c.values()) for c in counts])
for c in counts:
 score=0
 for t in query:
  if c[t] and t in vocab:
   ix=vocab.index(t);tf=c[t];score+=math.log(1+(n-df[ix]+.5)/(df[ix]+.5))*tf*2.2/(tf+1.2*(.25+.75*sum(c.values())/avg))
 bm.append(score)
bm=np.array(bm)/max(bm)
for i,j in enumerate(jobs):
 c=lookup[j['id']]['components'];check('numpy TF-IDF '+j['id'],abs(c['tfidf']-max(0,matrix[i]@q))<1e-9);check('independent BM25 '+j['id'],abs(c['bm25']-bm[i])<1e-9);check('numpy LSA '+j['id'],abs(c['lsa']-max(0,latent[i]@project))<1e-8)
# All per-profile metrics recomputed from qrels and API ordering, independent of C# evaluator.
per=[]
for r in profiles:
 for method in ['tfidf','bm25','lsa','hybrid']:
  result=get('api/rank',dict(resumeText=r['text'],yearsExperience=r['years'],method=method,topK=100));ids=[m['job']['id'] for m in result['matches']];g=qrels[r['id']];grades=[g[x] for x in ids];total=sum(x>=2 for x in g.values())
  dcg=lambda a:sum((2**x-1)/math.log2(i+2) for i,x in enumerate(a));ideal=dcg(sorted(g.values(),reverse=True)[:10]);hits=0;ap=0
  for i,x in enumerate(grades[:10]):
   if x>=2:hits+=1;ap+=hits/(i+1)
  metric={'ndcg10':dcg(grades[:10])/ideal,'precision5':sum(x>=2 for x in grades[:5])/5,'recall10':hits/total,'map10':ap/min(total,10),'mrr':1/(next(i for i,x in enumerate(grades) if x>=2)+1)}
  original=next(d['metrics'] for d in stored['detail'] if d['resumeId']==r['id'] and d['method']==method)
  check('independent metrics '+r['id']+' '+method,all(abs(metric[k]-original[k])<1e-12 for k in metric));per.append(dict(resumeId=r['id'],split=r['split'],method=method,**metric))
summary={'passed':len(checks),'httpRequests':requests,'independentMath':'Python/numpy reconstructed TF-IDF, BM25, rank-12 LSA and all 72 profile/method metric rows.','checks':checks,'metricRows':per}
(ROOT/'results'/'verification.json').write_text(json.dumps(summary,ensure_ascii=False,indent=2),encoding='utf-8');print(json.dumps({k:v for k,v in summary.items() if k not in ['checks','metricRows']},ensure_ascii=False,indent=2))
