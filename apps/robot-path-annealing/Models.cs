namespace RobotPathAnnealing;

public readonly record struct V3(double X, double Y, double Z)
{
    public static V3 operator +(V3 a,V3 b)=>new(a.X+b.X,a.Y+b.Y,a.Z+b.Z);
    public static V3 operator -(V3 a,V3 b)=>new(a.X-b.X,a.Y-b.Y,a.Z-b.Z);
    public static V3 operator *(V3 a,double b)=>new(a.X*b,a.Y*b,a.Z*b);
    public double Norm=>Math.Sqrt(X*X+Y*Y+Z*Z);
    public double At(int axis)=>axis==0?X:axis==1?Y:Z;
}
public sealed record Obstacle(string Id,V3 Min,V3 Max)
{
    public Obstacle Inflate(double r)=>new(Id,Min-new V3(r,r,r),Max+new V3(r,r,r));
}
public static class World
{
    public static readonly V3 Size=new(20,14,8),Start=new(1,1,1),Goal=new(19,13,7);
    public static readonly Obstacle[] Obstacles=[new("A",new(5,2,0),new(8,10,5.5)),new("B",new(10,5,2.5),new(13,13,8)),new("C",new(14,1,0),new(16,8,5.5))];
    // A fixed constructive corridor, independent of either optimizer or the graph reference.
    public static V3[] Initial()=>[Start,new(2,1,7),new(6,1,7),new(9,2,7),new(13.8,2,7),new(17.2,7,7),new(18,11,7),Goal];
    public static object Description()=>new{size=Size,start=Start,goal=Goal,obstacles=Obstacles,initialRoute=Initial(),dimensions=3,units="model units",robot="axis-aligned cube with half-side radius; no orientation or dynamics"};
}
public sealed record Options
{
    public int Seed{get;init;}=9;
    public int Budget{get;init;}=3000;
    public int Repeats{get;init;}=5;
    public double InitialTemperature{get;init;}=4;
    public double Cooling{get;init;}=.99;
    public int NeighborsPerTemperature{get;init;}=4;
    public double Step{get;init;}=1.8;
    public int Population{get;init;}=32;
    public double Mutation{get;init;}=.35;
    public double Radius{get;init;}=.25;
    public double Clearance{get;init;}=1;
    public double ProximityWeight{get;init;}=2;
    public void Validate()
    {
        if(Seed<1||Seed>1000000||Budget<500||Budget>6000||Repeats<1||Repeats>6||NeighborsPerTemperature<1||NeighborsPerTemperature>20||Population<8||Population>100)throw new ArgumentException("Seed 1–1000000, budget 500–6000, repeats 1–6, proposals/temperature 1–20, population 8–100.");
        if(!Range(InitialTemperature,.05,50)||!Range(Cooling,.9,.9999)||!Range(Step,.2,4)||!Range(Mutation,.01,1)||!Range(Radius,.1,.5)||!Range(Clearance,.1,2)||!Range(ProximityWeight,0,10))throw new ArgumentException("Invalid temperature, cooling, step, mutation or safety parameters.");
    }
    static bool Range(double x,double min,double max)=>double.IsFinite(x)&&x>=min&&x<=max;
}
public sealed record Fitness(double Length,double Proximity,double Score,int Collisions,double MinimumClearance,bool InBounds)
{
    public bool Feasible=>InBounds&&Collisions==0;
}
public sealed record Trace(int Evaluations,double BestScore,double Length,double Temperature);
public sealed record Run(string Algorithm,int Seed,int Evaluations,double Milliseconds,V3[] Route,Fitness Fitness,int RejectedCollisions,int UnsafeCandidates,int AcceptedWorse,int LastImprovement,int EvaluationsToWithinOnePercent,Trace[] History);
public sealed record Summary(string Algorithm,Run Best,Run[] Runs,double MeanLength,double SdLength,double MeanScore,double MeanMilliseconds,double SdMilliseconds,double MeanConvergenceEvaluations,int FinalCollisions,double StraightLineExcessPercent,double GridLengthDifferencePercent);
public sealed record Reference(V3[] Route,double Length,int Nodes,string Method);
public sealed record Comparison(Options Options,object World,Fitness Initial,double StraightLineLowerBound,Reference GridReference,Summary[] Algorithms,string TimingScope);
public sealed record StudyRow(string Parameter,double Value,string Algorithm,int Repeats,double MeanLength,double SdLength,double MeanScore,double MeanMilliseconds,double MeanConvergenceEvaluations,int FinalCollisions,double UnsafeCandidateRate);

public sealed class RandomSource(uint seed)
{
    uint state=seed==0?1:seed;
    public uint NextUInt(){state^=state<<13;state^=state>>17;state^=state<<5;return state;}
    public double Next()=>(NextUInt()+.5)/4294967296d;
    public int Int(int n)=>(int)(Next()*n);
    public double Normal()=>Math.Sqrt(-2*Math.Log(Next()))*Math.Cos(2*Math.PI*Next());
}
