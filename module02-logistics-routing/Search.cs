using System.Diagnostics;
namespace LogisticsRouting;

public static class Search
{
    static int[] Permute(Random rng,int n){var a=Enumerable.Range(0,n).ToArray();rng.Shuffle(a);return a;}
    public static int[] Keys(double[] values)=>Enumerable.Range(0,values.Length).OrderBy(i=>values[i]).ThenBy(i=>i).ToArray();
    public static int[] Donors(Random rng,int count,int target){var others=Enumerable.Range(0,count).Where(i=>i!=target).ToArray();rng.Shuffle(others);return others.Take(3).ToArray();}
    public static MethodResult Run(string method,Routing routing,int seed,ExactResult exact,CancellationToken token)
    {
        var o=routing.Options;var s=routing.Scenario;var n=s.Deliveries.Length;var rng=new Random(seed);var sw=Stopwatch.StartNew();var history=new List<History>();Plan? best=null;int evaluations=0;int[]? bestGenome=null;
        Plan Evaluate(int[] genome){var p=routing.Decode(genome);evaluations++;if(best is null||Plan.Better(p,best)){best=p;bestGenome=(int[])genome.Clone();}return p;}
        void Record()=>history.Add(new(evaluations,best!.Feasible?best.Cost:null,best.Violation,best.Feasible));
        if(method=="ACO")
        {
            var tau=new double[n+1,n];for(var i=0;i<=n;i++)for(var j=0;j<n;j++)tau[i,j]=1;
            for(var iteration=0;iteration<=o.Iterations;iteration++)
            {
                token.ThrowIfCancellationRequested();var ants=new List<(int[] Genome,Plan Plan)>();
                for(var k=0;k<o.Population;k++)
                {
                    var remaining=Enumerable.Range(0,n).ToList();var genome=new int[n];var previous=n;
                    for(var position=0;position<n;position++)
                    {
                        var weights=remaining.Select(i=>
                        {
                            var d=s.Deliveries[i];var distance=previous==n?s.Depots.Min(p=>routing.Edge(p.Id,d.Id).Km):routing.Edge(s.Deliveries[previous].Id,d.Id).Km;
                            var heuristic=(1+.2*d.Priority)/((1+distance)*(1+.005*d.Due));return Math.Pow(tau[previous,i],1)*Math.Pow(heuristic,2);
                        }).ToArray();
                        var draw=rng.NextDouble()*weights.Sum();var chosen=weights.Length-1;for(var j=0;j<weights.Length;j++){draw-=weights[j];if(draw<=0){chosen=j;break;}}
                        genome[position]=remaining[chosen];remaining.RemoveAt(chosen);previous=genome[position];
                    }
                    ants.Add((genome,Evaluate(genome)));
                }
                for(var i=0;i<=n;i++)for(var j=0;j<n;j++)tau[i,j]=Math.Max(1e-5,tau[i,j]*.75);
                foreach(var ant in ants.Where(a=>a.Plan.Feasible).OrderBy(a=>a.Plan.Cost).Take(5))Deposit(ant.Genome,100/ant.Plan.Cost);
                Deposit(bestGenome!,best!.Feasible?200/best.Cost:1/(1+best.Violation));Record();
                void Deposit(int[] genome,double amount){var previous=n;foreach(var next in genome){tau[previous,next]=Math.Min(100,tau[previous,next]+amount);previous=next;}}
            }
        }
        else if(method=="DE")
        {
            var population=Enumerable.Range(0,o.Population).Select(_=>Enumerable.Range(0,n).Select(_=>rng.NextDouble()).ToArray()).ToArray();
            var scores=population.Select(x=>Evaluate(Keys(x))).ToArray();Record();
            for(var iteration=0;iteration<o.Iterations;iteration++)
            {
                token.ThrowIfCancellationRequested();var next=population.Select(a=>(double[])a.Clone()).ToArray();var nextScores=(Plan[])scores.Clone();
                for(var i=0;i<o.Population;i++)
                {
                    var donors=Donors(rng,o.Population,i);var forced=rng.Next(n);var trial=new double[n];
                    for(var j=0;j<n;j++)trial[j]=(j==forced||rng.NextDouble()<.9)?Math.Clamp(population[donors[0]][j]+.7*(population[donors[1]][j]-population[donors[2]][j]),0,1):population[i][j];
                    var candidate=Evaluate(Keys(trial));if(Plan.Better(candidate,scores[i])){next[i]=trial;nextScores[i]=candidate;}
                }
                population=next;scores=nextScores;Record();
            }
        }
        else if(method=="Fuzzy greedy")
        {
            // One deterministic construction per starting customer. No exact answer is consulted.
            for(var first=0;first<n;first++)
            {
                var path=new List<int>();var left=Enumerable.Range(0,n).ToList();
                for(var vehicle=0;vehicle<2;vehicle++)
                {
                    var current=new List<int>();
                    while(left.Count>0)
                    {
                        var candidates=left.Select(i=>(Index:i,Route:routing.Route(vehicle,current.Append(i)))).Where(c=>c.Route.Feasible).ToArray();if(candidates.Length==0)break;
                        var priorDistance=routing.Route(vehicle,current).Distance;
                        var chosen=vehicle==0&&current.Count==0&&candidates.Any(c=>c.Index==first)?first:candidates.OrderBy(c=>Fuzzy.Evaluate(c.Route,s).Difficulty+.6*(c.Route.Distance-priorDistance)).ThenBy(c=>c.Index).First().Index;
                        current.Add(chosen);left.Remove(chosen);
                    }
                    path.AddRange(current);
                }
                path.AddRange(left); // Unserved leftovers remain visible as an infeasible full candidate.
                Evaluate(path.ToArray());Record();
            }
        }
        else throw new ArgumentException("Unknown algorithm.");
        sw.Stop();var gap=best!.Feasible&&exact.Plan is {} optimum?100*(best.Cost-optimum.Cost)/optimum.Cost:(double?)null;
        return new(method,seed,best,best.Routes.Select(r=>Fuzzy.Evaluate(r,s)).ToArray(),sw.Elapsed.TotalMilliseconds,evaluations,history.ToArray(),gap);
    }
    public static Result Experiment(Scenario scenario,Options options,CancellationToken token=default)
    {
        options.Validate();var routing=new Routing(scenario,options);var exact=routing.Exact(token);var methods=new List<MethodResult>();
        // Warm both stochastic methods outside the timed measurements; do not reuse their candidates.
        var warmOptions=options with{Population=8,Iterations=5,Repeats=1};var warm=new Routing(scenario,warmOptions);Run("ACO",warm,options.Seed+1000,exact,token);Run("DE",warm,options.Seed+1000,exact,token);Run("Fuzzy greedy",warm,options.Seed+1000,exact,token);
        for(var repeat=0;repeat<options.Repeats;repeat++)
        {
            var names=new[]{"ACO","DE","Fuzzy greedy"};for(var m=0;m<3;m++)methods.Add(Run(names[(m+repeat)%3],routing,options.Seed+repeat,exact,token));
        }
        var summaries=methods.GroupBy(m=>m.Method).Select(g=>new Summary(g.Key,g.Count(),g.Count(m=>m.Plan.Feasible),g.Count(m=>m.GapPercent is {} v&&Math.Abs(v)<1e-7),g.Average(m=>m.Milliseconds),g.Where(m=>m.GapPercent.HasValue).Select(m=>m.GapPercent!.Value).DefaultIfEmpty(double.NaN).Average() is var mean&&double.IsFinite(mean)?mean:null,g.Where(m=>m.Plan.Feasible).Select(m=>m.Plan.Cost).Cast<double?>().Min(),g.Where(m=>m.Plan.Feasible).Select(m=>m.Plan.Cost).Cast<double?>().Max())).ToArray();
        return new(options,scenario,exact,methods.ToArray(),summaries,System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,Database.Queries);
    }
}
