using System.Text.Json;
namespace StoreRatingAnalytics;
public sealed record Rating(string Store,string Product,decimal Value);
public sealed record Issue(int Row,string Reason);
public sealed record Batch(Rating[] Ratings,int DataRows,int Rejected,Issue[] Issues,string Sha256);
public sealed record Parameters(int Mappers=4,int Reducers=4,string? Store=null,string? Product=null);
public sealed record RunRequest(string Csv,Parameters? Parameters=null);
public readonly record struct Key(string Store,string? Product=null);
public readonly record struct Measure(decimal Sum,long Count)
{
 public decimal? Average=>Count==0?null:Sum/Count;
 public static Measure operator +(Measure a,Measure b)=>new(a.Sum+b.Sum,a.Count+b.Count);
}
public sealed record GroupResult(string? Store,string? Product,int GroupingId,long Count,decimal Sum,decimal? Average);
public sealed record MapperTrace(int Partition,int From,int To,int Records,int PartialKeys,int ThreadId);
public sealed record ReducerTrace(int Partition,int PartialKeys,int OutputKeys,long Observations);
public sealed record JobTrace(string Key,int InputRecords,int MapEmissions,int CombinedPartials,int ShuffledPartials,int OutputKeys,double MapMilliseconds,double ShuffleMilliseconds,double ReduceMilliseconds,MapperTrace[] Mappers,ReducerTrace[] Reducers);
public sealed record JobResult(Dictionary<Key,Measure> Groups,JobTrace Trace);
public sealed record SqlCheck(string Name,bool Passed);
public sealed record RunResult(string Application,string InputSha256,int InputRows,int AcceptedRows,int RejectedRows,int SelectedRows,Issue[] Issues,Parameters Parameters,GroupResult[] Stores,GroupResult[] Cube,GroupResult Total,string NativeVersion,SqlCheck[] Checks,JobTrace StoreJob,JobTrace CubeJob,double DurationMilliseconds,string[] Sql,string ExecutionMode);
public static class Codec
{
 public static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web);
 public static string Encode<T>(T value)=>JsonSerializer.Serialize(value,Json);
}
