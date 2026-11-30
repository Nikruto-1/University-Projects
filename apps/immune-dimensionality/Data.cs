using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
namespace ImmuneProjection;
public static class Data
{
    public const string WineSha="6be6b1203f3d51df0b553a70e57b8a723cd405683958204f96d23d7cd6aea659";
    public static string Hash(string file)=>Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file))).ToLowerInvariant();
    public static void VerifyFiles(string root)
    {
        var manifest=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"provenance.json")));
        foreach(var file in manifest.RootElement.GetProperty("files").EnumerateObject())if(Hash(Path.Combine(root,file.Name))!=file.Value.GetString())throw new InvalidDataException("Dataset digest mismatch: "+file.Name);
    }
    public static Dataset Wine(string root)
    {
        string file=Path.Combine(root,"wine.data");if(Hash(file)!=WineSha)throw new InvalidDataException("Unexpected UCI Wine snapshot.");
        var rows=File.ReadAllLines(file).Where(x=>!string.IsNullOrWhiteSpace(x)).Select(x=>x.Split(',').Select(y=>double.Parse(y,CultureInfo.InvariantCulture)).ToArray()).ToArray();
        if(rows.Length!=178||rows.Any(x=>x.Length!=14||x.Any(y=>!double.IsFinite(y))))throw new InvalidDataException("Invalid Wine schema.");
        return new(rows.Select(x=>x.Skip(1).ToArray()).ToArray(),rows.Select(x=>(int)x[0]).ToArray(),["alcohol","malic_acid","ash","alcalinity_of_ash","magnesium","total_phenols","flavanoids","nonflavanoid_phenols","proanthocyanins","color_intensity","hue","od280_od315","proline"]);
    }
    public static Dataset Transactions(string root)
    {
        var rows=File.ReadAllLines(Path.Combine(root,"transactions.csv")).Skip(1).Where(x=>!string.IsNullOrWhiteSpace(x)).Select(x=>x.Split(',').Select(y=>double.Parse(y,CultureInfo.InvariantCulture)).ToArray()).ToArray();
        if(rows.Length!=1000||rows.Any(x=>x.Length!=6))throw new InvalidDataException("Invalid example schema.");
        return new(rows.Select(x=>x.Take(5).ToArray()).ToArray(),rows.Select(x=>(int)x[5]).ToArray(),["amount","hour","frequency","declines","balance"]);
    }
    public static (int[] Train,int[] Test) WineSplit()
    {var ids=Enumerable.Range(0,178).ToArray();new RandomSource(9).Shuffle(ids);return(ids.Take(124).ToArray(),ids.Skip(124).ToArray());}
    public static (int[] Train,int[] Test) ExampleSplit(string root)
    {using var json=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"example-split.json")));return(json.RootElement.GetProperty("train").EnumerateArray().Select(x=>x.GetInt32()).ToArray(),json.RootElement.GetProperty("test").EnumerateArray().Select(x=>x.GetInt32()).ToArray());}
}
public sealed record Standardizer(double[] Mean,double[] Scale)
{
    public static Standardizer Fit(double[][] x)
    {
        int dimensions=x[0].Length;var mean=new double[dimensions];var scale=new double[dimensions];
        for(int j=0;j<dimensions;j++){mean[j]=x.Average(row=>row[j]);double variance=x.Average(row=>Math.Pow(row[j]-mean[j],2));scale[j]=variance>1e-24?Math.Sqrt(variance):1;}
        return new(mean,scale);
    }
    public double[][] Transform(double[][] x)=>x.Select(row=>row.Select((v,j)=>(v-Mean[j])/Scale[j]).ToArray()).ToArray();
}
