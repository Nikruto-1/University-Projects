namespace HybridMarketForecast;
public sealed class Neural
{
 public int Inputs{get;} public int Hidden{get;} public double[] Weights{get;} public double TargetMean{get;private set;} public double TargetScale{get;private set;}=1;
 public List<FitTrace> History{get;}=[];
 public Neural(int inputs,int hidden,int seed){Inputs=inputs;Hidden=hidden;var r=new RandomSource((uint)seed);Weights=Enumerable.Range(0,inputs*hidden+2*hidden+1).Select(_=>.15*r.Normal()).ToArray();}
 public double Forward(double[] x,double[]? gradient=null,double target=0)
 {
  int b=Inputs*Hidden,o=b+Hidden;var h=new double[Hidden];double value=Weights[^1];for(int j=0;j<Hidden;j++){double z=Weights[b+j];for(int i=0;i<Inputs;i++)z+=x[i]*Weights[i*Hidden+j];h[j]=Math.Tanh(z);value+=h[j]*Weights[o+j];}
  if(gradient is not null){double dy=2*(value-target);gradient[^1]+=dy;for(int j=0;j<Hidden;j++){gradient[o+j]+=dy*h[j];double g=dy*Weights[o+j]*(1-h[j]*h[j]);gradient[b+j]+=g;for(int i=0;i<Inputs;i++)gradient[i*Hidden+j]+=g*x[i];}}
  return value;
 }
 public double Predict(double[] x)=>TargetMean+TargetScale*Forward(x);
 public void Fit(double[][] x,double[] y,int epochs,int seed,CancellationToken token)
 {
  TargetMean=y.Average();TargetScale=Math.Sqrt(y.Average(v=>(v-TargetMean)*(v-TargetMean)));if(TargetScale<1e-12)TargetScale=1;var target=y.Select(v=>(v-TargetMean)/TargetScale).ToArray();var r=new RandomSource((uint)seed);int[] order=Enumerable.Range(0,y.Length).ToArray();var moment=new double[Weights.Length];var variance=new double[Weights.Length];int step=0;
  double Loss()=>Numerics.Mse(y,x.Select(Predict).ToArray());History.Add(new(0,Loss()));
  for(int e=0;e<epochs;e++)
  {
   token.ThrowIfCancellationRequested();r.Shuffle(order);
   for(int start=0;start<order.Length;start+=128)
   {
    int count=Math.Min(128,order.Length-start);var g=new double[Weights.Length];for(int k=start;k<start+count;k++){int i=order[k];Forward(x[i],g,target[i]);}
    double norm=0;for(int j=0;j<g.Length;j++){g[j]=g[j]/count+1e-4*Weights[j];norm+=g[j]*g[j];}double clip=Math.Min(1,5/Math.Max(1e-12,Math.Sqrt(norm)));step++;
    for(int j=0;j<g.Length;j++){double v=g[j]*clip;moment[j]=.9*moment[j]+.1*v;variance[j]=.999*variance[j]+.001*v*v;Weights[j]-=.01*(moment[j]/(1-Math.Pow(.9,step)))/(Math.Sqrt(variance[j]/(1-Math.Pow(.999,step)))+1e-8);}
   }
   History.Add(new(e+1,Loss()));
  }
 }
}
