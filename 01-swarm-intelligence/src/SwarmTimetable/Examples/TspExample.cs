using System.Diagnostics;

namespace SwarmTimetable.Examples;

public sealed record TspRequest(int Iterations = 300, int Repeats = 3, int Seed = 0);
public sealed record TspRun(string Algorithm, int Seed, int Agents, double Best, int[] Tour, double[] History, double ElapsedMs, long Evaluations);
public sealed record TspSummary(string Algorithm, double MeanBest, double? SdBest, double MinBest, double MaxBest, double MeanElapsedMs, double MeanEvaluations, double[] MeanHistory, TspRun[] Runs);
public sealed record TspExperiment(string Kind, string Source, TspRequest Parameters, double[][] Points, double Reference, int[] ReferenceTour, TspSummary[] Algorithms);

/// <summary>The ten-city worked example supplied in work 01, translated to C#.</summary>
public static class TspExample
{
    public static double[][] Points() => [[30,50],[40,60],[20,20],[50,30],[60,70],[80,40],[10,30],[25,80],[55,10],[70,60]];
    public static object Config() => new { kind="tsp", defaults=new TspRequest(), points=Points(), algorithms=new[]{"aco","pso","abc"},
        settings=new { aco=new { agents=30,alpha=1,beta=5,rho=.5,q=100 }, pso=new {agents=40,w=.8,c1=1.5,c2=1.5},abc=new{agents=40,limit=50}},
        model="Closed Euclidean tour through the exact ten handout points. C# Random differs from Python random. Exact reference is outside all heuristic timers." };

    public static void Validate(TspRequest request)
    {
        if(request.Iterations is <5 or >500 || request.Repeats is <1 or >5 || request.Seed<0 || request.Seed>1_000_000-request.Repeats+1)
            throw new ArgumentException("iterations: 5..500; repeats: 1..5; seeds: 0..1000000.");
    }

    public static double Length(int[] tour, double[][] points)
    {
        double result=0;
        for(int i=0;i<tour.Length;i++) { var a=points[tour[i]];var b=points[tour[(i+1)%tour.Length]];result+=Math.Sqrt(Math.Pow(a[0]-b[0],2)+Math.Pow(a[1]-b[1],2)); }
        return result;
    }

    public static (double Value,int[] Tour) Exact(double[][] points)
    {
        int n=points.Length;
        if(n is <2 or >14) throw new ArgumentException("Exact reference supports 2..14 cities.");
        int size=1<<n;var costs=new double[size,n];var previous=new int[size,n];
        for(int mask=0;mask<size;mask++)for(int j=0;j<n;j++)costs[mask,j]=double.PositiveInfinity;
        costs[1,0]=0;
        double Distance(int a,int b)=>Math.Sqrt(Math.Pow(points[a][0]-points[b][0],2)+Math.Pow(points[a][1]-points[b][1],2));
        for(int mask=1;mask<size;mask+=2)for(int last=0;last<n;last++)if(double.IsFinite(costs[mask,last]))
            for(int next=1;next<n;next++)if((mask&(1<<next))==0) {
                int nextMask=mask|(1<<next);double candidate=costs[mask,last]+Distance(last,next);
                if(candidate<costs[nextMask,next]) {costs[nextMask,next]=candidate;previous[nextMask,next]=last;}
            }
        int end=Enumerable.Range(1,n-1).MinBy(j=>costs[size-1,j]+Distance(j,0));
        double best=costs[size-1,end]+Distance(end,0);int state=size-1;var tour=new int[n];
        for(int index=n-1;index>0;index--) {tour[index]=end;int before=previous[state,end];state^=1<<end;end=before;}
        return(best,tour);
    }

    static int[] Permutation(int n,Random random)
    {
        var p=Enumerable.Range(0,n).ToArray();for(int i=n-1;i>0;i--) {int j=random.Next(i+1);(p[i],p[j])=(p[j],p[i]);}return p;
    }
    static int[] Neighbor(int[] tour,Random random) {var p=(int[])tour.Clone();int i=random.Next(p.Length),j=random.Next(p.Length);(p[i],p[j])=(p[j],p[i]);return p;}
    static List<(int I,int J)> Swaps(int[] start,int[] target)
    {
        var p=(int[])start.Clone();var positions=new int[p.Length];for(int i=0;i<p.Length;i++)positions[p[i]]=i;
        var output=new List<(int,int)>();
        for(int i=0;i<p.Length;i++)if(p[i]!=target[i]) {int j=positions[target[i]],old=p[i];output.Add((i,j));(p[i],p[j])=(p[j],p[i]);positions[old]=j;positions[p[i]]=i;}
        return output;
    }

