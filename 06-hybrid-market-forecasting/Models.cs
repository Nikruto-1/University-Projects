namespace HybridMarketForecast;
public sealed record Options
{
 public int Records{get;init;}=10000;
 public int Seed{get;init;}=9;
 public int Epochs{get;init;}=15;
 public int Population{get;init;}=32;
 public int Generations{get;init;}=25;
 public double FeeBps{get;init;}=2;
 public void Validate(){if(Records<10000||Records>50000||Seed<1||Seed>1000000||Epochs<5||Epochs>30||Population<12||Population>64||Generations<5||Generations>60||!double.IsFinite(FeeBps)||FeeBps<0||FeeBps>50)throw new ArgumentException("Records 10000–50000; seed 1–1000000; epochs 5–30; population 12–64; generations 5–60; fee 0–50 bps per side.");}
}
public sealed class RandomSource(uint seed)
{
 uint state=seed==0?1:seed;
 public uint NextUInt(){state^=state<<13;state^=state>>17;state^=state<<5;return state;}
 public double Next()=>(NextUInt()+.5)/4294967296d;
 public int Int(int n)=>(int)(Next()*n);
 public double Normal()=>Math.Sqrt(-2*Math.Log(Next()))*Math.Cos(2*Math.PI*Next());
 public void Shuffle<T>(T[] a){for(int i=a.Length-1;i>0;i--){int j=Int(i+1);(a[i],a[j])=(a[j],a[i]);}}
}
public sealed record Bar(string Date,double Open,double Close,double Volume,double MarketIndex,double Sma5,double Sma20,double Rsi14,double Volatility10);
public sealed record Sample(int Id,string Date,int FeatureRow,int TargetRow,double[] X,double Y,double BaseClose,double Actual,double IntradayReturn);
public sealed record Scores(double Rmse,double Mae,double R2,double ReturnRmse,double DirectionAccuracy);
public sealed record FitTrace(int Iteration,double Loss);
public sealed record MethodResult(string Method,Scores Quality,double FitMilliseconds,double[] Predictions,double[] PredictedLogReturns,double NextPrice);
public sealed record StrategyResult(string Method,double Threshold,double NetReturn,double MaxDrawdown,int TradingDays,int Transactions,double[] Equity);
public sealed record StrategySelection(double GaThreshold,double GaLogGrowth,double ExactThreshold,double ExactLogGrowth,int Candidates,FitTrace[] GaHistory);
public sealed record ModelSelection(int Degree,double ResidualWeight,double ValidationMse,FitTrace[] History);
public sealed record ForecastResult(Options Options,int Records,int SupervisedRows,int TrainRows,int ValidationRows,int TestRows,string[] Features,double[] TrainMean,double[] TrainScale,string CsvSha256,string DataKind,string[] TestDates,double[] Actual,double[] BaseClose,double[] IntradayReturns,MethodResult[] Methods,MethodResult Persistence,ModelSelection Selection,StrategySelection StrategySelection,StrategyResult[] Strategies,object NextForecast,object[] ModelDetails,object Split,string Protocol);
