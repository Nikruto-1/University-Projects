"""Preprocessing only: official tokenizer JSON -> token IDs; neural inference is C# ONNX."""
from pathlib import Path
import argparse,json,hashlib,time
from tokenizers import Tokenizer
p=argparse.ArgumentParser();p.add_argument('--tokenizer',required=True);p.add_argument('--corpus',required=True);p.add_argument('--output',required=True);a=p.parse_args()
tokenizer=Tokenizer.from_file(a.tokenizer);data=json.loads(Path(a.corpus).read_text(encoding='utf-8'));rows=[]
for role,items,marker in [('document',data['documents'],'[DocumentMarker]'),('query',data['queries'],'[QueryMarker]')]:
 for item in items:
  enc=tokenizer.encode(marker+item['text']);assert len(enc.ids)<128
  special={0,1,2,tokenizer.token_to_id(marker)};keep=[i for i,(ident,token) in enumerate(zip(enc.ids,enc.tokens)) if ident not in special and any(c.isalnum() for c in token)]
  rows.append({'id':item['id'],'role':role,'text':item['text'],'inputIds':enc.ids,'attentionMask':enc.attention_mask,'keepIndices':keep,'tokens':[enc.tokens[i] for i in keep]})
Path(a.output).write_text(json.dumps({'tokenizerSha256':hashlib.sha256(Path(a.tokenizer).read_bytes()).hexdigest(),'tokenizerVersion':'0.22.2','rows':rows},ensure_ascii=False,indent=2)+'\n',encoding='utf-8');print('Prepared',len(rows),'texts; query/document markers retained for inference, special/punctuation-only tokens omitted from MaxSim.')
