namespace ImmuneProjection;
public sealed record Options
{
    public int Seed{get;init;}=9;
    public int Memory{get;init;}=32;
    public int Epochs{get;init;}=8;
    public int Clones{get;init;}=4;
    public double Mutation{get;init;}=.15;
    public double Suppression{get;init;}=.9;
    public int MappingSteps{get;init;}=100;
    public int Repeats{get;init;}=3;
    public void Validate()
    {
        if(Seed<1||Seed>1000000||Memory<12||Memory>64||Epochs<3||Epochs>15||Clones<1||Clones>8||MappingSteps<30||MappingSteps>200||Repeats<1||Repeats>5||!double.IsFinite(Mutation)||Mutation<.01||Mutation>.5||!double.IsFinite(Suppression)||Suppression<.1||Suppression>2.5)throw new ArgumentException("Seed 1–1000000; memory 12–64; epochs 3–15; clones 1–8; mapping steps 30–200; repeats 1–5; mutation .01–.5; suppression .1–2.5.");
    }
}
public sealed class RandomSource(uint seed)
{
    uint state=seed==0?1:seed;
    public uint NextUInt(){state^=state<<13;state^=state>>17;state^=state<<5;return state;}
    public double Next()=>(NextUInt()+.5)/4294967296d;
    public int Int(int n)=>(int)(Next()*n);
    public double Normal()=>Math.Sqrt(-2*Math.Log(Next()))*Math.Cos(2*Math.PI*Next());
    public void Shuffle<T>(T[] values){for(int i=values.Length-1;i>0;i--){int j=Int(i+1);(values[i],values[j])=(values[j],values[i]);}}
}
public sealed record Dataset(double[][] X,int[] Labels,string[] Features);
public sealed record Epoch(int Number,int Cells,int Clones,int Suppressed,int Capped,double MeanAffinity,double CoverageRmse);
public sealed record GeometryMetrics(double Stress,double DistanceScale,double Trustworthiness,double NeighborRecall,int Neighbors,int EvaluatedPoints);
public sealed record ProjectionRun(string Method,int Seed,double FitMilliseconds,double TransformMilliseconds,GeometryMetrics Quality,double[][] Coordinates,double[][] Prototypes,double[][] PrototypeCoordinates,Epoch[] Learning,double[] MappingStress,double[] ExplainedVarianceRatio,int Cells);
public sealed record ProjectionSummary(string Method,double MeanStress,double SdStress,double MeanTrustworthiness,double SdTrustworthiness,double MeanNeighborRecall,double MeanFitMilliseconds,double MeanTransformMilliseconds,ProjectionRun[] Runs);
public sealed record ProjectionResult(Options Options,int InputDimensions,int OutputDimensions,int[] TrainIds,int[] TestIds,int[] DisplayLabels,double[][] DisplayValues,string[] Features,double[] TrainMean,double[] TrainScale,ProjectionSummary[] Methods,string DatasetSha256,string Protocol);
public sealed record StudyRow(string Parameter,double Value,int Repeats,double MeanStress,double SdStress,double MeanTrustworthiness,double MeanNeighborRecall,double MeanFitMilliseconds,double MeanCells);
