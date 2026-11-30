using System.Diagnostics;
namespace StoreRatingAnalytics;
public static class MapReduce
{
 static int Bucket(Key key,int count)
 {
  uint hash=2166136261;foreach(char c in key.Store+'\0'+key.Product){hash^=c;hash*=16777619;}return(int)(hash%(uint)count);
 }
 public static JobResult Run(Rating[] input,Parameters options,bool byProduct)
 {
  if(options.Mappers is <1 or >16||options.Reducers is <1 or >16)throw new ArgumentException("Use 1–16 mapper/reducer partitions.");
  var parallel=new ParallelOptions{MaxDegreeOfParallelism=Math.Min(options.Mappers,Math.Max(1,Environment.ProcessorCount))};
  var watch=Stopwatch.StartNew();var partials=new Dictionary<Key,Measure>[options.Mappers];var maps=new MapperTrace[options.Mappers];
  Parallel.For(0,options.Mappers,parallel,i=>
  {
   int from=i*input.Length/options.Mappers,to=(i+1)*input.Length/options.Mappers;var local=new Dictionary<Key,Measure>();
   for(int row=from;row<to;row++){var r=input[row];var key=new Key(r.Store,byProduct?r.Product:null);local[key]=local.GetValueOrDefault(key)+new Measure(r.Value,1);}
   partials[i]=local;maps[i]=new(i,from,to,to-from,local.Count,Environment.CurrentManagedThreadId);
  });
  double mapMs=watch.Elapsed.TotalMilliseconds;watch.Restart();
  var shuffled=Enumerable.Range(0,options.Reducers).Select(_=>new List<KeyValuePair<Key,Measure>>()).ToArray();
  foreach(var partition in partials)foreach(var pair in partition)shuffled[Bucket(pair.Key,options.Reducers)].Add(pair);
  double shuffleMs=watch.Elapsed.TotalMilliseconds;watch.Restart();
  var reduced=new Dictionary<Key,Measure>[options.Reducers];var traces=new ReducerTrace[options.Reducers];
  Parallel.For(0,options.Reducers,new ParallelOptions{MaxDegreeOfParallelism=Math.Min(options.Reducers,Math.Max(1,Environment.ProcessorCount))},i=>
  {
   var result=new Dictionary<Key,Measure>();foreach(var pair in shuffled[i])result[pair.Key]=result.GetValueOrDefault(pair.Key)+pair.Value;
   reduced[i]=result;traces[i]=new(i,shuffled[i].Count,result.Count,result.Values.Sum(v=>v.Count));
  });
  double reduceMs=watch.Elapsed.TotalMilliseconds;var groups=new Dictionary<Key,Measure>();foreach(var partition in reduced)foreach(var pair in partition)groups.Add(pair.Key,pair.Value);
  return new(groups,new(byProduct?"store_id + product_id":"store_id",input.Length,input.Length,partials.Sum(x=>x.Count),shuffled.Sum(x=>x.Count),groups.Count,mapMs,shuffleMs,reduceMs,maps,traces));
 }
}
