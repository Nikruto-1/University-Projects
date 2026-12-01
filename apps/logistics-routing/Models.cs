namespace LogisticsRouting;

public sealed record Options(int Deliveries=9, double Capacity=10, double Traffic=1, double WindowScale=1, double PriorityWeight=.02, int Population=36, int Iterations=60, int Repeats=3, int Seed=9)
{
    public void Validate()
    {
        if(Deliveries is <4 or >9 || Population is <8 or >64 || Iterations is <5 or >120 || Repeats is <1 or >5 || Seed is <0 or >1000000) throw new ArgumentException("Counts are outside the documented bounds.");
        if(!double.IsFinite(Capacity)||Capacity<5||Capacity>20||!double.IsFinite(Traffic)||Traffic<.7||Traffic>2||!double.IsFinite(WindowScale)||WindowScale<.6||WindowScale>1.5||!double.IsFinite(PriorityWeight)||PriorityWeight<0||PriorityWeight>1) throw new ArgumentException("Invalid capacity, traffic, window scale or priority weight.");
    }
}
public sealed record Depot(int Id,string Name,double X,double Y,double Capacity,double ShiftEnd);
public sealed record Delivery(int Id,string Name,double X,double Y,double Demand,double Ready,double Due,double Service,int Priority);
public sealed record Edge(int From,int To,double Km,double Minutes);
public sealed record Scenario(Depot[] Depots,Delivery[] Deliveries,Edge[] Distances,string Origin="Explicitly synthetic teaching instance; coordinates in km, minutes from shift start.");
public sealed record Stop(int DeliveryId,double Arrival,double Start,double Departure,double Waiting,double Lateness,int Priority,double Demand);
public sealed record Route(int DepotId,int[] Sequence,Stop[] Stops,double Load,double Distance,double Duration,double Waiting,double PriorityDelay,double Cost,double Violation,bool Feasible);
public sealed record Plan(Route[] Routes,double Cost,double Violation,bool Feasible)
{
    public double Distance=>Routes.Sum(r=>r.Distance);
    public static bool Better(Plan a,Plan b)=>a.Feasible!=b.Feasible?a.Feasible:a.Feasible?a.Cost<b.Cost-1e-10:a.Violation<b.Violation-1e-10||(Math.Abs(a.Violation-b.Violation)<1e-10&&a.Cost<b.Cost-1e-10);
}
public sealed record FuzzyResult(double Load,double Pressure,double PriorityDelay,double Difficulty,double Suitability,double[] Activations,double[] Aggregated);
public sealed record History(int Evaluations,double? Cost,double Violation,bool Feasible);
public sealed record MethodResult(string Method,int Seed,Plan Plan,FuzzyResult[] Fuzzy,double Milliseconds,int Evaluations,History[] History,double? GapPercent);
public sealed record ExactResult(Plan? Plan,long Prefixes,double Milliseconds,bool Feasible,string Scope="Exhaustive feasible ordered subsets for each of two vehicles, then all complementary partitions; exact only for this fixed instance and stated cost.");
public sealed record Summary(string Method,int Runs,int FeasibleRuns,int OptimalRuns,double MeanMilliseconds,double? MeanGapPercent,double? BestCost,double? WorstCost);
public sealed record Result(Options Options,Scenario Scenario,ExactResult Exact,MethodResult[] Methods,Summary[] Summary,string Runtime,string[] SqlQueries);
