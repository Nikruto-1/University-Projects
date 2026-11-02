import test from 'node:test';
import assert from 'node:assert/strict';
import {execFileSync} from 'node:child_process';
import {fileURLToPath} from 'node:url';
import {join} from 'node:path';
const kind='rastrigin',tsp=kind==='tsp';
const base=(process.env.HANDOUT_BASE_URL||`http://127.0.0.1:${tsp?5171:5172}`).replace(/\/$/,'');
const root=fileURLToPath(new URL('../',import.meta.url));
const payload=tsp?{iterations:8,repeats:2,seed:17}:{population:10,generations:8,repeats:2,seed:17};
const path=`/api/examples/${kind}`;
const close=(a,b,eps=1e-8)=>assert.ok(Math.abs(a-b)<=eps*Math.max(1,Math.abs(a),Math.abs(b)),`${a} != ${b}`);
const get=async p=>{const r=await fetch(base+p);assert.equal(r.status,200);return r.json();};
async function post(body){const r=await fetch(base+path+'/run',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify(body)});return {status:r.status,data:await r.json()};}
let cached;async function result(){if(!cached){const r=await post(payload);assert.equal(r.status,200);cached=r.data;}return cached;}
test('exact worked-example configuration and complete client assets',async()=>{
 const c=await get(path+'/config');assert.equal(c.kind,kind);
 if(tsp)assert.deepEqual(c.points,[[30,50],[40,60],[20,20],[50,30],[60,70],[80,40],[10,30],[25,80],[55,10],[70,60]]);
 else{assert.equal(c.dimensions,10);assert.deepEqual(c.bounds,[-5.12,5.12]);assert.equal(c.settings.localIterations,30);assert.equal(c.settings.elitism,1);}
 for(const file of ['examples.html','example-app.js','example-styles.css']){const r=await fetch(base+'/'+file);assert.equal(r.status,200);assert.ok((await r.text()).length>200);}
});
test('every result has a valid independently calculated objective and reference',async()=>{
 const r=await result();assert.equal(r.source,'csharp');assert.equal(r.kind,kind);
 if(tsp){
  const d=r.points.map(a=>r.points.map(b=>Math.hypot(a[0]-b[0],a[1]-b[1])));let optimum=Infinity;
  function enumerate(route,unvisited,length){if(!unvisited.length){optimum=Math.min(optimum,length+d[route.at(-1)][0]);return;}for(const next of unvisited)enumerate([...route,next],unvisited.filter(x=>x!==next),length+d[route.at(-1)][next]);}
  enumerate([0],Array.from({length:9},(_,i)=>i+1),0);close(r.reference,optimum);
  for(const a of r.algorithms)for(const run of a.runs){assert.deepEqual([...run.tour].sort((a,b)=>a-b),Array.from({length:10},(_,i)=>i));const value=run.tour.reduce((sum,x,i)=>sum+d[x][run.tour[(i+1)%10]],0);close(run.best,value);assert.ok(run.best>=optimum-1e-8);}
 }else{
  assert.equal(r.reference,0);assert.deepEqual(r.referenceSolution,Array(10).fill(0));
  for(const a of r.algorithms)for(const run of a.runs){assert.equal(run.solution.length,10);assert.ok(run.solution.every(x=>x>=-5.12&&x<=5.12));close(run.best,100+run.solution.reduce((s,x)=>s+x*x-10*Math.cos(2*Math.PI*x),0));assert.ok(run.best>=0);}
 }
});
test('all repeated histories, statistics and evaluation counts match their definitions',async()=>{
 const r=await result(),budget=tsp?payload.iterations:payload.generations;
 for(const a of r.algorithms){
  assert.equal(a.runs.length,2);assert.deepEqual(a.runs.map(x=>x.seed),[17,18]);
  const mean=a.runs.reduce((s,x)=>s+x.best,0)/2;close(a.meanBest,mean);close(a.sdBest,Math.sqrt(a.runs.reduce((s,x)=>s+(x.best-mean)**2,0)));
  close(a.minBest,Math.min(...a.runs.map(x=>x.best)));close(a.maxBest,Math.max(...a.runs.map(x=>x.best)));
  for(let i=0;i<=budget;i++)close(a.meanHistory[i],a.runs.reduce((s,x)=>s+x.history[i],0)/2);
  for(const run of a.runs){assert.equal(run.history.length,budget+1);for(let i=1;i<run.history.length;i++)assert.ok(run.history[i]<=run.history[i-1]+1e-9);close(run.history.at(-1),run.best);assert.ok(run.elapsedMs>0);assert.ok(run.evaluations>0);if(!tsp){assert.equal(run.evaluations,payload.population*(budget+1)+(a.algorithm==='memetic'?budget*5*31:0));close(run.efficiency,1/(run.best+1e-12)/(run.elapsedMs/1000));}}
 }
});
test('seed repeats solutions and histories through a fresh API request',async()=>{
 const a=await result(),again=await post(payload);assert.equal(again.status,200);
 for(let i=0;i<a.algorithms.length;i++)for(let j=0;j<2;j++){const x=a.algorithms[i].runs[j],y=again.data.algorithms[i].runs[j];assert.deepEqual(x.history,y.history);assert.deepEqual(tsp?x.tour:x.solution,tsp?y.tour:y.solution);assert.equal(x.evaluations,y.evaluations);}
});
// Linux and Windows libm may differ in the last floating-point bit; seed repeatability above stays exact.
test('standalone C# console and HTTP API share the same real implementation',async()=>{
 const a=await result(),assembly=tsp?'TspSwarmExample':'RastriginEvolutionExample';
 const dll=join(root,'examples',tsp?'tsp-swarm':'rastrigin-evolution','bin','Release','net8.0',assembly+'.dll');
 const args=Object.entries(payload).flatMap(([k,v])=>['--'+k,String(v)]);
 const cli=JSON.parse(execFileSync('dotnet',[dll,...args],{encoding:'utf8',timeout:30000}));
 for(let i=0;i<a.algorithms.length;i++)for(let j=0;j<2;j++){const x=a.algorithms[i].runs[j],y=cli.algorithms[i].runs[j];assert.equal(x.history.length,y.history.length);x.history.forEach((value,k)=>close(value,y.history[k]));close(x.best,y.best);assert.equal(x.evaluations,y.evaluations);}
});
test('invalid budgets are rejected and one repeat uses undefined sample SD',async()=>{
 for(const change of tsp?[{iterations:0},{iterations:501},{repeats:0},{repeats:6},{seed:-1},{seed:1000000,repeats:2}]:[{population:1},{generations:0},{generations:401},{repeats:0},{repeats:11},{seed:1000000,repeats:2}])assert.equal((await post({...payload,...change})).status,400);
 const one=await post({...payload,repeats:1,seed:1000000});assert.equal(one.status,200);assert.ok(one.data.algorithms.every(a=>a.sdBest===null));
});
