namespace HybridMarketForecast;
public static class Trading
{
 public static double Factor(double intraday,double feeBps){double f=feeBps/10000;return (1+intraday)*(1-f)/(1+f);}
 public static StrategyResult Evaluate(string method,double[] signals,double[] intraday,double threshold,double feeBps)
 {
  double wealth=1,peak=1,drawdown=0;int active=0;var curve=new double[signals.Length];for(int i=0;i<signals.Length;i++){bool buy=signals[i]>threshold;if(buy){double factor=Factor(intraday[i],feeBps);if(factor<=0)throw new ArgumentException("Invalid daily return or fee.");wealth*=factor;active++;}peak=Math.Max(peak,wealth);drawdown=Math.Max(drawdown,1-wealth/peak);curve[i]=wealth;}
  return new(method,threshold,wealth-1,drawdown,active,2*active,curve);
 }
 public static StrategySelection Select(double[] signals,double[] intraday,Options o,CancellationToken token)
 {
  double Growth(double theta){double sum=0;for(int i=0;i<signals.Length;i++)if(signals[i]>theta){double f=Factor(intraday[i],o.FeeBps);if(f<=0)return -1e10;sum+=Math.Log(f);}return sum;}
  var ga=Genetic.Search(a=>-Growth(a[0]),[0],[.02],o.Population,o.Generations,o.Seed+701,token);
  var events=signals.Select((s,i)=>(Signal:s,Log:Math.Log(Factor(intraday[i],o.FeeBps)))).Where(x=>x.Signal>0&&x.Signal<=.02).GroupBy(x=>x.Signal).OrderBy(g=>g.Key).ToArray();
  double current=Growth(0),best=current,threshold=0;foreach(var e in events){current-=e.Sum(v=>v.Log);if(current>best+1e-12){best=current;threshold=e.Key;}}double upper=Growth(.02);if(upper>best+1e-12){best=upper;threshold=.02;}
  return new(ga.Genes[0],-ga.Score,threshold,Growth(threshold),events.Length+2,ga.History.Select(x=>new FitTrace(x.Iteration,-x.Loss)).ToArray());
 }
}
