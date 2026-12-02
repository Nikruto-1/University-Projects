import json,pathlib,urllib.request,math
ROOT=pathlib.Path(__file__).resolve().parents[1]
profiles=json.loads((ROOT/'data/resumes.json').read_text('utf-8'));qrels=json.loads((ROOT/'data/qrels.json').read_text('utf-8'))
variants={'BM25 + LSA':lambda c:(.4*c['bm25']+.2*c['lsa'])/.6,'Без досвіду':lambda c:(.4*c['bm25']+.2*c['lsa']+.3*c['skillCoverage'])/.9,'Лише навички':lambda c:c['skillCoverage'],'Повний метод':lambda c:sum(c['weighted'])};rows=[]
for p in profiles:
 if p['split']!='test':continue
 body=dict(resumeText=p['text'],yearsExperience=p['years'],method='hybrid',topK=100)
 req=urllib.request.Request('http://127.0.0.1:5086/api/rank',data=json.dumps(body).encode(),headers={'Content-Type':'application/json'})
 result=json.load(urllib.request.urlopen(req,timeout=20))
 if p['id']=='R13':(ROOT/'results/example-R13.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),'utf-8')
 for name,fn in variants.items():
  ordered=sorted(result['matches'],key=lambda m:(-fn(m['components']),m['job']['id']));g=qrels[p['id']]
  dcg=lambda a:sum((2**x-1)/math.log2(i+2) for i,x in enumerate(a));score=dcg([g[m['job']['id']] for m in ordered[:10]])/dcg(sorted(g.values(),reverse=True)[:10]);rows.append({'resumeId':p['id'],'variant':name,'ndcg10':score})
summary=[{'variant':name,'ndcg10':sum(r['ndcg10'] for r in rows if r['variant']==name)/6} for name in variants]
out={'definition':'Fixed component-removal diagnostic on the same six test scenarios; not a tuning procedure. No parameter selected from these results.','summary':summary,'detail':rows}
(ROOT/'results/ablation.json').write_text(json.dumps(out,ensure_ascii=False,indent=2),'utf-8');print(json.dumps(summary,ensure_ascii=False,indent=2))
