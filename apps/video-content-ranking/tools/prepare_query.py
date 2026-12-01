"""Prepare a real query file locally; C# ONNX encoder performs all neural inference."""
from pathlib import Path
import argparse,json,subprocess,sys,re,unicodedata,gzip,urllib.request,tempfile
p=argparse.ArgumentParser();p.add_argument('--model-dir',required=True);p.add_argument('--query',required=True);p.add_argument('--output',required=True);a=p.parse_args();root=Path(__file__).resolve().parents[1];model=Path(a.model_dir).resolve();col=json.loads((root/'data/colbert.json').read_text(encoding='utf-8'));words=json.loads((root/'data/fasttext.json').read_text(encoding='utf-8'))['vectors']
if not 1<=len(a.query.strip())<=500:raise ValueError('Query length must be 1–500 characters')
needed=set(re.findall(r'[^\W\d_]+',unicodedata.normalize('NFKC',a.query).lower()))-{'в','з','і','й','та','як','того','для'};missing=needed-set(words)
if missing:
 print('Streaming official FastText text vectors for new words:',sorted(missing),flush=True)
 with urllib.request.urlopen('https://dl.fbaipublicfiles.com/fasttext/vectors-crawl/cc.uk.300.vec.gz',timeout=120) as remote,gzip.GzipFile(fileobj=remote) as f:
  f.readline()
  for line in f:
   w,_,rest=line.partition(b' ');w=w.decode('utf-8')
   if w in missing:words[w]=[float(x) for x in rest.split()];missing.remove(w)
   if not missing:break
 if missing:raise ValueError('No text vectors for: '+', '.join(sorted(missing))+'. This text-vector workflow cannot synthesise OOV subword vectors; choose another wording or use the official binary FastText model to supply genuine vectors.')
with tempfile.TemporaryDirectory(prefix='video-query-') as tmp:
 d=Path(tmp);(d/'query.json').write_text(json.dumps({'documents':[],'queries':[{'id':'uploaded','text':a.query.strip()}]},ensure_ascii=False),encoding='utf-8')
 subprocess.run([sys.executable,str(root/'tools/prepare_token_ids.py'),'--tokenizer',str(model/'tokenizer.json'),'--corpus',str(d/'query.json'),'--output',str(d/'ids.json')],check=True)
 subprocess.run(['dotnet','run','--project',str(root/'tools/ColbertEncoder'),'-c','Release','-p:NuGetAudit=false','--',str(model/'model.onnx'),str(d/'ids.json'),str(d/'embedding.json'),col['provenance']['revision']],check=True)
 out=json.loads((d/'embedding.json').read_text(encoding='utf-8'));assert out['provenance']['modelSha256']==col['provenance']['modelSha256'] and out['provenance']['modelDataSha256']==col['provenance']['modelDataSha256'];r=out['rows'][0]
 result={'queryText':a.query.strip(),'model':col['provenance']['model'],'revision':col['provenance']['revision'],'tokenizerSha256':out['provenance']['tokenizerSha256'],'tokens':r['tokens'],'vectors':r['vectors'],'wordVectors':{w:words[w] for w in sorted(needed)}}
 target=Path(a.output).resolve();target.parent.mkdir(parents=True,exist_ok=True);target.write_text(json.dumps(result,ensure_ascii=False,separators=(',',':'))+'\n',encoding='utf-8');print('Prepared',target,'bytes',target.stat().st_size)
