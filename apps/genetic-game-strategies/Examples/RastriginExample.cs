using System.Diagnostics;

namespace GeneticArena.Examples;

public sealed record RastriginRequest(int Population = 60, int Generations = 200, int Repeats = 10, int Seed = 9);
public sealed record RastriginRun(string Algorithm,int Seed,double Best,double[] Solution,double[] History,double ElapsedMs,long Evaluations,double Efficiency);
public sealed record RastriginSummary(string Algorithm,double MeanBest,double? SdBest,double MinBest,double MaxBest,double MeanElapsedMs,double MeanEvaluations,double MeanEfficiency,double[] MeanHistory,RastriginRun[] Runs);
public sealed record RastriginExperiment(string Kind,string Source,RastriginRequest Parameters,int Dimensions,double[] Bounds,double Reference,double[] ReferenceSolution,RastriginSummary[] Algorithms);

/// <summary>The complete GenerationalGA/MemeticGA worked example in work 02.</summary>
public static class RastriginExample
{
    public const int Dimensions=10;
    public static object Config()=>new {kind="rastrigin",defaults=new RastriginRequest(),dimensions=Dimensions,bounds=new[]{-5.12,5.12},
        settings=new{crossoverRate=.9,mutationRate=.1,mutationSigma=.1,tournamentSize=3,elitism=1,localTop=5,localIterations=30,localSigma=.05},
        model="Full class-based example in the handout, translated to C#. Paired seeds, same initial population, distinct later random streams. The known zero optimum is not injected into either population."};

    public static void Validate(RastriginRequest request)
    {
        if(request.Population is <10 or >120 || request.Generations is <5 or >400 || request.Repeats is <1 or >10 || request.Seed<0 || request.Seed>1_000_000-request.Repeats+1)
            throw new ArgumentException("population: 10..120; generations: 5..400; repeats: 1..10; seeds: 0..1000000.");
    }
    public static double Objective(double[] x)
    {
        // Equivalent termwise expression avoids cancellation near the known zero.
        return x.Sum(v=>v*v+10*(1-Math.Cos(2*Math.PI*v)));
    }
    static double Gaussian(Random random)
    {
        double u=Math.Max(double.Epsilon,random.NextDouble());return Math.Sqrt(-2*Math.Log(u))*Math.Cos(2*Math.PI*random.NextDouble());
    }
    static double[] Copy(double[] x)=>(double[])x.Clone();
    static double Clamp(double x)=>Math.Clamp(x,-5.12,5.12);

