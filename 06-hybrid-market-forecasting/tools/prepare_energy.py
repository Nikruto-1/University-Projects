"""Optional offline preparation; NumPy is not a runtime dependency of the app."""
from pathlib import Path
import json,hashlib
import numpy as np
root=Path(__file__).resolve().parents[1]/'data';root.mkdir(exist_ok=True)
r=np.random.RandomState(42);t=np.arange(1000);energy=50+30*np.sin(2*np.pi*t/24)+20*np.sin(2*np.pi*t/168)+.01*t+r.normal(0,5,1000)
(root/'energy.csv').write_text('index,consumption\n'+''.join(f'{i},{v:.17g}\n' for i,v in enumerate(energy)),encoding='utf-8')
indices=np.random.RandomState(42).permutation(990);(root/'energy-split.json').write_text(json.dumps({'train':indices[198:].tolist(),'test':indices[:198].tolist()},indent=2)+'\n',encoding='utf-8')
x=np.array([[1.,-2.,4.],[1.,-1.,1.],[1.,0.,0.],[1.,1.,1.],[1.,2.,4.]]);y=np.array([5.1,2.1,.9,2.2,4.9]);reg=np.diag([0,.05,.05]);b=np.linalg.solve(x.T@x+reg,x.T@y)
(root/'numeric-reference.json').write_text(json.dumps({'ridgeX':x.tolist(),'ridgeY':y.tolist(),'lambda':.05,'coefficients':b.tolist()},indent=2)+'\n',encoding='utf-8')
manifest={'energy':'Exact NumPy RandomState(42) handout input; fixed 1000 samples, daily/weekly cycles, trend and Gaussian noise. This is synthetic teaching data.','randomSplit':'Exact RandomState(42).permutation(990), first198 test, remaining792 train; handout mode only.','market':'Synthetic causal daily OHLC/volume/index process generated in C#; 10000–50000 records, never presented as actual market observations.','sha256':{f.name:hashlib.sha256(f.read_bytes()).hexdigest() for f in sorted(root.iterdir()) if f.name!='provenance.json'}}
(root/'provenance.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
print('Prepared exact energy input, source split and independent numeric reference.')