    public static TspRun Run(string algorithm,int seed,int iterations)
    {
        if(algorithm is not ("aco" or "pso" or "abc"))throw new ArgumentException("Unknown TSP algorithm.");
        var points=Points();int n=points.Length,agents=algorithm=="aco"?30:40;var random=new Random(seed);long evaluations=0;
        var watch=Stopwatch.StartNew();
        double Evaluate(int[] tour) {evaluations++;return Length(tour,points);}
        int[] best=Enumerable.Range(0,n).ToArray();double score=double.PositiveInfinity;var history=new List<double>{score};
        void Accept(int[] tour,double value) {if(value<score){score=value;best=(int[])tour.Clone();}}
        if(algorithm=="aco") {
            best=Permutation(n,random);score=Evaluate(best);history[0]=score;
            var tau=new double[n,n];var distances=new double[n,n];
            for(int i=0;i<n;i++)for(int j=0;j<n;j++){tau[i,j]=1;distances[i,j]=Math.Sqrt(Math.Pow(points[i][0]-points[j][0],2)+Math.Pow(points[i][1]-points[j][1],2));}
            for(int step=0;step<iterations;step++) {
                var tours=new List<(int[] Tour,double Value)>();
                for(int ant=0;ant<agents;ant++) {
                    var tour=new int[n];var visited=new bool[n];tour[0]=random.Next(n);visited[tour[0]]=true;
                    for(int k=1;k<n;k++) {
                        int current=tour[k-1];var available=Enumerable.Range(0,n).Where(j=>!visited[j]).ToArray();
                        var weights=available.Select(j=>tau[current,j]*Math.Pow(1/(distances[current,j]+1e-6),5)).ToArray();
                        double draw=random.NextDouble()*weights.Sum(),cumulative=0;int next=available[^1];
                        for(int j=0;j<available.Length;j++){cumulative+=weights[j];if(draw<=cumulative){next=available[j];break;}}
                        tour[k]=next;visited[next]=true;
                    }
                    double value=Evaluate(tour);Accept(tour,value);tours.Add((tour,value));
                }
                for(int i=0;i<n;i++)for(int j=0;j<n;j++)tau[i,j]=Math.Max(1e-6,tau[i,j]*.5);
                foreach(var (tour,value) in tours)for(int k=0;k<n;k++){int a=tour[k],b=tour[(k+1)%n];tau[a,b]+=100/value;tau[b,a]+=100/value;}
                history.Add(score);
            }
        } else {
            var population=Enumerable.Range(0,agents).Select(_=>Permutation(n,random)).ToArray();var values=population.Select(Evaluate).ToArray();
            for(int i=0;i<agents;i++)Accept(population[i],values[i]);history[0]=score;
            if(algorithm=="pso") {
                var personal=population.Select(p=>(int[])p.Clone()).ToArray();var personalScores=(double[])values.Clone();
                var velocities=Enumerable.Range(0,agents).Select(_=>new List<(int I,int J)>()).ToArray();
                for(int step=0;step<iterations;step++) {
                    for(int i=0;i<agents;i++) {
                        var velocity=new List<(int I,int J)>();
                        foreach(var swap in Swaps(population[i],personal[i]))if(random.NextDouble()<.5)velocity.Add(swap);
                        foreach(var swap in Swaps(population[i],best))if(random.NextDouble()<.5)velocity.Add(swap);
                        if(random.NextDouble()<.8&&velocities[i].Count>0)velocity.AddRange(velocities[i].Take(Math.Max(1,velocities[i].Count/2)));
                        var next=(int[])population[i].Clone();foreach(var (a,b) in velocity)(next[a],next[b])=(next[b],next[a]);
                        double value=Evaluate(next);population[i]=next;velocities[i]=velocity;
                        if(value<personalScores[i]){personalScores[i]=value;personal[i]=(int[])next.Clone();Accept(next,value);}
                    }
                    history.Add(score);
                }
            } else {
                var trials=new int[agents];
                void Improve(int i) {var candidate=Neighbor(population[i],random);double value=Evaluate(candidate);if(value<values[i]){population[i]=candidate;values[i]=value;trials[i]=0;Accept(candidate,value);}else trials[i]++;}
                for(int step=0;step<iterations;step++) {
                    for(int i=0;i<agents;i++)Improve(i);
                    // Freeze both weights and their sum for this observer phase.
                    var weights=values.Select(v=>1/(1+v)).ToArray();double total=weights.Sum();
                    for(int observer=0;observer<agents;observer++) {double draw=random.NextDouble()*total,sum=0;int chosen=agents-1;for(int i=0;i<agents;i++){sum+=weights[i];if(draw<=sum){chosen=i;break;}}Improve(chosen);}
                    for(int i=0;i<agents;i++)if(trials[i]>=50){population[i]=Permutation(n,random);values[i]=Evaluate(population[i]);trials[i]=0;Accept(population[i],values[i]);}
                    history.Add(score);
                }
            }
        }
        watch.Stop();return new(algorithm,seed,agents,score,best,history.ToArray(),watch.Elapsed.TotalMilliseconds,evaluations);
    }

