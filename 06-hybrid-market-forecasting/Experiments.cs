using System.Diagnostics;
namespace HybridMarketForecast;
public static class Experiments
{
 public static ForecastResult Run(Bar[] bars,Options o,CancellationToken token=default,Sample[]? overrideSamples=null)
 {
  o.Validate();var all=overrideSamples??MarketData.Samples(bars);int train=(int)(all.Length*.6),validation=(int)(all.Length*.2),test=all.Length-train-validation;var fit=all.Take(train).ToArray();var tune=all.Skip(train).Take(validation).ToArray();var holdout=all.Skip(train+validation).ToArray();
  var scaler=new Standardizer(fit.Select(r=>r.X).ToArray());var x=all.Select(r=>scaler.Transform(r.X)).ToArray();var tx=x.Take(train).ToArray();var y=fit.Select(r=>r.Y).ToArray();var vx=x.Skip(train).Take(validation).ToArray();var hx=x.Skip(train+validation).ToArray();var vy=tune.Select(r=>r.Y).ToArray();var next=scaler.Transform(MarketData.Feature(bars,bars.Length-1));
  var polys=new Polynomial[3];var residuals=new Neural[3];var polyTime=new double[3];double residualTime=0;var sw=new Stopwatch();var detail=new List<object>();
  for(int degree=1;degree<=3;degree++)
  {
   token.ThrowIfCancellationRequested();sw.Restart();polys[degree-1]=Polynomial.Fit(tx,y,Enumerable.Range(1,degree).ToArray());polyTime[degree-1]=sw.Elapsed.TotalMilliseconds;
   var target=y.Select((v,i)=>v-polys[degree-1].Predict(tx[i])).ToArray();sw.Restart();var net=new Neural(8,8,o.Seed+degree*31);net.Fit(tx,target,o.Epochs,o.Seed+degree*43,token);residualTime+=sw.Elapsed.TotalMilliseconds;residuals[degree-1]=net;
  }
  sw.Restart();var standalone=new Neural(8,8,o.Seed+401);standalone.Fit(tx,y,o.Epochs,o.Seed+409,token);double neuralTime=sw.Elapsed.TotalMilliseconds;
  var pv=polys.Select(p=>vx.Select(p.Predict).ToArray()).ToArray();var rv=residuals.Select(n=>vx.Select(n.Predict).ToArray()).ToArray();int Degree(double v)=>(int)Math.Clamp(Math.Round(v,MidpointRounding.AwayFromZero),1,3)-1;
  double Loss(double[] a){int d=Degree(a[0]);double s=0;for(int i=0;i<vy.Length;i++){double e=vy[i]-pv[d][i]-a[1]*rv[d][i];s+=e*e;}return s/vy.Length;}
  sw.Restart();var selected=Genetic.Search(Loss,[1,.1],[3,1.5],o.Population,o.Generations,o.Seed+503,token);double gaTime=sw.Elapsed.TotalMilliseconds;int chosen=Degree(selected.Genes[0]);double blend=selected.Genes[1];var selection=new ModelSelection(chosen+1,blend,selected.Score,selected.History);
  // The standalone polynomial degree is selected using validation only.
  int pd=Enumerable.Range(0,3).MinBy(d=>Numerics.Mse(vy,pv[d]));
  double Hybrid(double[] a)=>polys[chosen].Predict(a)+blend*residuals[chosen].Predict(a);
  double[] signals=vx.Select(Hybrid).ToArray();var strategySelection=Trading.Select(signals,tune.Select(r=>r.IntradayReturn).ToArray(),o,token);
  var actual=holdout.Select(r=>r.Actual).ToArray();var baseClose=holdout.Select(r=>r.BaseClose).ToArray();var trueReturns=holdout.Select(r=>r.Y).ToArray();
  MethodResult Method(string method,Func<double[],double> predict,double time){var r=hx.Select(predict).ToArray();var prices=r.Select((v,i)=>baseClose[i]*Math.Exp(v)).ToArray();return new(method,Numerics.Evaluate(actual,prices,trueReturns,r),time,prices,r,bars[^1].Close*Math.Exp(predict(next)));}
  MethodResult[] methods=[Method("Polynomial ridge",polys[pd].Predict,polyTime.Sum()),Method("Neural MLP",standalone.Predict,neuralTime),Method("GA + polynomial + neural",Hybrid,polyTime.Sum()+residualTime+gaTime)];
  var persistence=Method("Persistence",_=>0,0);var intraday=holdout.Select(r=>r.IntradayReturn).ToArray();var strategies=new[]{Trading.Evaluate("Optimized hybrid rule",methods[2].PredictedLogReturns,intraday,strategySelection.ExactThreshold,o.FeeBps),Trading.Evaluate("Always intraday long",Enumerable.Repeat(1d,test).ToArray(),intraday,0,o.FeeBps),Trading.Evaluate("Cash",new double[test],intraday,0,o.FeeBps)};
  foreach(var(d,i) in polys.Select((p,i)=>(p,i)))detail.Add(new{kind="polynomial",degree=i+1,d.Degrees,d.Coefficients,selectedStandalone=i==pd,selectedHybrid=i==chosen});
  foreach(var(n,i) in residuals.Select((p,i)=>(p,i)))detail.Add(new{kind="residual-mlp",degree=i+1,n.Inputs,n.Hidden,n.Weights,n.TargetMean,n.TargetScale,history=n.History});detail.Add(new{kind="standalone-mlp",standalone.Inputs,standalone.Hidden,standalone.Weights,standalone.TargetMean,standalone.TargetScale,history=standalone.History});
  return new(o,bars.Length,all.Length,train,validation,test,MarketData.Features,scaler.Mean,scaler.Scale,MarketData.Sha(MarketData.Csv(bars)),"synthetic generated or user-provided CSV; provenance is supplied separately",holdout.Select(r=>r.Date).ToArray(),actual,baseClose,intraday,methods,persistence,selection,strategySelection,strategies,new{asOf=bars[^1].Date,nextSession=MarketData.NextDay(DateOnly.Parse(bars[^1].Date)).ToString("yyyy-MM-dd"),lastClose=bars[^1].Close,predictions=methods.Select(m=>new{m.Method,price=m.NextPrice}),hybridLogReturn=Hybrid(next),signal=Hybrid(next)>strategySelection.ExactThreshold?"long-at-next-open":"cash",threshold=strategySelection.ExactThreshold},detail.ToArray(),new{trainFrom=fit[0].Date,trainTo=fit[^1].Date,validationFrom=tune[0].Date,validationTo=tune[^1].Date,testFrom=holdout[0].Date,testTo=holdout[^1].Date},"Chronological 60/20/20: fit only first60%; select model and threshold only middle20%; evaluate once on final20%. Target=next-session close log return. Trade next open→same close, flat overnight, 2 fees on each active day. Exact threshold optimum is restricted to fixed hybrid signals and validation, never promised for test or real markets.");
 }
}
