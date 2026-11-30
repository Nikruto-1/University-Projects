using System.Text.Json;
using System.Text.Json.Serialization;
namespace RetailCategoryAnalytics;

public sealed record Product(string ProductId, string Category, string Name);
public sealed record Sale(string TransactionId,string StoreId,string ProductId,int Quantity,decimal Amount,string CustomerId,DateTime EventTs,DateOnly SalesDate);
public sealed record DataIssue(string Source,int Row,string Code,string Detail);
public sealed record InputBatch(Sale[] Sales,Product[] Products,int InputRows,DataIssue[] Issues);
public sealed record AnalysisParameters(string? From=null,string? To=null,string? Store=null);
public sealed record RunRequest(string SalesCsv,string ProductsJson,AnalysisParameters? Parameters=null,string? RefreshCsv=null);
public sealed record RefreshSummary(string[] ReplacedDates,int BeforeRows,int AfterRows,decimal BeforeRevenue,decimal AfterRevenue,bool RepeatedRefreshStable);
public sealed record FileInfoResult(string Path,long Bytes,string Sha256);
public sealed record RunResult(object Summary,object Quality,List<Dictionary<string,object?>> Categories,
    List<Dictionary<string,object?>> Daily,List<Dictionary<string,object?>> DailyProducts,List<Dictionary<string,object?>> TopProducts,
    List<Dictionary<string,object?>> StoreSummary,List<Dictionary<string,object?>> DailyStores,DataIssue[] Issues,
    RefreshSummary? Refresh,object Validation,FileInfoResult[] Files,object[] Steps,string[] Sql,double ElapsedMs);
public static class Codec
{
    public static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web){WriteIndented=true};
    public static readonly JsonSerializerOptions Input=new(){PropertyNamingPolicy=JsonNamingPolicy.SnakeCaseLower,UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow};
    public static string Encode(object value)=>JsonSerializer.Serialize(value,Json);
}
