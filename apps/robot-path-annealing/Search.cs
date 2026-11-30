using System.Diagnostics;
namespace RobotPathAnnealing;

public static class Search
{
    public static double Probability(double delta,double temperature)=>delta<=0?1:temperature>0?Math.Exp(-delta/temperature):0;
    static V3 Perturb(V3 p,double sigma,Options o,RandomSource random)=>new(Math.Clamp(p.X+sigma*random.Normal(),o.Radius,World.Size.X-o.Radius),Math.Clamp(p.Y+sigma*random.Normal(),o.Radius,World.Size.Y-o.Radius),Math.Clamp(p.Z+sigma*random.Normal(),o.Radius,World.Size.Z-o.Radius));
    public static Run Solve(string algorithm,Options options,int seed,CancellationToken token=default)
    {
        var watch=Stopwatch.StartNew();var random=new RandomSource((uint)seed);int evaluations=0,unsafeCandidates=0,collisions=0,worse=0,last=1;
        var best=World.Initial();var bestFitness=Geometry.Evaluate(best,options);var initialFitness=bestFitness;evaluations++;double lastTemperature=0;
        if(!bestFitness.Feasible)throw new ArgumentException("Constructive initial corridor is unsafe for these parameters.");
        var history=new List<Trace>{new(1,bestFitness.Score,bestFitness.Length,algorithm=="SA"?options.InitialTemperature:0)};
        var improvements=new List<(int Evaluation,double Score)>{(1,bestFitness.Score)};
        Fitness Evaluate(V3[] route)
        {
            if((evaluations&127)==0)token.ThrowIfCancellationRequested();evaluations++;
            var fit=Geometry.Evaluate(route,options);if(!fit.Feasible){unsafeCandidates++;collisions+=fit.Collisions;}
            if(fit.Feasible&&fit.Score<bestFitness.Score-1e-12){best=route.ToArray();bestFitness=fit;last=evaluations;improvements.Add((evaluations,fit.Score));}
            return fit;
        }
        void Record(double temperature){if(history.Count==0||evaluations-history[^1].Evaluations>=Math.Max(1,options.Budget/120))history.Add(new(evaluations,bestFitness.Score,bestFitness.Length,temperature));}
        if(algorithm=="SA")
        {
            var current=best.ToArray();var fitness=bestFitness;
            while(evaluations<options.Budget)
            {
                int proposal=evaluations-1,level=proposal/options.NeighborsPerTemperature;
                double temperature=Math.Max(1e-9,options.InitialTemperature*Math.Pow(options.Cooling,level));
                lastTemperature=temperature;
                double sigma=options.Step*(.15+.85*Math.Sqrt(temperature/options.InitialTemperature));
                var candidate=current.ToArray();int point=1+random.Int(candidate.Length-2);candidate[point]=Perturb(candidate[point],sigma,options,random);
                var fit=Evaluate(candidate);double delta=fit.Score-fitness.Score;
                if(fit.Feasible&&(delta<=0||random.Next()<Probability(delta,temperature))){if(delta>0)worse++;current=candidate;fitness=fit;}
                Record(temperature);
            }
        }
        else if(algorithm=="GA")
        {
            var population=new List<(V3[] Route,Fitness Fit)>{(best.ToArray(),bestFitness)};
            while(population.Count<options.Population&&evaluations<options.Budget)
            {
                var route=World.Initial();for(int i=1;i<route.Length-1;i++)route[i]=Perturb(route[i],options.Step*.5,options,random);
                var fit=Evaluate(route);population.Add(fit.Feasible?(route,fit):(World.Initial(),initialFitness));
            }
            (V3[] Route,Fitness Fit) Tournament(){var winner=population[random.Int(population.Count)];for(int i=1;i<3;i++){var other=population[random.Int(population.Count)];if(other.Fit.Score<winner.Fit.Score)winner=other;}return winner;}
            while(evaluations<options.Budget)
            {
                population.Sort((a,b)=>a.Fit.Score.CompareTo(b.Fit.Score));var next=new List<(V3[] Route,Fitness Fit)>{population[0],population[1]};
                while(next.Count<options.Population&&evaluations<options.Budget)
                {
                    var first=Tournament();var second=Tournament();var child=first.Route.ToArray();double weight=random.Next();
                    for(int i=1;i<child.Length-1;i++)
                    {
                        child[i]=first.Route[i]*weight+second.Route[i]*(1-weight);
                        if(random.Next()<options.Mutation)child[i]=Perturb(child[i],options.Step*(.15+.85*(1-(double)evaluations/options.Budget)),options,random);
                    }
                    var fit=Evaluate(child);next.Add(fit.Feasible?(child,fit):first);Record(0);
                }
                population=next;
            }
        }
        else throw new ArgumentException("Algorithm must be SA or GA.");
        history.Add(new(evaluations,bestFitness.Score,bestFitness.Length,lastTemperature));watch.Stop();
        int convergence=improvements.First(x=>x.Score<=bestFitness.Score*1.01).Evaluation;
        return new(algorithm,seed,evaluations,watch.Elapsed.TotalMilliseconds,best,bestFitness,collisions,unsafeCandidates,worse,last,convergence,history.ToArray());
    }
    static readonly Lazy<bool> Warmed=new(()=>{Solve("SA",new(){Budget=150},123);Solve("GA",new(){Budget=150},123);return true;});
    public static double Sd(IEnumerable<double> source){var x=source.ToArray();return x.Length<2?0:Math.Sqrt(x.Sum(v=>Math.Pow(v-x.Average(),2))/(x.Length-1));}
    public static Comparison Compare(Options options,CancellationToken token=default)
    {
        options.Validate();_=Warmed.Value;var reference=Geometry.GridReference(options.Radius);double lower=(World.Goal-World.Start).Norm;
        var summaries=new List<Summary>();
        foreach(string algorithm in new[]{"SA","GA"})
        {
            var runs=Enumerable.Range(0,options.Repeats).Select(i=>Solve(algorithm,options,options.Seed+i,token)).ToArray();var best=runs.MinBy(r=>r.Fitness.Score)!;
            summaries.Add(new(algorithm,best,runs,runs.Average(r=>r.Fitness.Length),Sd(runs.Select(r=>r.Fitness.Length)),runs.Average(r=>r.Fitness.Score),runs.Average(r=>r.Milliseconds),Sd(runs.Select(r=>r.Milliseconds)),runs.Average(r=>r.EvaluationsToWithinOnePercent),runs.Sum(r=>r.Fitness.Collisions),(best.Fitness.Length/lower-1)*100,(best.Fitness.Length/reference.Length-1)*100));
        }
        return new(options,World.Description(),Geometry.Evaluate(World.Initial(),options),lower,reference,summaries.ToArray(),"Sequential measured runs after one warm-up per method; initial candidate included in equal objective-evaluation budgets. Times exclude grid reference, serialization, networking and rendering; no universal speed claims.");
    }
    public static StudyRow[] Study(Options options,CancellationToken token=default)
    {
        options.Validate();_=Warmed.Value;var rows=new List<StudyRow>();
        foreach(var parameter in new[]{"temperature","neighbors","cooling","population","mutation"})
        foreach(double value in parameter switch{"temperature"=>new[]{.5,4d,16d},"neighbors"=>new[]{1d,4d,12d},"cooling"=>new[]{.975,.99,.997},"population"=>new[]{16d,32d,64d},_=>new[]{.1,.35,.7}})
        {
            var changed=parameter switch{"temperature"=>options with{InitialTemperature=value},"neighbors"=>options with{NeighborsPerTemperature=(int)value},"cooling"=>options with{Cooling=value},"population"=>options with{Population=(int)value},_=>options with{Mutation=value}};
            string algorithm=parameter is "temperature" or "neighbors" or "cooling"?"SA":"GA";
            var runs=Enumerable.Range(0,3).Select(i=>Solve(algorithm,changed,options.Seed+i,token)).ToArray();
            rows.Add(new(parameter,value,algorithm,3,runs.Average(r=>r.Fitness.Length),Sd(runs.Select(r=>r.Fitness.Length)),runs.Average(r=>r.Fitness.Score),runs.Average(r=>r.Milliseconds),runs.Average(r=>r.EvaluationsToWithinOnePercent),runs.Sum(r=>r.Fitness.Collisions),runs.Sum(r=>r.UnsafeCandidates)/(double)runs.Sum(r=>r.Evaluations-1)));
        }
        return rows.ToArray();
    }
}
