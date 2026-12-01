namespace RetailBehavior;
public static class Linear
{
 public static double Dot(double[] a,double[] b){double s=0;for(var j=0;j<a.Length;j++)s+=a[j]*b[j];return s;}
 public static double[] Solve(double[,] a,double[] b)
 {
  var n=b.Length;var l=new double[n,n];for(var i=0;i<n;i++)for(var j=0;j<=i;j++){var s=a[i,j];for(var k=0;k<j;k++)s-=l[i,k]*l[j,k];if(i==j){if(s<=0||!double.IsFinite(s))throw new InvalidOperationException("Normal equation is not positive definite.");l[i,j]=Math.Sqrt(s);}else l[i,j]=s/l[j,j];}
  var y=new double[n];for(var i=0;i<n;i++){var s=b[i];for(var j=0;j<i;j++)s-=l[i,j]*y[j];y[i]=s/l[i,i];}
  var x=new double[n];for(var i=n-1;i>=0;i--){var s=y[i];for(var j=i+1;j<n;j++)s-=l[j,i]*x[j];x[i]=s/l[i,i];}return x;
 }
}
public sealed class Als
{
 public double[][] UserFactors{get;private set;} public double[][] ItemFactors{get;private set;} public double Lambda{get;} public Options Options{get;} public double[] Losses{get;private set;}=[];
 public Als(Matrix matrix,Options options,double lambda,CancellationToken token=default)
 {
  Options=options;Lambda=lambda;var rng=new Random(options.Seed);UserFactors=matrix.Users.Select(_=>new double[options.Factors]).ToArray();ItemFactors=matrix.Items.Select(_=>Enumerable.Range(0,options.Factors).Select(_=>(rng.NextDouble()-.5)*.1).ToArray()).ToArray();var losses=new List<double>();
  var transposed=Enumerable.Range(0,matrix.Items.Length).Select(i=>matrix.Values.Select(v=>v[i]).ToArray()).ToArray();
  for(var iteration=0;iteration<options.Iterations;iteration++)
  {
   token.ThrowIfCancellationRequested();UserFactors=Update(matrix.Values,ItemFactors,options,lambda);ItemFactors=Update(transposed,UserFactors,options,lambda);losses.Add(Objective(matrix));
  }
  Losses=losses.ToArray();
 }
 static double[,] Gram(double[][] factors){var n=factors[0].Length;var a=new double[n,n];foreach(var y in factors)for(var j=0;j<n;j++)for(var k=0;k<n;k++)a[j,k]+=y[j]*y[k];return a;}
 public static double[] Fold(double[] profile,double[][] itemFactors,Options options,double lambda)
 {return Fit(profile,itemFactors,Gram(itemFactors),options,lambda);}
 static double[][] Update(double[][] rows,double[][] fixedFactors,Options options,double lambda)
 {var gram=Gram(fixedFactors);return rows.Select(row=>Fit(row,fixedFactors,gram,options,lambda)).ToArray();}
 static double[] Fit(double[] values,double[][] fixedFactors,double[,] gram,Options options,double lambda)
 {
  var n=options.Factors;var a=(double[,])gram.Clone();var b=new double[n];for(var j=0;j<n;j++)a[j,j]+=lambda;
  for(var i=0;i<values.Length;i++)if(values[i]>0)
  {
   var extra=options.Alpha*Math.Log(1+values[i]);var y=fixedFactors[i];for(var j=0;j<n;j++){b[j]+=(1+extra)*y[j];for(var k=0;k<n;k++)a[j,k]+=extra*y[j]*y[k];}
  }
  return Linear.Solve(a,b);
 }
 public double[] Scores(double[] profile){var factor=Fold(profile,ItemFactors,Options,Lambda);return ItemFactors.Select(y=>Linear.Dot(factor,y)).ToArray();}
 public double[] UserScores(int user)=>ItemFactors.Select(y=>Linear.Dot(UserFactors[user],y)).ToArray();
 public double Objective(Matrix m)
 {
  double sum=0;for(var u=0;u<m.Users.Length;u++)for(var i=0;i<m.Items.Length;i++){var w=m.Values[u][i];var confidence=1+Options.Alpha*Math.Log(1+w);var error=(w>0?1:0)-Linear.Dot(UserFactors[u],ItemFactors[i]);sum+=confidence*error*error;}
  sum+=Lambda*(UserFactors.Sum(v=>Linear.Dot(v,v))+ItemFactors.Sum(v=>Linear.Dot(v,v)));return sum;
 }
}
public static class Recommenders
{
 public static double[] Popular(Matrix m){var max=m.Popularity.Max();return m.Popularity.Select(v=>max>0?v/max:0).ToArray();}
 public static double[] Cosine(Matrix m,double[] profile,int user,int neighbors,out Neighbor[] nearest)
 {
  var norm=Math.Sqrt(profile.Sum(v=>Math.Pow(Math.Log(1+v),2)));var list=new List<Neighbor>();
  for(var u=0;u<m.Users.Length;u++)if(m.Users[u]!=user)
  {
   double dot=0,other=0;for(var i=0;i<profile.Length;i++){var x=Math.Log(1+profile[i]);var y=Math.Log(1+m.Values[u][i]);dot+=x*y;other+=y*y;}
   var similarity=norm>0&&other>0?dot/(norm*Math.Sqrt(other)):0;if(similarity>0)list.Add(new(m.Users[u],similarity));
  }
  nearest=list.OrderByDescending(x=>x.Similarity).ThenBy(x=>x.UserId).Take(neighbors).ToArray();var scores=new double[m.Items.Length];var denominator=nearest.Sum(x=>x.Similarity);
  if(denominator==0)return Popular(m);
  foreach(var neighbor in nearest){var row=m.Values[m.UserIndex[neighbor.UserId]];for(var i=0;i<row.Length;i++)if(row[i]>0)scores[i]+=neighbor.Similarity/denominator;}
  return scores;
 }
 public static int[] Rank(double[] scores,double[] profile,int[] itemIds,int k)=>Enumerable.Range(0,scores.Length).Where(i=>profile[i]<=0).OrderByDescending(i=>scores[i]).ThenBy(i=>itemIds[i]).Take(k).ToArray();
}
public sealed record Neighbor(int UserId,double Similarity);
