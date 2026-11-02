using System.Globalization;
using System.Text.Json;
using GeneticArena.Examples;
var json=new JsonSerializerOptions(JsonSerializerDefaults.Web){WriteIndented=true};
try {
    if(args.SequenceEqual(new[]{"--verify"})) {Console.WriteLine(JsonSerializer.Serialize(RastriginExample.Verify(),json));return 0;}
    var values=new Dictionary<string,string>(StringComparer.Ordinal);
    for(int i=0;i<args.Length;i++) {
        if(!args[i].StartsWith("--")||i+1>=args.Length)throw new ArgumentException("Use --name value or --verify.");
        string key=args[i][2..];if(!new[]{"population", "generations", "repeats", "seed","output"}.Contains(key)||!values.TryAdd(key,args[++i]))throw new ArgumentException("Unknown or duplicate option: "+key);
    }
    int Read(string name,int fallback)=>values.TryGetValue(name,out var value)?int.Parse(value,CultureInfo.InvariantCulture):fallback;
    var result=RastriginExample.Compare(new RastriginRequest(Read("population",60),Read("generations",200),Read("repeats",10),Read("seed",9)));
    string text=JsonSerializer.Serialize(result,json);Console.WriteLine(text);
    if(values.TryGetValue("output",out var output)) {var full=Path.GetFullPath(output);Directory.CreateDirectory(Path.GetDirectoryName(full)!);File.WriteAllText(full,text+Environment.NewLine);}
    return 0;
} catch(Exception ex) {Console.Error.WriteLine(ex.Message);return 1;}
