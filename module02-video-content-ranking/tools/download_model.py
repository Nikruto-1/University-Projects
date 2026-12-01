"""Download only the pinned official ONNX encoder and tokenizer into a local cache."""
from pathlib import Path
import argparse,urllib.request,hashlib
p=argparse.ArgumentParser();p.add_argument('--output',required=True);a=p.parse_args();root=Path(a.output);root.mkdir(parents=True,exist_ok=True)
revision='a9dc5cd7293d4c71dbbba04829923ba4d0e4f6ea'
files={'onnx/model.onnx':'03216ed7aff7612b820f2efca4572882b35271da5b59c6f0ab68970add3f5d45','onnx/model.onnx_data':'5aa00885d07692eeaab3866ef28e3358cd47cd8f72590aef4966c66f18bf272a','tokenizer.json':'60aeacc24f3d75c34628dfee5b7fed4bcce9a55def52b49f62a0b09d65a44b0b'}
for name,expected in files.items():
 target=root/Path(name).name
 def sha(p):
  h=hashlib.sha256()
  with p.open('rb') as f:
   while b:=f.read(4*1024*1024):h.update(b)
  return h.hexdigest()
 if target.exists() and sha(target)==expected:print('Verified cache',target);continue
 partial=target.with_suffix(target.suffix+'.partial')
 with urllib.request.urlopen(f'https://huggingface.co/jinaai/jina-colbert-v2/resolve/{revision}/{name}',timeout=120) as remote,partial.open('wb') as out:
  while b:=remote.read(4*1024*1024):out.write(b)
 if sha(partial)!=expected:raise ValueError('SHA256 mismatch: '+name)
 partial.replace(target);print('Downloaded and verified',target)
