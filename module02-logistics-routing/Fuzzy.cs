namespace LogisticsRouting;

public static class Fuzzy
{
    public static readonly string[] Rules=["low load AND low pressure -> easy","medium load OR medium pressure -> moderate","high load AND medium pressure -> difficult","high pressure -> difficult","high load AND high pressure -> critical","low load AND medium pressure -> moderate","high priority delay -> critical","medium priority delay AND high pressure -> critical","low priority delay AND low pressure -> easy"];
    public static double Triangle(double x,double a,double b,double c)=>x==b?1:x<=a||x>=c?0:x<b?(x-a)/(b-a):(c-x)/(c-b);
    static double[] Terms(double x)=>[Math.Clamp((.6-x)/.4,0,1),Triangle(x,.2,.55,.9),Math.Clamp((x-.5)/.4,0,1)];
    public static FuzzyResult Infer(double load,double pressure,double priorityDelay)
    {
        load=Math.Clamp(load,0,1);pressure=Math.Clamp(pressure,0,1);priorityDelay=Math.Clamp(priorityDelay,0,1);
        var l=Terms(load);var p=Terms(pressure);var d=Terms(priorityDelay);
        double[] a=[Math.Min(l[0],p[0]),Math.Max(l[1],p[1]),Math.Min(l[2],p[1]),p[2],Math.Min(l[2],p[2]),Math.Min(l[0],p[1]),d[2],Math.Min(d[1],p[2]),Math.Min(d[0],p[0])];
        int[] output=[0,1,2,2,3,1,3,3,0];var aggregated=new double[201];
        double sum=0,moment=0;
        for(var i=0;i<=200;i++)
        {
            var x=i*.5;double[] terms=[Math.Clamp((35-x)/25,0,1),Triangle(x,15,40,65),Triangle(x,40,65,90),Math.Clamp((x-65)/25,0,1)];
            double y=0;for(var r=0;r<a.Length;r++)y=Math.Max(y,Math.Min(a[r],terms[output[r]]));aggregated[i]=y;sum+=y;moment+=x*y;
        }
        if(sum<=0)throw new InvalidOperationException("Uncovered fuzzy input.");var difficulty=moment/sum;return new(load,pressure,priorityDelay,difficulty,100-difficulty,a,aggregated);
    }
    public static FuzzyResult Evaluate(Route route,Scenario s)
    {
        var depot=s.Depots.Single(d=>d.Id==route.DepotId);
        if(route.Stops.Length==0)return Infer(0,0,0);
        var pressure=route.Stops.Max(stop=>{var p=s.Deliveries.Single(d=>d.Id==stop.DeliveryId);return (stop.Start-p.Ready)/Math.Max(1,p.Due-p.Ready);});
        var weighted=route.Stops.Sum(stop=>{var p=s.Deliveries.Single(d=>d.Id==stop.DeliveryId);return stop.Priority*Math.Clamp((stop.Start-p.Ready)/Math.Max(1,p.Due-p.Ready),0,1);})/route.Stops.Sum(x=>x.Priority);
        return Infer(route.Load/depot.Capacity,pressure,weighted);
    }
}
