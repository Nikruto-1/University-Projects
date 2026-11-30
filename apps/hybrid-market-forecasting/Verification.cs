using System.Text.Json;
using System.Security.Cryptography;
namespace HybridMarketForecast;
public static class Verification
{
 public static object Run(string root)
 {
  var checks=new List<object>();int passed=0;void Check(string name,bool ok){checks.Add(new{name,passed=ok});if(!ok)throw new InvalidOperationException("Verification failed: "+name);passed++;}
  bool Near(double a,double b,double e=1e-9)=>Math.Abs(a-b)<e;
  bool Reject(Action a){try{a();return false;}catch(ArgumentException){return true;}}
  using var provenance=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"provenance.json")));Check("immutable example and independent reference digests",provenance.RootElement.GetProperty("sha256").EnumerateObject().All(p=>Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(Path.Combine(root,p.Name))))==p.Value.GetString()));
  var bars=MarketData.Generate(10000,9);Check("10000 genuine generated records",bars.Length==10000&&bars.All(b=>b.Close>0&&b.Open>0&&double.IsFinite(b.Volume)));
  Check("strictly chronological business dates",bars.Zip(bars.Skip(1),(a,b)=>DateOnly.Parse(a.Date)<DateOnly.Parse(b.Date)).All(x=>x)&&bars.All(b=>DateOnly.Parse(b.Date).DayOfWeek is not(DayOfWeek.Saturday or DayOfWeek.Sunday)));
  string csv=MarketData.Csv(bars);var parsed=MarketData.Parse(csv);Check("complete nine-column CSV roundtrip",parsed.SequenceEqual(bars));
  byte[] Compress(string text){using var output=new MemoryStream();using(var gzip=new System.IO.Compression.GZipStream(output,System.IO.Compression.CompressionLevel.Optimal,leaveOpen:true)){gzip.Write(System.Text.Encoding.UTF8.GetBytes(text));}return output.ToArray();}
  Check("gzip upload preserves every CSV byte",CompressedCsv.ReadAsync(new MemoryStream(Compress(csv))).GetAwaiter().GetResult()==csv);
  Check("decompressed size is bounded",Reject(()=>CompressedCsv.ReadAsync(new MemoryStream(Compress(new string('x',100))),maximum:20).GetAwaiter().GetResult()));
  bool invalidGzip=false;try{CompressedCsv.ReadAsync(new MemoryStream([1,2,3,4,5])).GetAwaiter().GetResult();}catch(System.IO.InvalidDataException){invalidGzip=true;}Check("malformed compressed upload is rejected",invalidGzip);
  Check("deterministic generated CSV",MarketData.Sha(csv)==MarketData.Sha(MarketData.Csv(MarketData.Generate(10000,9))));
  Check("seed changes observations",bars[100].Close!=MarketData.Generate(10000,10)[100].Close);
  Check("invalid record limits rejected",Reject(()=>MarketData.Generate(9999,9))&&Reject(()=>MarketData.Generate(50001,9)));
  Check("inconsistent indicators rejected",Reject(()=>MarketData.Parse(csv.Replace("sma_5","bad_header")))&&Reject(()=>MarketData.Parse(csv.Replace(bars[30].Date,bars[29].Date))));
  var samples=MarketData.Samples(bars);Check("9979 causal supervised pairs",samples.Length==9979&&samples.All(s=>s.TargetRow==s.FeatureRow+1&&s.Date==bars[s.TargetRow].Date));
  Check("target and actual next close agree",samples.All(s=>Near(s.BaseClose*Math.Exp(s.Y),s.Actual,1e-8)));
  Check("features ignore future bars",MarketData.Feature(bars,100).SequenceEqual(MarketData.Feature(bars.Take(101).ToArray(),100)));
  var std=new Standardizer([[2,3],[4,3],[6,3]]);Check("population scaler and constant feature guard",Near(std.Mean[0],4)&&Near(std.Scale[0],Math.Sqrt(8d/3))&&std.Scale[1]==1&&Near(std.Transform([4,3])[1],0));
  using var reference=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"numeric-reference.json")));var r=reference.RootElement;var rx=r.GetProperty("ridgeX").EnumerateArray().Select(a=>a.EnumerateArray().Select(v=>v.GetDouble()).ToArray()).ToArray();var ry=r.GetProperty("ridgeY").EnumerateArray().Select(v=>v.GetDouble()).ToArray();var rb=Numerics.Ridge(rx,ry,.05);Check("ridge independently matches NumPy solve",rb.Zip(r.GetProperty("coefficients").EnumerateArray(),(a,b)=>Near(a,b.GetDouble(),1e-10)).All(x=>x));
  Check("polynomial includes bias and no unwanted interactions",Polynomial.Expand([2,3],[1,2]).SequenceEqual(new double[]{1,2,3,4,9}));
  var scores=Numerics.Evaluate([1,2,3],[1,2,3],[.1,-.2,.3],[.1,-.2,.3]);Check("known perfect forecast metrics",scores.Rmse==0&&scores.Mae==0&&scores.R2==1&&scores.DirectionAccuracy==1);
  var bad=Numerics.Evaluate([1,2,3],[4,5,6],[1,1,1],[0,0,0]);Check("negative R2 retained",bad.R2<0&&Near(bad.Rmse,3)&&bad.DirectionAccuracy==0);
  var net=new Neural(2,3,9);double[] point=[.2,-.7];var gradient=new double[net.Weights.Length];net.Forward(point,gradient,.4);bool derivative=true;for(int j=0;j<gradient.Length;j++){double old=net.Weights[j],eps=1e-6;net.Weights[j]=old+eps;double high=Math.Pow(net.Forward(point)-.4,2);net.Weights[j]=old-eps;double low=Math.Pow(net.Forward(point)-.4,2);net.Weights[j]=old;derivative&=Near(gradient[j],(high-low)/(2*eps),1e-7);}Check("MLP analytic gradient independently finite-differenced",derivative);
  double[][] nx=Enumerable.Range(0,100).Select(i=>new[]{(i-50)/50d,Math.Sin(i)}).ToArray();var ny=nx.Select(a=>.2*a[0]-.1*a[1]).ToArray();net.Fit(nx,ny,120,9,default);Check("Adam actually learns a known function",net.History[^1].Loss<net.History[0].Loss*.2);
  var search=Genetic.Search(a=>Math.Pow(a[0]-.25,2),[0],[1],20,20,9,default);Check("GA bounded best-so-far history",search.Genes[0]>=0&&search.Genes[0]<=1&&search.History.Zip(search.History.Skip(1),(a,b)=>b.Loss<=a.Loss).All(x=>x));
  Check("GA improves a known optimum",search.Score<.001);
  double[] signals=[.001,.002,.003,.004],returns=[.01,-.02,.04,-.01];var opts=new Options{Epochs=5,Population=12,Generations=5};var selected=Trading.Select(signals,returns,opts,default);var candidates=new[]{0,.001,.002,.003,.004,.02};var brute=candidates.Select(t=>Math.Log(1+Trading.Evaluate("test",signals,returns,t,opts.FeeBps).NetReturn)).Max();
  Check("exact strategy optimum independently brute-forced",Near(selected.ExactLogGrowth,brute)&&selected.ExactLogGrowth+1e-10>=selected.GaLogGrowth);
  var trade=Trading.Evaluate("test",[1,0],[.01,.5],0,10);Check("next-open intraday fees charged twice per trade",Near(trade.NetReturn,1.01*.999/1.001-1)&&trade.Transactions==2&&trade.TradingDays==1);
  Check("cash stays flat",Trading.Evaluate("cash",[0,0],[.3,-.4],0,5).NetReturn==0);
  var draw=Trading.Evaluate("draw",[1,1],[.1,-.2],0,0);Check("drawdown includes initial capital",Near(draw.NetReturn,-.12)&&Near(draw.MaxDrawdown,.2));
  Check("invalid model options rejected",Reject(()=>new Options{Epochs=0}.Validate())&&Reject(()=>new Options{FeeBps=double.NaN}.Validate()));
  var result=Experiments.Run(bars,opts);Check("complete three-method experiment and split",result.Methods.Length==3&&result.TrainRows==5987&&result.ValidationRows==1995&&result.TestRows==1997);
  Check("test predictions cover every test row",result.Methods.All(m=>m.Predictions.Length==1997&&m.Predictions.All(double.IsFinite)));
  Check("all three hybrid components contribute",result.Selection.Degree>=1&&result.Selection.Degree<=3&&result.Selection.ResidualWeight>=.1&&result.Selection.ResidualWeight<=1.5&&result.ModelDetails.Length==7);
  Check("persistence predictions are last known prices",result.Persistence.Predictions.SequenceEqual(result.BaseClose));
  Check("threshold fixed before holdout",result.Strategies[0].Threshold==result.StrategySelection.ExactThreshold&&result.Strategies[0].Equity.Length==1997);
  var again=Experiments.Run(bars,opts);Check("fixed seed repeats predictions exactly",result.Methods[2].Predictions.SequenceEqual(again.Methods[2].Predictions));
  int boundary=result.TrainRows+result.ValidationRows;var poisoned=samples.Select((s,i)=>i<boundary?s:s with{X=s.X.Select(v=>v+1).ToArray(),Y=s.Y+.001,IntradayReturn=s.IntradayReturn+.001}).ToArray();var audit=Experiments.Run(bars,opts,overrideSamples:poisoned);
  Check("poisoning holdout cannot alter scaler or trained weights",result.TrainMean.SequenceEqual(audit.TrainMean)&&JsonSerializer.Serialize(result.ModelDetails)==JsonSerializer.Serialize(audit.ModelDetails));
  Check("poisoning holdout cannot change model or strategy selection",result.Selection.Degree==audit.Selection.Degree&&result.Selection.ResidualWeight==audit.Selection.ResidualWeight&&result.StrategySelection.ExactThreshold==audit.StrategySelection.ExactThreshold);
  var large=Experiments.Run(MarketData.Generate(50000,9),opts with{Records=50000});Check("full 50000 records are processed and forecast",large.Records==50000&&large.SupervisedRows==49979&&large.Methods.All(m=>double.IsFinite(m.Quality.Rmse)&&m.Predictions.Length==large.TestRows));
  Check("last date forecasts next business session",MarketData.NextDay(new(2026,11,27))==new DateOnly(2026,11,30));
  Check("known Gaussian singleton fuzzy prediction",Near(HandoutExample.Fuzzy([[.2,.2]],[.2,.3,.8],1)[0],.8,1e-9));
  Check("known 10x10 PSO network layout",Near(HandoutExample.NeuralForward(new double[10],new double[121]),0));
  using var example=JsonDocument.Parse(JsonSerializer.Serialize(HandoutExample.Run(root)));var ex=example.RootElement;Check("all three energy hybrids really execute",ex.GetProperty("methods").GetArrayLength()==3&&ex.GetProperty("actual").GetArrayLength()==198);
  Check("energy corrected chronology and finite negative-capable metrics",ex.GetProperty("testIds")[0].GetInt32()==792&&ex.GetProperty("methods").EnumerateArray().All(m=>double.IsFinite(m.GetProperty("r2").GetDouble())));
  Check("literal random-coefficient defect separated from learned EA",ex.GetProperty("sourcePredictDiagnostic").GetProperty("rmse").GetDouble()!=ex.GetProperty("methods")[2].GetProperty("rmse").GetDouble());
  return new{passed,failed=0,checks=checks.ToArray(),limits=new{minimum=10000,maximum=50000},protocol="Independent NumPy ridge, finite-difference gradient, known metric/cash/cost/optimum references, held-out poisoning, actual full 50000-row training and all three energy hybrids."};
 }
}
