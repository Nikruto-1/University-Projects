namespace HybridMarketForecast;
public sealed class Standardizer
{
 public double[] Mean{get;} public double[] Scale{get;}
 public Standardizer(double[][] x){Mean=Enumerable.Range(0,x[0].Length).Select(j=>x.Average(a=>a[j])).ToArray();Scale=Mean.Select((m,j)=>Math.Sqrt(x.Average(a=>(a[j]-m)*(a[j]-m)))).Select(s=>s<1e-12?1:s).ToArray();}
 public double[] Transform(double[] x)=>x.Select((v,j)=>(v-Mean[j])/Scale[j]).ToArray();
}
public static class Numerics
{
 public static double Mse(double[] y,double[] p)=>y.Zip(p,(a,b)=>(a-b)*(a-b)).Average();
 public static Scores Evaluate(double[] actual,double[] predicted,double[] trueReturns,double[] predictedReturns)
 {
  if(actual.Length<2||actual.Length!=predicted.Length||actual.Concat(predicted).Concat(trueReturns).Concat(predictedReturns).Any(x=>!double.IsFinite(x)))throw new ArgumentException("Invalid evaluation data.");
  double mse=Mse(actual,predicted),mean=actual.Average(),variance=actual.Average(a=>(a-mean)*(a-mean));
  return new(Math.Sqrt(mse),actual.Zip(predicted,(a,b)=>Math.Abs(a-b)).Average(),variance<1e-20?(mse<1e-20?1:0):1-mse/variance,Math.Sqrt(Mse(trueReturns,predictedReturns)),trueReturns.Zip(predictedReturns,(a,b)=>Math.Sign(a)==Math.Sign(b)?1d:0).Average());
 }
 public static double[] Ridge(double[][] x,double[] y,double lambda)
 {
  int m=x[0].Length;var a=new double[m,m];var b=new double[m];for(int k=0;k<x.Length;k++)for(int i=0;i<m;i++){b[i]+=x[k][i]*y[k];for(int j=0;j<=i;j++)a[i,j]+=x[k][i]*x[k][j];}
  for(int i=0;i<m;i++){if(i>0)a[i,i]+=lambda;for(int j=0;j<i;j++)a[j,i]=a[i,j];}
  var l=new double[m,m];for(int i=0;i<m;i++)for(int j=0;j<=i;j++){double v=a[i,j];for(int k=0;k<j;k++)v-=l[i,k]*l[j,k];if(i==j){if(v<=1e-18)throw new ArgumentException("Singular polynomial design.");l[i,j]=Math.Sqrt(v);}else l[i,j]=v/l[j,j];}
  var z=new double[m];for(int i=0;i<m;i++){double v=b[i];for(int j=0;j<i;j++)v-=l[i,j]*z[j];z[i]=v/l[i,i];}
  var result=new double[m];for(int i=m-1;i>=0;i--){double v=z[i];for(int j=i+1;j<m;j++)v-=l[j,i]*result[j];result[i]=v/l[i,i];}return result;
 }
}
public sealed class Polynomial(int[] degrees,double[] coefficients)
{
 public int[] Degrees{get;}=degrees; public double[] Coefficients{get;}=coefficients;
 public static double[] Expand(double[] x,int[] degrees)=>new[]{1d}.Concat(degrees.Where(d=>d>0).SelectMany(d=>x.Select(v=>Math.Pow(v,d)))).ToArray();
 public static Polynomial Fit(double[][] x,double[] y,int[] degrees,double lambda=.05)=>new(degrees,Numerics.Ridge(x.Select(a=>Expand(a,degrees)).ToArray(),y,lambda));
 public double Predict(double[] x){var a=Expand(x,Degrees);double sum=0;for(int i=0;i<a.Length;i++)sum+=a[i]*Coefficients[i];return sum;}
}
