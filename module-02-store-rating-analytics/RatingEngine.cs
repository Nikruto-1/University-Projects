using DuckDB.NET.Data;
using System.Globalization;
using System.Diagnostics;
using System.Text.Json;
namespace StoreRatingAnalytics;
public sealed class RatingEngine : IDisposable
{
 readonly DuckDBConnection db;public string Folder{get;}public List<string> Queries{get;}=[];
 public RatingEngine(string folder){Folder=Path.GetFullPath(folder);Directory.CreateDirectory(Folder);db=new("Data Source=:memory:");db.Open();Execute("SET threads=2; SET memory_limit='256MB';");}
 static string Literal(string value)=>"'"+value.Replace("'","''")+"'";
 void Execute(string sql){using var c=db.CreateCommand();c.CommandText=sql;c.ExecuteNonQuery();Queries.Add(sql);}
 public static GroupResult Row(string? s,string? p,int mask,Measure m)=>new(s,p,mask,m.Count,m.Sum,m.Average);
 static GroupResult[] Cube(Dictionary<Key,Measure> leaves)
 {
  var rows=leaves.Select(x=>Row(x.Key.Store,x.Key.Product,0,x.Value)).ToList();
  foreach(var group in leaves.GroupBy(x=>x.Key.Store))rows.Add(Row(group.Key,null,1,group.Select(x=>x.Value).Aggregate(new Measure(),(a,b)=>a+b)));
  foreach(var group in leaves.GroupBy(x=>x.Key.Product))rows.Add(Row(null,group.Key,2,group.Select(x=>x.Value).Aggregate(new Measure(),(a,b)=>a+b)));
  rows.Add(Row(null,null,3,leaves.Values.Aggregate(new Measure(),(a,b)=>a+b)));
  return rows.OrderBy(x=>x.GroupingId).ThenBy(x=>x.Store,StringComparer.Ordinal).ThenBy(x=>x.Product,StringComparer.Ordinal).ToArray();
 }
 public RunResult Run(RunRequest request,bool allowSmall=false)
 {
  if(request is null)throw new ArgumentException("Provide a request.");var clock=Stopwatch.StartNew();var batch=InputData.Read(request.Csv,allowSmall);var p=request.Parameters??new();
  foreach(var (filter,ids) in new[]{(p.Store,batch.Ratings.Select(r=>r.Store)),(p.Product,batch.Ratings.Select(r=>r.Product))})if(filter is not null&&!ids.Contains(filter,StringComparer.Ordinal))throw new ArgumentException("Unknown store/product filter.");
  var selected=batch.Ratings.Where(r=>(p.Store is null||r.Store==p.Store)&&(p.Product is null||r.Product==p.Product)).ToArray();
  var stores=MapReduce.Run(selected,p,false);var leaf=MapReduce.Run(selected,p,true);var cube=Cube(leaf.Groups);
  var storeRows=stores.Groups.OrderBy(x=>x.Key.Store,StringComparer.Ordinal).Select(x=>Row(x.Key.Store,null,1,x.Value)).ToArray();
  string clean=Path.Combine(Folder,"clean-input.json");File.WriteAllText(clean,Codec.Encode(batch.Ratings.Select(r=>new{store_id=r.Store,product_id=r.Product,rating=r.Value})));
  Execute($"CREATE OR REPLACE TABLE ratings AS SELECT store_id, product_id, rating::DECIMAL(18,6) rating FROM read_json({Literal(clean)},format='array',columns={{store_id:'VARCHAR',product_id:'VARCHAR',rating:'DECIMAL(18,6)'}});");
  string where="TRUE";if(p.Store is not null)where+=" AND store_id="+Literal(p.Store);if(p.Product is not null)where+=" AND product_id="+Literal(p.Product);
  string sql=$"SELECT store_id,product_id,GROUPING_ID(store_id,product_id)::INTEGER mask,COUNT(*)::BIGINT n,COALESCE(SUM(rating),0)::DECIMAL(28,6) total,AVG(rating) mean FROM ratings WHERE {where} GROUP BY CUBE(store_id,product_id) ORDER BY mask,store_id,product_id;";
  Queries.Add(sql);var sqlRows=new List<GroupResult>();using(var command=db.CreateCommand())
  {
   command.CommandText=sql;using var reader=command.ExecuteReader();while(reader.Read())sqlRows.Add(new(reader.IsDBNull(0)?null:reader.GetString(0),reader.IsDBNull(1)?null:reader.GetString(1),reader.GetInt32(2),reader.GetInt64(3),reader.GetDecimal(4),reader.IsDBNull(5)?null:Convert.ToDecimal(reader.GetDouble(5),CultureInfo.InvariantCulture)));
  }
  bool Equal(GroupResult a,GroupResult b)=>a.Store==b.Store&&a.Product==b.Product&&a.GroupingId==b.GroupingId&&a.Count==b.Count&&a.Sum==b.Sum&&(a.Average is null?b.Average is null:b.Average.HasValue&&Math.Abs(a.Average.Value-b.Average.Value)<0.000000001m);
  var sqlByKey=sqlRows.ToDictionary(x=>(x.Store,x.Product,x.GroupingId));var checks=new[]{
   new SqlCheck("Store MapReduce equals independent SQL",storeRows.Length==sqlRows.Count(r=>r.GroupingId==1)&&storeRows.All(r=>sqlByKey.TryGetValue((r.Store,r.Product,r.GroupingId),out var other)&&Equal(r,other))),
   new SqlCheck("All four OLAP levels equal SQL CUBE",cube.Length==sqlRows.Count&&cube.All(r=>sqlByKey.TryGetValue((r.Store,r.Product,r.GroupingId),out var other)&&Equal(r,other))),
   new SqlCheck("Store and cube counts conserve selected observations",storeRows.Sum(r=>r.Count)==selected.Length&&cube.Where(r=>r.GroupingId==0).Sum(r=>r.Count)==selected.Length&&cube.Single(r=>r.GroupingId==3).Count==selected.Length),
   new SqlCheck("Store and cube sums conserve raw ratings",storeRows.Sum(r=>r.Sum)==selected.Sum(r=>r.Value)&&cube.Single(r=>r.GroupingId==3).Sum==selected.Sum(r=>r.Value))};
  if(checks.Any(c=>!c.Passed))throw new InvalidDataException("MapReduce/OLAP validation failed.");
  using var version=db.CreateCommand();version.CommandText="SELECT version()";string native=(string)version.ExecuteScalar()!;
  var result=new RunResult("Rating Scope",batch.Sha256,batch.DataRows,batch.Ratings.Length,batch.Rejected,selected.Length,batch.Issues,p,storeRows,cube,cube.Single(r=>r.GroupingId==3),native,checks,stores.Trace,leaf.Trace,clock.Elapsed.TotalMilliseconds,Queries.ToArray(),"Local parallel MapReduce in one .NET process; DuckDB independently validates OLAP. Not a Hadoop/Spark cluster.");
  File.WriteAllText(Path.Combine(Folder,"result.json"),Codec.Encode(result)+"\n");File.WriteAllText(Path.Combine(Folder,"queries.sql"),string.Join("\n",Queries));File.WriteAllText(Path.Combine(Folder,"input.csv"),request.Csv);
  Export(Path.Combine(Folder,"store-ratings.csv"),storeRows);Export(Path.Combine(Folder,"olap-cube.csv"),cube);return result;
 }
 static void Export(string path,IEnumerable<GroupResult> rows)
 {
  var text=new System.Text.StringBuilder("store_id,product_id,grouping_id,count,sum_rating,average_rating\n");
  foreach(var r in rows)text.Append(r.Store??"").Append(',').Append(r.Product??"").Append(',').Append(r.GroupingId).Append(',').Append(r.Count).Append(',').Append(r.Sum.ToString(CultureInfo.InvariantCulture)).Append(',').Append(r.Average?.ToString(CultureInfo.InvariantCulture)??"").Append('\n');File.WriteAllText(path,text.ToString());
 }
 public void Dispose()=>db.Dispose();
}
