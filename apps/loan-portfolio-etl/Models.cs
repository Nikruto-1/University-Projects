using System.Text.Json;
namespace LoanPortfolioEtl;

public record Region(int RegionId, string Name);
public record Client(int ClientId, int RegionId, decimal? MonthlyIncome, decimal? MonthlyObligations);
public record Loan(int LoanId, int ClientId, decimal Principal, int TermMonths, decimal MonthlyPayment, DateOnly IssuedAt);
public record Payment(int PaymentId, int LoanId, DateOnly DueDate, decimal AmountDue, decimal AmountPaid, DateOnly? PaidAt);
public record History(int HistoryId, int ClientId, DateOnly RecordedAt, int TotalPayments, int LatePayments);
public record CleanClient(int ClientId, int RegionId, decimal MonthlyIncome, decimal MonthlyObligations, bool IncomeImputed, bool ObligationsImputed);
public record RunRequest(string AsOf, Dictionary<string,string> Files);
public record Issue(string Table, int Row, string Reason);
public record Quality(string Table, int Input, int Loaded, int Rejected);
public record SourceInfo(string File, int Bytes, string Sha256);
public static class Codec
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    public static readonly JsonSerializerOptions Data = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower, PropertyNameCaseInsensitive = false, WriteIndented = true, UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow };
    public static string Encode<T>(T value) => JsonSerializer.Serialize(value, Data);
    public static readonly string[] Tables = ["regions", "clients", "loans", "payments", "credit_history"];
}
