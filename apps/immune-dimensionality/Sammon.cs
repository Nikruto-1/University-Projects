namespace ImmuneProjection;
public sealed class Sammon
{
    public double[][] Landmarks{get;}
    public double[][] Coordinates{get;private set;}
    public List<double> History{get;}=[];
    readonly Pca initializer;
    readonly int steps;
    public Sammon(double[][] landmarks,int steps,CancellationToken token=default)
    {
        Landmarks=landmarks.Select(x=>x.ToArray()).ToArray();initializer=Pca.Fit(landmarks);Coordinates=initializer.Transform(landmarks);this.steps=steps;
        int n=landmarks.Length;var distances=new double[n,n];double normalization=0;
        for(int i=0;i<n;i++)for(int j=i+1;j<n;j++){distances[i,j]=Math.Max(1e-10,Linear.Distance(landmarks[i],landmarks[j]));normalization+=distances[i,j];}
        double Loss(double[][] z){double loss=0;for(int i=0;i<n;i++)for(int j=i+1;j<n;j++){double difference=Linear.Distance(z[i],z[j])-distances[i,j];loss+=difference*difference/distances[i,j];}return loss/normalization;}
        double current=Loss(Coordinates);History.Add(current);
        for(int iteration=0;iteration<steps;iteration++)
        {
            token.ThrowIfCancellationRequested();var gradient=Enumerable.Range(0,n).Select(_=>new double[2]).ToArray();
            for(int i=0;i<n;i++)for(int j=i+1;j<n;j++)
            {
                double low=Math.Max(1e-10,Linear.Distance(Coordinates[i],Coordinates[j]));double factor=2*(low-distances[i,j])/(normalization*distances[i,j]*low);
                for(int axis=0;axis<2;axis++){double g=factor*(Coordinates[i][axis]-Coordinates[j][axis]);gradient[i][axis]+=g;gradient[j][axis]-=g;}
            }
            bool accepted=false;double rate=100;
            for(int line=0;line<20;line++,rate*=.5)
            {
                var candidate=Coordinates.Select((row,i)=>row.Select((value,j)=>value-rate*gradient[i][j]).ToArray()).ToArray();double loss=Loss(candidate);
                if(loss<current-1e-13){Coordinates=candidate;current=loss;accepted=true;break;}
            }
            History.Add(current);if(!accepted)break;
        }
    }
    public double[] Transform(double[] point)
    {
        var high=Landmarks.Select(x=>Linear.Distance(point,x)).ToArray();int closest=Enumerable.Range(0,high.Length).MinBy(i=>high[i]);
        if(high[closest]<1e-9)return Coordinates[closest].ToArray();
        var z=initializer.Project(point);double sum=high.Sum();
        double Loss(double[] p)=>high.Select((d,i)=>Math.Pow(Linear.Distance(p,Coordinates[i])-d,2)/Math.Max(d,1e-10)).Sum()/sum;
        double current=Loss(z);
        for(int iteration=0;iteration<steps;iteration++)
        {
            double[] gradient=new double[2];
            for(int i=0;i<high.Length;i++){double low=Math.Max(1e-10,Linear.Distance(z,Coordinates[i]));double factor=2*(low-high[i])/(sum*Math.Max(high[i],1e-10)*low);for(int j=0;j<2;j++)gradient[j]+=factor*(z[j]-Coordinates[i][j]);}
            bool accepted=false;double rate=30;
            for(int line=0;line<20;line++,rate*=.5){double[] candidate=[z[0]-rate*gradient[0],z[1]-rate*gradient[1]];double loss=Loss(candidate);if(loss<current-1e-13){z=candidate;current=loss;accepted=true;break;}}
            if(!accepted)break;
        }
        return z;
    }
    public double[][] Transform(double[][] points,CancellationToken token=default)=>points.Select(p=>{token.ThrowIfCancellationRequested();return Transform(p);}).ToArray();
}
