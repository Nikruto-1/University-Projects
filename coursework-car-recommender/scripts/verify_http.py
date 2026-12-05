"""Exercise the actual HTTP service independently of the C# in-process verifier."""
import json,urllib.request,urllib.error,sys
from pathlib import Path
url=sys.argv[1] if len(sys.argv)>1 else 'http://127.0.0.1:5102';checks=[]
def call(path,body=None,raw=None):
    data=raw if raw is not None else json.dumps(body).encode() if body is not None else None
    req=urllib.request.Request(url+path,data=data,headers={'Content-Type':'application/json'})
    try:
        with urllib.request.urlopen(req,timeout=20) as r:return r.status,r.read(),r.headers
    except urllib.error.HTTPError as e:return e.code,e.read(),e.headers
def check(name,value):
    assert value,name
    checks.append(name)
assert call('/api/health')[0]==200
check('Index renders',call('/')[0]==200)
check('CSS and JavaScript served',all(call(p)[0]==200 for p in ['/style.css','/app.js']))
check('Historical provenance exposed',json.loads(call('/api/meta')[1])['provenance']['version']==3)
check('Experiment data exposed',len(json.loads(call('/api/experiment')[1])['priceModels'])==5)
base=dict(minPrice=3000,maxPrice=20000,minYear=2012,targetYear=2018,maxMileageKm=160000,targetEngine=1.6,fuel='',transmission='',brand='',preferredBrand='',method='hybrid',limit=10,weights=dict(price=2,year=2,mileage=2,economy=2,engine=1,brand=1))
for method in ['baseline','hybrid','diverse']:
    body=base|dict(method=method,brand='Toyota',fuel='Petrol',transmission='Automatic')
    code,data,_=call('/api/recommend',body);r=json.loads(data)
    check('Success '+method,code==200 and len(r['items'])==10)
    check('HTTP hard constraints '+method,all(x['car']['brand']=='Toyota' and x['car']['fuel']=='Petrol' and x['car']['transmission']=='Automatic' and 3000<=x['car']['price']<=20000 and x['car']['year']>=2012 and x['car']['mileageKm']<=160000 for x in r['items']))
    check('Finite response '+method,all(isinstance(x['score'],(int,float)) for x in r['items']))
    check('Echoed profile '+method,r['preferences']['method']==method)
car=r['items'][0]['car'];check('Vehicle lookup',json.loads(call('/api/cars/'+car['id'])[1])['id']==car['id'])
similar=json.loads(call('/api/similar/'+car['id'])[1]);check('Similar vehicles exclude anchor',len(similar)==6 and all(v['car']['id']!=car['id'] for v in similar))
code,data,_=call('/api/predict',car);prediction=json.loads(data)
check('Portable model endpoint',code==200 and prediction['estimatedPrice']>0 and prediction['model']=='Ridge alpha=10')
for name,body in [('reverse budget',base|dict(minPrice=20000,maxPrice=1000)),('unknown brand',base|dict(brand='invalid')),('method',base|dict(method='bad')),('limit',base|dict(limit=1000)),('zero weights',base|dict(weights=dict(price=0,year=0,mileage=0,economy=0,engine=0,brand=0))),('null weights',base|dict(weights=None)),('null category',base|dict(fuel=None)),('year',base|dict(minYear=2060)),('negative mileage',base|dict(maxMileageKm=-1))]:
    check('Reject '+name,call('/api/recommend',body)[0]==400)
check('Malformed JSON rejected',call('/api/recommend',raw=b'{broken')[0]==400)
check('Unknown car rejected',call('/api/cars/invalid')[0]==404)
check('Invalid prediction rejected',call('/api/predict',car|dict(engineSize=0))[0]==400)
check('Empty list stays empty',json.loads(call('/api/recommend',base|dict(minPrice=0,maxPrice=101,minYear=2020,maxMileageKm=1))[1])['items']==[])
check('Secret source unavailable',call('/data/model.json')[0]==404)
out=Path(__file__).resolve().parents[1]/'results/http-verification.json';out.write_text(json.dumps(dict(passed=len(checks),baseUrl=url,checks=checks),ensure_ascii=False,indent=2),'utf-8')
print('PASS:',len(checks),'HTTP checks')
