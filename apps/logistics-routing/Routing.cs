using System.Diagnostics;
namespace LogisticsRouting;

public sealed class Routing
{
    public Scenario Scenario {get;} public Options Options {get;}
    readonly Dictionary<(int,int),Edge> edges;
    public Routing(Scenario scenario,Options options){options.Validate();Database.Validate(scenario);Scenario=scenario;Options=options;edges=scenario.Distances.ToDictionary(e=>(e.From,e.To));}
    public Edge Edge(int from,int to)=>edges[(from,to)];
    public Route Route(int depotIndex,IEnumerable<int> order)
    {
        var d=Scenario.Depots[depotIndex];var sequence=order.ToArray();var stops=new List<Stop>();double time=0,km=0,waiting=0,delay=0,load=0,late=0;var from=d.Id;
        foreach(var index in sequence)
        {
            var p=Scenario.Deliveries[index];var edge=Edge(from,p.Id);km+=edge.Km;var arrival=time+edge.Minutes;var start=Math.Max(arrival,p.Ready);var wait=start-arrival;var lateness=Math.Max(0,start-p.Due);time=start+p.Service;waiting+=wait;delay+=p.Priority*start;late+=lateness;load+=p.Demand;
            stops.Add(new(p.Id,arrival,start,time,wait,lateness,p.Priority,p.Demand));from=p.Id;
        }
        if(sequence.Length>0){var back=Edge(from,d.Id);km+=back.Km;time+=back.Minutes;}
        var violation=Math.Max(0,load-d.Capacity)+late+Math.Max(0,time-d.ShiftEnd);
        var cost=sequence.Length==0?0:2*km+.12*time+Options.PriorityWeight*delay+40;
        return new(d.Id,sequence.Select(i=>Scenario.Deliveries[i].Id).ToArray(),stops.ToArray(),load,km,time,waiting,delay,cost,violation,violation<1e-8);
    }
    public static Plan Combine(Route a,Route b)=>new([a,b],a.Cost+b.Cost,a.Violation+b.Violation,a.Feasible&&b.Feasible);
    public Plan Decode(int[] permutation)
    {
        var n=Scenario.Deliveries.Length;if(permutation.Length!=n||permutation.Order().Where((v,i)=>v!=i).Any())throw new ArgumentException("Genome must be a complete permutation.");
        Plan? best=null;
        for(var split=0;split<=n;split++)
        {
            var p=Combine(Route(0,permutation.Take(split)),Route(1,permutation.Skip(split)));
            if(best is null||Plan.Better(p,best))best=p;
        }
        return best!;
    }
    public ExactResult Exact(CancellationToken token=default)
    {
        var sw=Stopwatch.StartNew();var n=Scenario.Deliveries.Length;var count=1<<n;var best=new Route?[2,count];long prefixes=0;
        for(var vehicle=0;vehicle<2;vehicle++)
        {
            var v=vehicle;var depot=Scenario.Depots[v];var path=new List<int>();
            void Visit(int mask,int last,double clock,double load,double km,double delay)
            {
                prefixes++;if((prefixes&4095)==0)token.ThrowIfCancellationRequested();
                var back=Edge(last,depot.Id);var duration=mask==0?0:clock+back.Minutes;
                if(duration<=depot.ShiftEnd+1e-8)
                {
                    var cost=mask==0?0:2*(km+back.Km)+.12*duration+Options.PriorityWeight*delay+40;
                    if(best[v,mask] is null||cost<best[v,mask]!.Cost-1e-10)best[v,mask]=Route(v,path);
                }
                for(var i=0;i<n;i++)if((mask&(1<<i))==0)
                {
                    var p=Scenario.Deliveries[i];var e=Edge(last,p.Id);var start=Math.Max(clock+e.Minutes,p.Ready);var next=start+p.Service;
                    if(load+p.Demand>depot.Capacity+1e-8||start>p.Due+1e-8||next>depot.ShiftEnd+1e-8)continue;
                    path.Add(i);Visit(mask|(1<<i),p.Id,next,load+p.Demand,km+e.Km,delay+p.Priority*start);path.RemoveAt(path.Count-1);
                }
            }
            Visit(0,depot.Id,0,0,0,0);
        }
        Plan? optimum=null;
        for(var mask=0;mask<count;mask++)if(best[0,mask] is {} a&&best[1,count-1-mask] is {} b){var p=Combine(a,b);if(optimum is null||p.Cost<optimum.Cost-1e-10)optimum=p;}
        sw.Stop();return new(optimum,prefixes,sw.Elapsed.TotalMilliseconds,optimum is not null);
    }
}
