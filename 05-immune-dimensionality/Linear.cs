namespace ImmuneProjection;
public static class Linear
{
    public static double Squared(double[] a,double[] b){double sum=0;for(int j=0;j<a.Length;j++){double d=a[j]-b[j];sum+=d*d;}return sum;}
    public static double Distance(double[] a,double[] b)=>Math.Sqrt(Squared(a,b));
    public static (double[] Values,double[][] Vectors) Eigen(double[,] matrix)
    {
        int n=matrix.GetLength(0);var a=(double[,])matrix.Clone();var v=new double[n,n];for(int i=0;i<n;i++)v[i,i]=1;
        for(int iteration=0;iteration<100*n*n;iteration++)
        {
            int p=0,q=0;double largest=0;for(int i=0;i<n;i++)for(int j=i+1;j<n;j++)if(Math.Abs(a[i,j])>largest){largest=Math.Abs(a[i,j]);p=i;q=j;}
            if(largest<1e-12)break;
            double angle=.5*Math.Atan2(2*a[p,q],a[q,q]-a[p,p]),c=Math.Cos(angle),s=Math.Sin(angle),app=a[p,p],aqq=a[q,q],apq=a[p,q];
            for(int k=0;k<n;k++)if(k!=p&&k!=q){double x=a[k,p],y=a[k,q];a[k,p]=a[p,k]=c*x-s*y;a[k,q]=a[q,k]=s*x+c*y;}
            a[p,p]=c*c*app-2*s*c*apq+s*s*aqq;a[q,q]=s*s*app+2*s*c*apq+c*c*aqq;a[p,q]=a[q,p]=0;
            for(int k=0;k<n;k++){double x=v[k,p],y=v[k,q];v[k,p]=c*x-s*y;v[k,q]=s*x+c*y;}
        }
        var order=Enumerable.Range(0,n).OrderByDescending(i=>a[i,i]).ToArray();var vectors=order.Select(i=>Enumerable.Range(0,n).Select(j=>v[j,i]).ToArray()).ToArray();
        foreach(var row in vectors){int pivot=Enumerable.Range(0,n).MaxBy(i=>Math.Abs(row[i]));if(row[pivot]<0)for(int i=0;i<n;i++)row[i]=-row[i];}
        return(order.Select(i=>Math.Max(0,a[i,i])).ToArray(),vectors);
    }
    public static double Sd(IEnumerable<double> values){var a=values.ToArray();return a.Length<=1?0:Math.Sqrt(a.Sum(x=>Math.Pow(x-a.Average(),2))/(a.Length-1));}
    public static GeometryMetrics Quality(double[][] original,double[][] projected,int k=5)
    {
        int n=original.Length;if(k<1||k>=n/2d)throw new ArgumentException("k must be below half the point count.");
        var high=new double[n,n];var low=new double[n,n];double product=0,lo2=0,hi2=0;
        for(int i=0;i<n;i++)for(int j=i+1;j<n;j++){double a=Distance(original[i],original[j]),b=Distance(projected[i],projected[j]);high[i,j]=high[j,i]=a;low[i,j]=low[j,i]=b;product+=a*b;lo2+=b*b;hi2+=a*a;}
        double scale=lo2>1e-24?product/lo2:0,error=0,penalty=0,overlap=0;
        for(int i=0;i<n;i++)
        {
            for(int j=i+1;j<n;j++)error+=Math.Pow(high[i,j]-scale*low[i,j],2);
            var highOrder=Enumerable.Range(0,n).Where(j=>j!=i).OrderBy(j=>high[i,j]).ThenBy(j=>j).ToArray();var ranks=new int[n];for(int r=0;r<highOrder.Length;r++)ranks[highOrder[r]]=r+1;
            var neighbors=Enumerable.Range(0,n).Where(j=>j!=i).OrderBy(j=>low[i,j]).ThenBy(j=>j).Take(k).ToArray();
            foreach(int j in neighbors){penalty+=Math.Max(0,ranks[j]-k);if(ranks[j]<=k)overlap++;}
        }
        return new(hi2>1e-24?Math.Sqrt(error/hi2):0,scale,1-2*penalty/(n*k*(2d*n-3*k-1)),overlap/(n*k),k,n);
    }
}
public sealed record Pca(double[] Mean,double[][] Components,double[] Ratios)
{
    public static Pca Fit(double[][] data)
    {
        int n=data.Length,d=data[0].Length;var mean=Enumerable.Range(0,d).Select(j=>data.Average(row=>row[j])).ToArray();var cov=new double[d,d];
        for(int j=0;j<d;j++)for(int k=j;k<d;k++){double sum=0;foreach(var row in data)sum+=(row[j]-mean[j])*(row[k]-mean[k]);cov[j,k]=cov[k,j]=sum/(n-1);}
        var(values,vectors)=Linear.Eigen(cov);double total=values.Sum();return new(mean,vectors.Take(2).ToArray(),values.Select(x=>total>0?x/total:0).ToArray());
    }
    public double[] Project(double[] row)=>Components.Select(c=>c.Select((value,j)=>value*(row[j]-Mean[j])).Sum()).ToArray();
    public double[][] Transform(double[][] data)=>data.Select(Project).ToArray();
}
