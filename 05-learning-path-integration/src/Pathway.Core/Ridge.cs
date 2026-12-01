namespace Pathway;
public sealed record RidgeModel(double Lambda,double[] Coefficients,int TrainingRows,string DataFingerprint)
{
 public double Predict(double[] features)=>features.Zip(Coefficients,(x,b)=>x*b).Sum();
 public static RidgeModel Fit(Dataset data,Rating[] rows,double lambda)
 {
  if(rows.Length==0||!double.IsFinite(lambda)||lambda<=0)throw new ArgumentException("Ridge needs observations and positive regularisation.");
  var a=new double[7,7];var b=new double[7];
  foreach(var r in rows){var x=data.Features(r.UserId,r.ItemId);for(int j=0;j<7;j++){b[j]+=x[j]*r.Value/rows.Length;for(int k=0;k<7;k++)a[j,k]+=x[j]*x[k]/rows.Length;}}
  for(int j=1;j<7;j++)a[j,j]+=lambda;
  return new(lambda,Solve(a,b),rows.Length,data.Fingerprint);
 }
 public static double[] Solve(double[,] a,double[] b)
 {
  var n=b.Length;var l=new double[n,n];
  for(int i=0;i<n;i++)for(int j=0;j<=i;j++){var value=a[i,j];for(int k=0;k<j;k++)value-=l[i,k]*l[j,k];if(i==j){if(value<=1e-14||!double.IsFinite(value))throw new ArgumentException("The normal matrix must be positive definite.");l[i,j]=Math.Sqrt(value);}else l[i,j]=value/l[j,j];}
  var y=new double[n];for(int i=0;i<n;i++){var value=b[i];for(int k=0;k<i;k++)value-=l[i,k]*y[k];y[i]=value/l[i,i];}
  var x=new double[n];for(int i=n-1;i>=0;i--){var value=y[i];for(int k=i+1;k<n;k++)value-=l[k,i]*x[k];x[i]=value/l[i,i];}return x;
 }
}
