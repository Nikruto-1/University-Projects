using System.Globalization;
using System.Security.Cryptography;
using System.Text;
namespace HybridMarketForecast;
public static class MarketData
{
 static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
 public static readonly string[] Features=["log_return_1","log_return_5","close_to_sma_5","close_to_sma_20","rsi_14_centered","volatility_10","log_volume_change","market_log_return_1"];
 public static DateOnly NextDay(DateOnly date){do{date=date.AddDays(1);}while(date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday);return date;}
 public static Bar[] Generate(int count,int seed)
 {
  if(count<10000||count>50000||seed<1)throw new ArgumentException("Generate 10000–50000 rows with a positive seed.");
  var rng=new RandomSource((uint)seed);var dates=new DateOnly[count];dates[^1]=new(2026,11,27);for(int i=count-2;i>=0;i--){var d=dates[i+1];do{d=d.AddDays(-1);}while(d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday);dates[i]=d;}
  var bars=new Bar[count];double close=100,index=1000,previousReturn=0,previousMarket=0;
  for(int i=0;i<count;i++)
  {
   // Each return depends only on the already observed state and fresh noise.
   double market=.00012+.15*previousMarket+.004*rng.Normal(),gap=.0015*rng.Normal();
   double drift=.0001+.22*previousReturn-.08*previousReturn*previousReturn*Math.Sign(previousReturn)+.2*previousMarket+.0012*Math.Sin(i/23d);
   double intraday=drift+.004*rng.Normal(),open=close*Math.Exp(gap);close=open*Math.Exp(intraday);index*=Math.Exp(market);
   double volume=1e6*Math.Exp(.3*rng.Normal()+18*Math.Abs(previousReturn));bars[i]=WithIndicators(bars,i,dates[i].ToString("yyyy-MM-dd",Inv),open,close,volume,index);previousReturn=gap+intraday;previousMarket=market;
  }
  return bars;
 }
 static Bar WithIndicators(Bar[] prior,int i,string date,double open,double close,double volume,double index)
 {
  double C(int j)=>j==i?close:prior[j].Close;
  double Average(int n)=>Enumerable.Range(Math.Max(0,i-n+1),Math.Min(n,i+1)).Average(C);
  var returns=Enumerable.Range(Math.Max(1,i-9),Math.Min(10,i)).Select(j=>Math.Log(C(j)/C(j-1))).ToArray();double mean=returns.Length>0?returns.Average():0;
  double gain=0,loss=0;for(int j=Math.Max(1,i-13);j<=i;j++){double d=C(j)-C(j-1);gain+=Math.Max(0,d);loss+=Math.Max(0,-d);}
  double rsi=gain+loss<1e-14?50:Math.Clamp(100*gain/(gain+loss),0,100),vol=returns.Length==0?0:Math.Sqrt(returns.Average(r=>(r-mean)*(r-mean)));
  return new(date,open,close,volume,index,Average(5),Average(20),rsi,vol);
 }
 public static string Csv(Bar[] a){var b=new StringBuilder("date,open,close,volume,market_index,sma_5,sma_20,rsi_14,volatility_10\n");foreach(var r in a)b.Append(r.Date).Append(',').AppendJoin(',',new[]{r.Open,r.Close,r.Volume,r.MarketIndex,r.Sma5,r.Sma20,r.Rsi14,r.Volatility10}.Select(x=>x.ToString("G17",Inv))).Append('\n');return b.ToString();}
 public static string Sha(string csv)=>Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(csv)));
 public static Bar[] Parse(string csv)
 {
  if(csv.Length>14000000)throw new ArgumentException("CSV is too large.");var lines=csv.Replace("\r","").Trim().Split('\n');if(lines[0].TrimStart('\ufeff')!="date,open,close,volume,market_index,sma_5,sma_20,rsi_14,volatility_10")throw new ArgumentException("Use the downloadable nine-column CSV schema.");
  if(lines.Length-1<10000||lines.Length-1>50000)throw new ArgumentException("CSV must contain 10000–50000 records.");var a=new Bar[lines.Length-1];DateOnly last=DateOnly.MinValue;
  for(int i=0;i<a.Length;i++)
  {
   var c=lines[i+1].Split(',');if(c.Length!=9||!DateOnly.TryParseExact(c[0],"yyyy-MM-dd",Inv,DateTimeStyles.None,out var date)||date<=last)throw new ArgumentException($"Invalid or unsorted date at row {i+2}.");last=date;
   var v=new double[8];for(int j=0;j<8;j++)if(!double.TryParse(c[j+1],NumberStyles.Float,Inv,out v[j])||!double.IsFinite(v[j]))throw new ArgumentException($"Invalid number at row {i+2}.");
   if(v.Take(6).Any(x=>x<=0)||v[6]<-1e-8||v[6]>100+1e-8||v[7]<0)throw new ArgumentException($"Invalid prices, volume or indicators at row {i+2}.");
   var expected=WithIndicators(a,i,c[0],v[0],v[1],v[2],v[3]);double[] calculated=[expected.Sma5,expected.Sma20,expected.Rsi14,expected.Volatility10];for(int j=0;j<4;j++)if(Math.Abs(calculated[j]-v[j+4])>1e-7*Math.Max(1,Math.Abs(calculated[j])))throw new ArgumentException($"Noncausal or inconsistent rolling indicator at row {i+2}; recompute from prior close values.");a[i]=expected;
  }
  return a;
 }
 public static double[] Feature(Bar[] a,int t)=>[Math.Log(a[t].Close/a[t-1].Close),Math.Log(a[t].Close/a[t-5].Close),a[t].Close/a[t].Sma5-1,a[t].Close/a[t].Sma20-1,(a[t].Rsi14-50)/50,a[t].Volatility10,Math.Log(a[t].Volume/a[t-1].Volume),Math.Log(a[t].MarketIndex/a[t-1].MarketIndex)];
 public static Sample[] Samples(Bar[] a)=>Enumerable.Range(20,a.Length-21).Select((t,i)=>new Sample(i,a[t+1].Date,t,t+1,Feature(a,t),Math.Log(a[t+1].Close/a[t].Close),a[t].Close,a[t+1].Close,a[t+1].Close/a[t+1].Open-1)).ToArray();
}
