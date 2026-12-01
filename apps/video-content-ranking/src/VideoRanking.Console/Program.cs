using System.Text.Json;
using VideoRanking;
Console.OutputEncoding=System.Text.Encoding.UTF8;
try{
 string? Value(string key){var i=Array.IndexOf(args,key);return i>=0&&i+1<args.Length?args[i+1]:null;}
 var folder=Value("--data")??Path.Combine(AppContext.BaseDirectory,"data");var command=args.FirstOrDefault()??"compare";
 var embedding=Value("--embedding") is {} ep?JsonSerializer.Deserialize<QueryEmbedding>(File.ReadAllText(ep),Dataset.Json):null;
 var request=new RunRequest(Value("--query-id")??"Q1",Value("--query")??embedding?.QueryText,double.Parse(Value("--k1")??"1.2",System.Globalization.CultureInfo.InvariantCulture),double.Parse(Value("--b")??"0.75",System.Globalization.CultureInfo.InvariantCulture),int.Parse(Value("--iterations")??"200"),Embedding:embedding);
 object result=command switch{"verify"=>Verification.Run(folder),"compare"=>new Ranker(new Dataset(folder)).Run(request),_=>throw new ArgumentException("Commands: compare, verify. Options: --query-id Q1, --query text, --k1 1.2, --b 0.75, --iterations 200, --data folder, --output file.")};var json=JsonSerializer.Serialize(result,Dataset.Json);if(Value("--output") is {} output){var p=Path.GetFullPath(output);Directory.CreateDirectory(Path.GetDirectoryName(p)!);File.WriteAllText(p,json);}Console.WriteLine(json);return 0;
}catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}