    public static TspExperiment Compare(TspRequest request)
    {
        Validate(request);var points=Points();var reference=Exact(points);
        // JIT warmup is outside every measured run.
        foreach(var a in new[]{"aco","pso","abc"})Run(a,0,2);
        var algorithms=new[]{"aco","pso","abc"}.Select(a=>{
            var runs=Enumerable.Range(0,request.Repeats).Select(i=>Run(a,request.Seed+i,request.Iterations)).ToArray();double mean=runs.Average(x=>x.Best);
            double? sd=runs.Length>1?Math.Sqrt(runs.Sum(x=>Math.Pow(x.Best-mean,2))/(runs.Length-1)):null;
            return new TspSummary(a,mean,sd,runs.Min(x=>x.Best),runs.Max(x=>x.Best),runs.Average(x=>x.ElapsedMs),runs.Average(x=>(double)x.Evaluations),Enumerable.Range(0,request.Iterations+1).Select(i=>runs.Average(r=>r.History[i])).ToArray(),runs);
        }).ToArray();
        return new("tsp","csharp",request,points,reference.Value,reference.Tour,algorithms);
    }

    public static object Verify()
    {
        var checks=new List<string>();void Check(string name,bool value){if(!value)throw new InvalidOperationException(name);checks.Add(name);}
        double[][] triangle=[[0,0],[3,0],[0,4]];Check("3-4-5 closed tour has length 12",Length([0,1,2],triangle)==12);
        Check("Held-Karp agrees with triangle perimeter",Math.Abs(Exact(triangle).Value-12)<1e-10);
        double[][] square=[[0,0],[1,0],[1,1],[0,1]];Check("Exact square reference is 4",Math.Abs(Exact(square).Value-4)<1e-10);
        Check("Exact handout coordinates preserved",Points().Length==10&&Points()[0].SequenceEqual(new double[]{30,50})&&Points()[9].SequenceEqual(new double[]{70,60}));
        var exact=Exact(Points());Check("Reference tour independently sums to its length",Math.Abs(Length(exact.Tour,Points())-exact.Value)<1e-9);
        foreach(var a in new[]{"aco","pso","abc"}) {
            var run=Run(a,9,15);var again=Run(a,9,15);
            Check(a+": Hamiltonian cycle and independently recomputed length",run.Tour.Order().SequenceEqual(Enumerable.Range(0,10))&&Math.Abs(Length(run.Tour,Points())-run.Best)<1e-9&&run.Best>=exact.Value-1e-8);
            Check(a+": deterministic solution and history",run.Tour.SequenceEqual(again.Tour)&&run.History.SequenceEqual(again.History));
            Check(a+": best-so-far history and measured work",run.History.Length==16&&run.History.Zip(run.History.Skip(1)).All(x=>x.Second<=x.First)&&run.History[^1]==run.Best&&run.Evaluations>0);
        }
        bool rejected=false;try{Validate(new(0));}catch(ArgumentException){rejected=true;}Check("Invalid iteration budget rejected",rejected);
        return new {passed=checks.Count,failed=0,checks};
    }
}
