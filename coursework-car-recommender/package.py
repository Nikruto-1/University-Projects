"""Package the verified standalone app and reproducible source project."""
from pathlib import Path
import json,zipfile,hashlib,shutil
root=Path(__file__).resolve().parent;out=root/'deliverables';windows=out/'windows'
for name in ['START_CAR_COMPASS.cmd','STOP_CAR_COMPASS.cmd','README.md','DEFENSE.md']:
    shutil.copy2(root/name,windows/name)
for name in ['verification.json','http-verification.json','browser-verification.json']:
    shutil.copy2(root/'results'/name,windows/'results'/name)
def archive(target,files,base,prefix):
    with zipfile.ZipFile(target,'w',zipfile.ZIP_DEFLATED,compresslevel=6) as z:
        for p in sorted(files):
            assert p.name not in ['.env','server.pid','server.log','server-error.log']
            z.write(p,prefix+'/'+p.relative_to(base).as_posix())
    with zipfile.ZipFile(target) as z:assert z.testzip() is None
    return dict(file=target.name,bytes=target.stat().st_size,sha256=hashlib.sha256(target.read_bytes()).hexdigest())
appfiles=[p for p in windows.rglob('*') if p.is_file() and p.suffix not in ['.pdb','.log'] and p.name!='server.pid']
source=[p for p in root.iterdir() if p.is_file() and p.suffix in ['.cs','.csproj','.py','.cmd','.md','.txt']]+[root/'.gitignore']
source += [p for d in ['web','scripts','data','results'] for p in (root/d).rglob('*') if p.is_file() and '__pycache__' not in p.parts and 'rendered' not in p.parts and p.suffix in ['.py','.css','.js','.html','.json','.csv','.zip']]
records=[archive(out/'Car_Compass_Windows.zip',appfiles,windows,'Car_Compass'),archive(out/'Car_Compass_Source.zip',source,root,'coursework-car-recommender')]
(out/'package-manifest.json').write_text(json.dumps(records,indent=2),'utf-8');print(json.dumps(records,indent=2))