    public static RastriginRun Run(string algorithm,RastriginRequest parameters,int seed)
    {
        if(algorithm is not ("generational" or "memetic"))throw new ArgumentException("Unknown Rastrigin algorithm.");
        var random=new Random(seed);long evaluations=0;var watch=Stopwatch.StartNew();
        double Evaluate(double[] x){evaluations++;return Objective(x);}
        var population=Enumerable.Range(0,parameters.Population).Select(_=>Enumerable.Range(0,Dimensions).Select(_=>-5.12+random.NextDouble()*10.24).ToArray()).ToArray();
        var fitness=population.Select(Evaluate).ToArray();
        var history=new List<double>{fitness.Min()};
        double[] Select()
        {
            int selected=random.Next(population.Length);
            for(int k=1;k<3;k++){int candidate=random.Next(population.Length);if(fitness[candidate]<fitness[selected])selected=candidate;}
            return Copy(population[selected]);
        }
        void Mutate(double[] child){for(int i=0;i<child.Length;i++){if(random.NextDouble()<.1)child[i]+=Gaussian(random)*.1;child[i]=Clamp(child[i]);}}
        for(int generation=0;generation<parameters.Generations;generation++) {
            var elite=Copy(population[Array.IndexOf(fitness,fitness.Min())]);var next=new List<double[]>();
            while(next.Count<population.Length) {
                var first=Select();var second=Select();
                if(random.NextDouble()<.9)for(int i=0;i<Dimensions;i++){double alpha=random.NextDouble(),a=first[i],b=second[i];first[i]=alpha*a+(1-alpha)*b;second[i]=alpha*b+(1-alpha)*a;}
                Mutate(first);Mutate(second);next.Add(first);if(next.Count<population.Length)next.Add(second);
            }
            // Match the supplied full example: replace the first child with one elite.
            next[0]=elite;population=next.ToArray();fitness=population.Select(Evaluate).ToArray();
            if(algorithm=="memetic") {
                var selected=Enumerable.Range(0,population.Length).OrderBy(i=>fitness[i]).ThenBy(i=>i).Take(5).ToArray();
                foreach(int index in selected) {
                    var best=Copy(population[index]);double bestValue=Evaluate(best);
                    for(int iteration=0;iteration<30;iteration++) {
                        var candidate=best.Select(v=>Clamp(v+Gaussian(random)*.05)).ToArray();double value=Evaluate(candidate);
                        if(value<bestValue){best=candidate;bestValue=value;}
                    }
                    // Refresh fitness immediately: selection never uses pre-local-search scores.
                    population[index]=best;fitness[index]=bestValue;
                }
            }
            history.Add(fitness.Min());
        }
        int winner=Array.IndexOf(fitness,fitness.Min());watch.Stop();double elapsed=watch.Elapsed.TotalMilliseconds;
        double efficiency=1/(fitness[winner]+1e-12)/Math.Max(elapsed/1000,1e-9);
        return new(algorithm,seed,fitness[winner],Copy(population[winner]),history.ToArray(),elapsed,evaluations,efficiency);
    }
    public static RastriginExperiment Compare(RastriginRequest parameters)
    {
        Validate(parameters);
        // Small warmups avoid assigning first JIT compilation to one measured method.
        foreach(var algorithm in new[]{"generational","memetic"})Run(algorithm,new(10,2,1,0),0);
        var algorithms=new[]{"generational","memetic"}.Select(algorithm=>{
            var runs=Enumerable.Range(0,parameters.Repeats).Select(i=>Run(algorithm,parameters,parameters.Seed+i)).ToArray();double mean=runs.Average(x=>x.Best);
            double? sd=runs.Length>1?Math.Sqrt(runs.Sum(x=>Math.Pow(x.Best-mean,2))/(runs.Length-1)):null;
            return new RastriginSummary(algorithm,mean,sd,runs.Min(x=>x.Best),runs.Max(x=>x.Best),runs.Average(x=>x.ElapsedMs),runs.Average(x=>(double)x.Evaluations),runs.Average(x=>x.Efficiency),Enumerable.Range(0,parameters.Generations+1).Select(i=>runs.Average(r=>r.History[i])).ToArray(),runs);
        }).ToArray();
        return new("rastrigin","csharp",parameters,Dimensions,[-5.12,5.12],0,new double[Dimensions],algorithms);
    }
    public static object Verify()
    {
        var checks=new List<string>();void Check(string name,bool value){if(!value)throw new InvalidOperationException(name);checks.Add(name);}
        Check("Known ten-dimensional global minimum is zero",Objective(new double[10])==0);
        Check("Integer unit vector has independently known value 10",Math.Abs(Objective(Enumerable.Repeat(1.0,10).ToArray())-10)<1e-10);
        Check("Half-integer vector has independently known value 202.5",Math.Abs(Objective(Enumerable.Repeat(.5,10).ToArray())-202.5)<1e-10);
        Check("Objective is even",Math.Abs(Objective([.1,-.2,.3])-Objective([-.1,.2,-.3]))<1e-12);
        var p=new RastriginRequest(20,12,2,9);long gaCount=0;
        foreach(var algorithm in new[]{"generational","memetic"}) {
            var a=Run(algorithm,p,9);var b=Run(algorithm,p,9);
            Check(algorithm+": deterministic solution and history",a.Solution.SequenceEqual(b.Solution)&&a.History.SequenceEqual(b.History));
            Check(algorithm+": ten bounded coordinates and independently recomputed objective",a.Solution.Length==10&&a.Solution.All(v=>v is >=-5.12 and <=5.12)&&Math.Abs(Objective(a.Solution)-a.Best)<1e-10&&a.Best>=0);
            Check(algorithm+": elitism preserves nonincreasing generation best",a.History.Length==13&&a.History.Zip(a.History.Skip(1)).All(x=>x.Second<=x.First+1e-12)&&a.History[^1]==a.Best);
            Check(algorithm+": positive timing and finite defined efficiency",a.ElapsedMs>0&&double.IsFinite(a.Efficiency)&&Math.Abs(a.Efficiency*(a.Best+1e-12)*(a.ElapsedMs/1000)-1)<1e-8);
            if(algorithm=="generational"){gaCount=a.Evaluations;Check("Generational objective work is population times generations plus initialization",a.Evaluations==20*13);}
            else Check("Memetic objective work includes every local-search evaluation",a.Evaluations==gaCount+12*5*31);
        }
        bool rejected=false;try{Validate(new(1));}catch(ArgumentException){rejected=true;}Check("Invalid population rejected",rejected);
        var paired=Compare(new(10,5,2,9));Check("Paired methods begin from the same population quality",paired.Algorithms[0].Runs.Zip(paired.Algorithms[1].Runs).All(x=>x.First.History[0]==x.Second.History[0]));
        return new{passed=checks.Count,failed=0,checks};
    }
}
