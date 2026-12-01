"""Verify deployment copies against pinned course commits without checking out branches."""
import argparse, hashlib, json, subprocess, sys
from pathlib import Path

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--fetch', action='store_true', help='Fetch pinned source commits from origin')
parser.add_argument('--source-repo', type=Path, help='Use a local Git object database instead of this checkout')
args = parser.parse_args()
root = Path(__file__).resolve().parents[1]
repo = args.source_repo or root
manifest = json.loads((root / 'course-sources.json').read_text(encoding='utf-8'))
def git(*a): return subprocess.check_output(['git','-C',str(repo),*a],stderr=subprocess.PIPE)
def normalized(b): return b.replace(b'\r\n',b'\n').rstrip()+b'\n'
runtime_ext = {'.cs','.csproj','.py','.js','.css','.html','.json','.svg','.txt','.xml','.csv','.tsv','.sql','.gz','.ipynb'}
excluded = {'tests','scripts','assets','examples','bin','obj','__pycache__','.venv','target'}
errors, checked, overrides = [], 0, set()
for course in manifest['courses']:
    sha = course['commit']
    if args.fetch: git('fetch','origin',sha)
    git('cat-file','-e',sha+'^{commit}')
    files = git('ls-tree','-r','--name-only',sha).decode('utf-8').splitlines()
    for app in course['applications']:
        prefix = app['source']+'/'
        matched = 0
        for name in files:
            if not name.startswith(prefix): continue
            rel = Path(name[len(prefix):])
            # Source namespaces such as src/Examples are part of the implementation.
            if any(p in excluded for p in rel.parts): continue
            if rel.name.lower().startswith('readme') or rel.name in {'.gitignore'}: continue
            if rel.suffix.lower() not in runtime_ext and not rel.name.startswith('Dockerfile') and rel.name != '.dockerignore': continue
            dest = (Path(app['destination'])/rel).as_posix()
            path = root / dest
            matched += 1
            if not path.is_file(): errors.append('Missing '+dest); continue
            source_bytes = git('show',sha+':'+name)
            local_bytes = path.read_bytes()
            expected = source_bytes if rel.suffix.lower() == '.gz' else normalized(source_bytes)
            actual = local_bytes if rel.suffix.lower() == '.gz' else normalized(local_bytes)
            override = manifest['hostingOverrides'].get(dest)
            if override:
                overrides.add(dest)
                if hashlib.sha256(actual).hexdigest() != override['sha256']: errors.append('Unrecorded hosting override '+dest)
            elif expected != actual: errors.append('Source mismatch '+dest)
            checked += 1
        if not matched: errors.append('Empty or wrong source prefix '+app['source'])
if overrides != set(manifest['hostingOverrides']): errors.append('Not all hosting overrides were checked')
print(json.dumps({'checked':checked,'hostingOverrides':len(overrides),'errors':errors},ensure_ascii=False,indent=2))
sys.exit(bool(errors))
