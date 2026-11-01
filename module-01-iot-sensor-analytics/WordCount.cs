using System.Text;
using System.Text.RegularExpressions;
namespace SensorAnalytics;
public static class WordCount
{
    static readonly Regex Words=new(@"[\p{L}\p{Nd}]+",RegexOptions.Compiled|RegexOptions.CultureInvariant);
    public static IEnumerable<KeyValuePair<string,long>> Map(string line)
    {
        foreach(Match match in Words.Matches(line.Normalize(NormalizationForm.FormC).ToLowerInvariant()))yield return new(match.Value,1);
    }
    public static Dictionary<string,long> Combine(IEnumerable<KeyValuePair<string,long>> mapped)
    {
        Dictionary<string,long> totals=new(StringComparer.Ordinal);
        foreach(var (word,count) in mapped)totals[word]=checked(totals.GetValueOrDefault(word)+count);
        return totals;
    }
    public static long Reduce(IEnumerable<long> counts)=>counts.Aggregate(0L,(a,b)=>checked(a+b));
    public static object Run(WordRequest request)
    {
        if(request.Text is null||request.Text.Length>20000||request.Partitions is <1 or >8)throw new ArgumentException("Text limit 20,000 characters; logical partitions 1–8.");
        var lines=request.Text.Replace("\r\n","\n").Split('\n');var parts=new Dictionary<string,long>[request.Partitions];
        Parallel.For(0,request.Partitions,p=>{
            var slice=lines.Where((_,i)=>i%request.Partitions==p);
            parts[p]=Combine(slice.SelectMany(Map));
        });
        // Shuffle groups partial sums by key, then Reduce sums associative counters.
        var counts=parts.SelectMany(x=>x).GroupBy(x=>x.Key,StringComparer.Ordinal).Select(g=>new{word=g.Key,count=Reduce(g.Select(x=>x.Value))}).OrderByDescending(x=>x.count).ThenBy(x=>x.word,StringComparer.Ordinal).ToArray();
        return new{partitions=request.Partitions,logicalLines=lines.Length,tokenCount=counts.Sum(x=>x.count),distinctWords=counts.Length,combinedPairs=parts.Sum(x=>x.Count),counts};
    }
}
