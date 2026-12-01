using System.Diagnostics;
using System.Text.Json;
using System.Security.Cryptography;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
if(args.Length!=4)throw new ArgumentException("Arguments: model.onnx token-ids.json output.json revision");
var json=new JsonSerializerOptions(JsonSerializerDefaults.Web){WriteIndented=false};var input=JsonSerializer.Deserialize<TokenInput>(File.ReadAllText(args[1]),json)!;
var watch=Stopwatch.StartNew();using var options=new SessionOptions{IntraOpNumThreads=2,InterOpNumThreads=1};using var session=new InferenceSession(args[0],options);var loadSeconds=watch.Elapsed.TotalSeconds;
Console.WriteLine(JsonSerializer.Serialize(new{inputs=session.InputMetadata.ToDictionary(x=>x.Key,x=>x.Value.Dimensions),outputs=session.OutputMetadata.ToDictionary(x=>x.Key,x=>x.Value.Dimensions),loadSeconds}));
var vectors=new List<object>();
foreach(var row in input.Rows){
 var feeds=new List<NamedOnnxValue>();foreach(var name in session.InputMetadata.Keys){var values=name switch{"input_ids"=>row.InputIds,"attention_mask"=>row.AttentionMask,"token_type_ids"=>new long[row.InputIds.Length],_=>throw new Exception("Unexpected model input "+name)};feeds.Add(NamedOnnxValue.CreateFromTensor(name,new DenseTensor<long>(values,new[]{1,values.Length})));}
 var t=Stopwatch.StartNew();using var output=session.Run(feeds);var tensor=output.Single().AsTensor<float>();var shape=tensor.Dimensions.ToArray();Console.WriteLine(row.Id+" "+string.Join('x',shape)+" "+t.Elapsed.TotalSeconds.ToString("F3"));
 if(shape.Length!=3||shape[0]!=1||shape[1]!=row.InputIds.Length||shape[2]!=128)throw new Exception("Expected genuine ColBERT token projection [1,tokens,128].");
 var matrix=new List<float[]>();foreach(var i in row.KeepIndices){var v=Enumerable.Range(0,128).Select(j=>tensor[0,i,j]).ToArray();var norm=Math.Sqrt(v.Sum(x=>(double)x*x));if(norm<1e-12||v.Any(x=>!float.IsFinite(x)))throw new Exception("Invalid token vector");matrix.Add(v.Select(x=>(float)(x/norm)).ToArray());}
 vectors.Add(new{id=row.Id,role=row.Role,text=row.Text,tokens=row.Tokens,vectors=matrix,encodingSeconds=t.Elapsed.TotalSeconds});
}
string Hash(string p){using var stream=File.OpenRead(p);return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();}
var result=new{provenance=new{model="jinaai/jina-colbert-v2",revision=args[3],sourceUrl="https://huggingface.co/jinaai/jina-colbert-v2/tree/"+args[3],license="CC BY-NC 4.0",licenseUrl="https://creativecommons.org/licenses/by-nc/4.0/",dimensions=128,onnxRuntime="Microsoft.ML.OnnxRuntime 1.32.0",modelSha256=Hash(args[0]),modelDataSha256=Hash(args[0]+"_data"),input.TokenizerSha256,input.TokenizerVersion,loadSeconds,totalPreparationSeconds=watch.Elapsed.TotalSeconds,scope="Actual contextual token embeddings from pretrained ColBERT projection. Query/document markers are encoded. Special and punctuation-only tokens are excluded from MaxSim; no query-mask expansion, no model fine-tuning. L2-normalised token vectors and simplified local MaxSim. Only listed queries are cached; arbitrary new queries require preparation with this tool. Offline model encoding is excluded from online scoring latency."},rows=vectors};
File.WriteAllText(args[2],JsonSerializer.Serialize(result,json)+"\n");
record TokenInput(string TokenizerSha256,string TokenizerVersion,TokenRow[] Rows);
record TokenRow(string Id,string Role,string Text,long[] InputIds,long[] AttentionMask,int[] KeepIndices,string[] Tokens);
