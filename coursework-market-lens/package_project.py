"""Package exact project artifacts; never include .env, caches or installed runtime."""
from pathlib import Path
from zipfile import ZipFile,ZIP_DEFLATED
import json,hashlib,sys
ROOT=Path(__file__).resolve().parent;OUT=ROOT/'deliverables';stem='Kursova_Market_Lens_Kosmachevskyi_Formatted_Corrected'
documents=[OUT/(stem+ext) for ext in ['.docx','.pdf','.rtf']]
code=[p for p in ROOT.iterdir() if p.is_file() and (p.suffix in ['.py','.md','.cmd'] or p.name in ['requirements.txt','.gitignore','.env.example'])]
code += [p for d in ['web','report'] for p in (ROOT/d).rglob('*') if p.is_file() and '__pycache__' not in p.parts]
code += [ROOT/'data'/name for name in ['catalog.json','companies.csv','provenance.json']]
code += [p for p in (ROOT/'results').rglob('*') if p.is_file() and 'rendered' not in p.parts]
def archive(path,files):
 files=sorted(set(files));assert all(p.name!='.env' and '.venv' not in p.parts for p in files)
 with ZipFile(path,'w',ZIP_DEFLATED,compresslevel=6) as z:
  for p in files:z.write(p,p.relative_to(ROOT).as_posix())
 with ZipFile(path) as z:
  assert z.testzip() is None
  assert not any(Path(n).name=='.env' for n in z.namelist())
 return {'file':path.name,'files':len(files),'bytes':path.stat().st_size,'sha256':hashlib.file_digest(path.open('rb'),'sha256').hexdigest()}
records=[archive(OUT/'Market_Lens_Documents.zip',documents+[ROOT/'DEFENSE.md',ROOT/'README.md'])]
records.append(archive(OUT/'Market_Lens_Source.zip',code+[OUT/'Market_Lens_Documents.zip']))
if '--prepared' in sys.argv:
 prepared=list((ROOT/'data/lake-v246').rglob('*.parquet'))+[ROOT/'data/features-v246.parquet',ROOT/'data/predictions-v246.parquet']+list((ROOT/'models').glob('*'))
 records.append(archive(OUT/'Market_Lens_Prepared.zip',code+documents+prepared))
(OUT/'package-manifest.json').write_text(json.dumps(records,indent=2),'utf-8');print(json.dumps(records,indent=2))
