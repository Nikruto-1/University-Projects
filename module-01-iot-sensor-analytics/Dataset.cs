using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.VisualBasic.FileIO;
namespace SensorAnalytics;
public sealed record Dataset(Measurement[] Rows,Issue[] Issues,int InputRows,int DuplicateRows,int InvalidRows,string Sha256,int SourceBytes)
{
    public static Dataset Read(string csv)
    {
        if(string.IsNullOrWhiteSpace(csv)||Encoding.UTF8.GetByteCount(csv)>2_000_000)throw new ArgumentException("CSV must be nonempty and at most 2 MB.");
        csv=csv.TrimStart('\uFEFF');
        using var parser=new TextFieldParser(new StringReader(csv)){TextFieldType=FieldType.Delimited,HasFieldsEnclosedInQuotes=true,TrimWhiteSpace=true};parser.SetDelimiters(",");
        string[]? headers;try {headers=parser.ReadFields();}catch(MalformedLineException){throw new ArgumentException("Malformed CSV header.");}
        if(headers is null||headers.Length!=5||headers.Distinct(StringComparer.Ordinal).Count()!=5||Codec.Headers.Any(h=>!headers.Contains(h,StringComparer.Ordinal)))throw new ArgumentException("CSV needs exactly sensor_id, temperature, humidity, pressure, timestamp headers.");
        var indices=Codec.Headers.Select(h=>Array.IndexOf(headers,h)).ToArray();
        List<Measurement> rows=[];List<Issue> issues=[];HashSet<(string,DateTimeOffset)> seen=[];HashSet<string> sensors=[];int count=0,duplicates=0,invalid=0;
        while(!parser.EndOfData)
        {
            if(++count>20000)throw new ArgumentException("Maximum 20,000 input records.");
            string[]? fields;try{fields=parser.ReadFields();}catch(MalformedLineException){issues.Add(new(count,"Malformed CSV record"));invalid++;continue;}
            if(fields is null||fields.Length!=5){issues.Add(new(count,"Expected five fields"));invalid++;continue;}
            var id=fields[indices[0]];var timestamp=fields[indices[4]];
            bool ok=Regex.IsMatch(id,@"\A[A-Za-z0-9_-]{1,32}\z") && Regex.IsMatch(timestamp,@"\A\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(?:\.\d{1,7})?(?:Z|[+-]\d{2}:\d{2})\z");
            bool a=double.TryParse(fields[indices[1]],NumberStyles.Float,CultureInfo.InvariantCulture,out double t),b=double.TryParse(fields[indices[2]],NumberStyles.Float,CultureInfo.InvariantCulture,out double h),c=double.TryParse(fields[indices[3]],NumberStyles.Float,CultureInfo.InvariantCulture,out double p);
            bool d=DateTimeOffset.TryParse(timestamp,CultureInfo.InvariantCulture,DateTimeStyles.None,out var time);
            if(!ok||!a||!b||!c||!d||!double.IsFinite(t)||!double.IsFinite(h)||!double.IsFinite(p)||t is <-50 or >80||h is <0 or >100||p is <800 or >1200){issues.Add(new(count,"Invalid identifier, UTC timestamp or physical measurement"));invalid++;continue;}
            time=time.ToUniversalTime();
            if(!seen.Add((id,time))){issues.Add(new(count,"Duplicate sensor and UTC timestamp; first valid record wins"));duplicates++;continue;}
            sensors.Add(id);if(sensors.Count>64)throw new ArgumentException("Maximum 64 distinct sensors.");
            rows.Add(new(count,id,t,h,p,time));
        }
        return new(rows.ToArray(),issues.ToArray(),count,duplicates,invalid,Codec.Hash(Encoding.UTF8.GetBytes(csv)),Encoding.UTF8.GetByteCount(csv));
    }
    public static string Demo()
    {
        var random=new Random(9);var start=new DateTimeOffset(2026,10,31,0,0,0,TimeSpan.Zero);var csv=new StringBuilder("sensor_id,temperature,humidity,pressure,timestamp\n");
        void Add(string id,double t,double h,double p,DateTimeOffset time)=>csv.AppendLine(FormattableString.Invariant($"{id},{t:F2},{h:F2},{p:F2},{time:yyyy-MM-ddTHH:mm:ssZ}"));
        for(int i=0;i<1440;i++)for(int sensor=1;sensor<=6;sensor++)
        {
            double t=22+sensor*.2+Math.Sin(i/180.0)*1.5+(random.NextDouble()-.5)*.6;
            if(sensor==2&&i%10<4)t=34+(random.NextDouble()-.5);
            double h=52-1.2*(t-22)+(random.NextDouble()-.5)*4;
            if(sensor==3&&i%10<5)h=82+(random.NextDouble()-.5)*2;
            double p=1012+Math.Sin(i/90.0)*4+(random.NextDouble()-.5)*2;
            if(sensor==4&&i%10<3)p=950+(random.NextDouble()-.5)*2;
            Add($"S{sensor:00}",t,h,p,start.AddMinutes(i));
        }
        Add("S07",35,50,1012,start);Add("S07",36,51,1012,start.AddHours(2));
        csv.AppendLine(csv.ToString().Split('\n')[1].TrimEnd('\r'));
        foreach(var line in new[]{"BAD1,999,50,1012,2026-10-31T01:00:00Z","BAD2,22,101,1012,2026-10-31T01:00:00Z","BAD3,22,50,-1,2026-10-31T01:00:00Z","BAD4,,50,1012,2026-10-31T01:00:00Z","BAD5,22,50,1012,2026-99-99T01:00:00Z",",22,50,1012,2026-10-31T01:00:00Z","BAD7,NaN,50,1012,2026-10-31T01:00:00Z"})csv.AppendLine(line);
        return csv.ToString().Replace("\r\n","\n");
    }
}
