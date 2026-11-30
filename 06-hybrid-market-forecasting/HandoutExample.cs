using System.Globalization;
using System.Text.Json;
using System.Diagnostics;
namespace HybridMarketForecast;
public static class HandoutExample
{
 public static double NeuralForward(double[] x,double[] w,int hidden=10)
 {
  int b=x.Length*hidden,o=b+hidden;double output=w[^1];for(int j=0;j<hidden;j++){double z=w[b+j];for(int i=0;i<x.Length;i++)z+=x[i]*w[i*hidden+j];output+=w[o+j]/(1+Math.Exp(-Math.Clamp(z,-500,500)));}return output;
 }
 public static double[] Fuzzy(double[][] x,double[] parameters,int rules=5)=>x.Select(a=>
 {
  double sum=0,weighted=0;for(int j=0;j<rules;j++){double center=parameters[2*j],width=parameters[2*j+1],distance=a.Average(v=>(v-center)*(v-center));double membership=Math.Exp(-distance/(2*Math.Max(1e-24,width*width)));sum+=membership;weighted+=membership*parameters[2*rules+j];}return weighted/(sum+1e-10);
 }).ToArray();
 public static object Run(string root,int seed=9,bool sourceProtocol=false,CancellationToken token=default)
 {
  if(seed<1||seed>1000000)throw new ArgumentException("Example seed 1–1000000.");
  var series=File.ReadAllLines(Path.Combine(root,"energy.csv")).Skip(1).Select(l=>double.Parse(l.Split(',')[1],CultureInfo.InvariantCulture)).ToArray();if(series.Length!=1000)throw new ArgumentException("Expected 1000 handout samples.");
  var rawX=Enumerable.Range(0,990).Select(i=>series.Skip(i).Take(10).ToArray()).ToArray();var rawY=series.Skip(10).ToArray();int[] train,test;
  if(sourceProtocol){using var split=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"energy-split.json")));train=split.RootElement.GetProperty("train").EnumerateArray().Select(v=>v.GetInt32()).ToArray();test=split.RootElement.GetProperty("test").EnumerateArray().Select(v=>v.GetInt32()).ToArray();}else{train=Enumerable.Range(0,792).ToArray();test=Enumerable.Range(792,198).ToArray();}
  var scalerIds=sourceProtocol?Enumerable.Range(0,990).ToArray():train;var min=Enumerable.Range(0,10).Select(j=>scalerIds.Min(i=>rawX[i][j])).ToArray();var span=Enumerable.Range(0,10).Select(j=>scalerIds.Max(i=>rawX[i][j])-min[j]).ToArray();double ymin=scalerIds.Min(i=>rawY[i]),yscale=scalerIds.Max(i=>rawY[i])-ymin;
  var x=rawX.Select(a=>a.Select((v,j)=>(v-min[j])/Math.Max(1e-12,span[j])).ToArray()).ToArray();var tx=train.Select(i=>x[i]).ToArray();var y=train.Select(i=>(rawY[i]-ymin)/yscale).ToArray();var hx=test.Select(i=>x[i]).ToArray();var truth=test.Select(i=>rawY[i]).ToArray();var methods=new List<object>();var sw=Stopwatch.StartNew();
  var fuzzy=Genetic.Search(a=>Numerics.Mse(y,Fuzzy(tx,a)),new double[15],Enumerable.Repeat(1d,15).ToArray(),50,30,seed,token,sourceMode:true);double fuzzyMs=sw.Elapsed.TotalMilliseconds;
  object Result(string method,double[] normalized,double ms,object parameters,FitTrace[] history){var prediction=normalized.Select(v=>ymin+yscale*v).ToArray();var quality=Numerics.Evaluate(truth,prediction,new double[truth.Length],new double[truth.Length]);return new{method,rmse=quality.Rmse,mae=quality.Mae,r2=quality.R2,fitMilliseconds=ms,predictions=prediction,parameters,history};}
  methods.Add(Result("Fuzzy + GA",Fuzzy(hx,fuzzy.Genes),fuzzyMs,new{rules=5,parameters=fuzzy.Genes},fuzzy.History));
  sw.Restart();var rng=new RandomSource((uint)(seed+101));const int dims=121;var particles=Enumerable.Range(0,30).Select(_=>Enumerable.Range(0,dims).Select(_=>-1+2*rng.Next()).ToArray()).ToArray();var velocities=Enumerable.Range(0,30).Select(_=>Enumerable.Range(0,dims).Select(_=>-.1+.2*rng.Next()).ToArray()).ToArray();var personal=particles.Select(a=>(double[])a.Clone()).ToArray();var personalScores=Enumerable.Repeat(double.PositiveInfinity,30).ToArray();var best=new double[dims];double bestScore=double.PositiveInfinity;var history=new List<FitTrace>();
  for(int iteration=0;iteration<50;iteration++)
  {
   token.ThrowIfCancellationRequested();for(int k=0;k<30;k++){double score=Numerics.Mse(y,tx.Select(a=>NeuralForward(a,particles[k])).ToArray());if(score<personalScores[k]){personalScores[k]=score;personal[k]=(double[])particles[k].Clone();}if(score<bestScore){bestScore=score;best=(double[])particles[k].Clone();}}
   history.Add(new(iteration,bestScore));for(int k=0;k<30;k++)for(int j=0;j<dims;j++){velocities[k][j]=.7*velocities[k][j]+1.5*rng.Next()*(personal[k][j]-particles[k][j])+1.5*rng.Next()*(best[j]-particles[k][j]);particles[k][j]+=velocities[k][j];}
  }
  double psoMs=sw.Elapsed.TotalMilliseconds;methods.Add(Result("Neural + PSO",hx.Select(a=>NeuralForward(a,best)).ToArray(),psoMs,new{inputs=10,hidden=10,particles=30,iterations=50,inertia=.7,cognitive=1.5,social=1.5,weights=best},history.ToArray()));
  sw.Restart();var cache=new Dictionary<int,(Polynomial Model,double Score)>();
  (Polynomial Model,double Score) Fit(double[] bits)
  {
   int mask=Enumerable.Range(0,4).Sum(i=>bits[i]>.5?1<<i:0);if(cache.TryGetValue(mask,out var old))return old;
   int[] degrees=Enumerable.Range(0,4).Where(i=>(mask&(1<<i))!=0).ToArray();if(degrees.Length==0)return(new Polynomial([], [0]),1e10);
   var model=Polynomial.Fit(tx,y,degrees,1e-8);var predicted=tx.Select(model.Predict).ToArray();double score=Numerics.Mse(y,predicted)+y.Zip(predicted,(a,b)=>Math.Abs(a-b)).Average();cache[mask]=(model,score);return(model,score);
  }
  var ea=Genetic.Search(a=>Fit(a).Score,new double[4],Enumerable.Repeat(1d,4).ToArray(),40,25,seed+201,token,sourceMode:true,crossover:.6,mutation:.3,bits:true);var learned=Fit(ea.Genes).Model;double eaMs=sw.Elapsed.TotalMilliseconds;
  methods.Add(Result("Evolution + polynomial (stored coefficients)",hx.Select(learned.Predict).ToArray(),eaMs,new{mask=ea.Genes,degrees=learned.Degrees,coefficients=learned.Coefficients,ridge=1e-8},ea.History));
  var diagnosticRng=new RandomSource((uint)(seed+301));var untrained=Enumerable.Range(0,learned.Coefficients.Length).Select(_=>.1*diagnosticRng.Normal()).ToArray();var literal=new Polynomial(learned.Degrees,untrained);
  var diagnostic=Result("Literal source predict(): random coefficients",hx.Select(literal.Predict).ToArray(),0,new{untrainedCoefficients=untrained},[]);
  return new{seed,protocol=sourceProtocol?"source random split + full scaler (leakage)":"corrected chronological split + train-only scaler",records=1000,window=10,train=train.Length,test=test.Length,trainIds=train,testIds=test,actual=truth,methods=methods.ToArray(),sourcePredictDiagnostic=diagnostic,notes=new[]{"Input series and source random split exactly match NumPy seed42; C# algorithm random streams are explicitly different.","The supplied fuzzy code is Gaussian weighted singleton output, not a full Mamdani rule system.","The source evolution predict() discards learned coefficients. The working model stores them; the literal untrained output is displayed separately.","A small 1e-8 ridge replaces the source SVD least-squares solver for numerical stability; degree-zero bits still only leave the intercept, as in the source.","PSO is a finite stochastic search and cannot guarantee avoidance of local minima. Negative R2 is retained, not clipped to a 0..1 axis."}};
 }
}
