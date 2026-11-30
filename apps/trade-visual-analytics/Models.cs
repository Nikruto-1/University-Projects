using System.Text.Json;
namespace TradeVisualAnalytics;

public sealed record Country(string Id,string Name,string RegionId,string Region,string IncomeId,string Income);
public sealed record Observation(string Country,int Year,double? TradePct,double? ExportUsd,double? ImportUsd);
public sealed record TradeFlow(string Reporter,string Partner,int Year,double Usd);
public sealed record Download(string Url,string Sha256,int Bytes);
public sealed record AvailabilityGap(string Reporter,string Url,int Status,string Reason);
public sealed record Snapshot(DateTimeOffset FetchedAt,Country[] Countries,Observation[] Observations,TradeFlow[] Flows,Download[] Downloads,string[] RequestedReporters,AvailabilityGap[] AvailabilityGaps);
public sealed record Query(int Year=2023,string[]? IncomeGroups=null,int Top=12);
public sealed record TreeNode(string Id,string Name,double? Value=null,TreeNode[]? Children=null);
public sealed record SankeyNode(string Id,string Name,string Side);
public sealed record SankeyLink(string Source,string Target,double Value);
public static class Codec
{
    public static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web){WriteIndented=false};
    public static string Encode<T>(T value)=>JsonSerializer.Serialize(value,Json);
    public static T Read<T>(string file)=>JsonSerializer.Deserialize<T>(File.ReadAllText(file),Json)??throw new InvalidDataException(file);
}
