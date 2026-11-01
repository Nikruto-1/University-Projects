using System.Text.Json;
namespace SensorAnalytics;
public record Parameters(int WindowMinutes=60,double TemperatureMin=18,double TemperatureMax=30,double HumidityMin=30,double HumidityMax=70,double PressureMin=980,double PressureMax=1040,double BreachFraction=.25,int MinReadings=30,int MinBreachWindows=3)
{
    public void Validate()
    {
        static bool Bounds(double a,double b,double lower,double upper)=>double.IsFinite(a)&&double.IsFinite(b)&&a<=b&&a>=lower&&b<=upper;
        if(WindowMinutes is <1 or >1440 || !Bounds(TemperatureMin,TemperatureMax,-50,80)||!Bounds(HumidityMin,HumidityMax,0,100)||!Bounds(PressureMin,PressureMax,800,1200)||!double.IsFinite(BreachFraction)||BreachFraction is <0 or >1 ||MinReadings is <1 or >20000||MinBreachWindows is <1 or >20000)throw new ArgumentException("Invalid bounds, window or systematic-breach parameters.");
    }
}
public record AnalyzeRequest(string Csv,Parameters? Parameters=null);
public record Measurement(int SourceRow,string SensorId,double Temperature,double Humidity,double Pressure,DateTimeOffset Timestamp);
public record Issue(int Row,string Reason);
public record WordRequest(string Text,int Partitions=4);
public static class Codec
{
    public static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web){WriteIndented=true};
    public static readonly JsonSerializerOptions Data=new(){PropertyNamingPolicy=JsonNamingPolicy.SnakeCaseLower};
    public static readonly string[] Headers=["sensor_id","temperature","humidity","pressure","timestamp"];
    public static string Hash(byte[] bytes)=>Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(bytes));
}
