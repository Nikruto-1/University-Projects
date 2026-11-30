using System.Text.Json;
namespace StoreRatingAnalytics;
public static class Verification
{
 public static object Run()
 {
  string parent=Path.Combine(Path.GetTempPath(),"rating-scope-verification"),folder=Path.Combine(parent,Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
  var checks=new List<SqlCheck>();var measured=new List<object>();int sequence=0;
  void Check(string name,bool value){checks.Add(new(name,value));if(!value)throw new InvalidDataException("Verification failed: "+name);}
  RunResult Run(string csv,Parameters? p=null,bool small=true){using var engine=new RatingEngine(Path.Combine(folder,(++sequence).ToString()));return engine.Run(new(csv,p),small);}
  string Generate(int n,int seed=9)=>JsonSerializer.SerializeToElement(InputData.Generate(n,seed),Codec.Json).GetProperty("csv").GetString()!;
  bool Reject(Action operation){try{operation();return false;}catch(ArgumentException){return true;}}
  try
  {
   var reference=Run(InputData.Reference);Check("Handout ST01 average is 4",reference.Stores.Single(x=>x.Store=="ST01").Average==4);Check("Handout ST02 average is 4",reference.Stores.Single(x=>x.Store=="ST02").Average==4);
   Check("Handout counts 2 and 1 are preserved",reference.Stores.Select(x=>x.Count).SequenceEqual(new long[]{2,1}));Check("Handout rollups include four cube levels",reference.Cube.Select(x=>x.GroupingId).Distinct().Order().SequenceEqual(new[]{0,1,2,3}));
   string weighted="store_id,product_id,rating\nST01,P01,5\n"+string.Concat(Enumerable.Repeat("ST01,P02,1\n",9));var w=Run(weighted);
   Check("Weighted average is 1.4, not average-of-averages 3",w.Stores.Single().Average==1.4m&&w.Total.Count==10);Check("Identical rows remain independent ratings",w.Total.Count==10&&w.RejectedRows==0);
   var fractional=Run("store_id,product_id,rating\nALL,ALL,1.25\nALL,ALL,4.75\n");Check("Fractional decimal ratings are supported",fractional.Total.Sum==6&&fractional.Total.Average==3);
   Check("Real ALL identifiers do not collide with rollups",fractional.Cube.Length==4&&fractional.Cube.Select(x=>x.GroupingId).Distinct().Count()==4);
   var empty=Run(InputData.Reference,new(2,3,"ST02","P02"));Check("Empty slice has null mean, not zero",empty.SelectedRows==0&&empty.Total.Average is null&&empty.Cube.Length==1);
   var slice=Run(InputData.Reference,new(2,3,"ST01","P01"));Check("Store/product slice is independently verified in SQL",slice.SelectedRows==1&&slice.Total.Average==5&&slice.Checks.All(x=>x.Passed));
   var quoted=Run("\ufeff\"rating\",\"product_id\",\"store_id\"\r\n5,P01,ST01\r\n3,P02,ST01\r\n");Check("Quoted reordered header, BOM and CRLF parse correctly",quoted.Total.Average==4&&quoted.SelectedRows==2);
   string dirty=InputData.Reference+"ST01,P01,NaN\nST01,P01,6\nST01,P01,1.0000001\nST01,P01,\nST01,P01,5,extra\n\"bad,id\",P01,3\n";var clean=Run(dirty);
   Check("Six invalid rows are rejected without zero substitution",clean.AcceptedRows==3&&clean.RejectedRows==6&&clean.Total.Average==4);Check("Reject reasons distinguish syntax, range and precision",clean.Issues.Select(x=>x.Reason).Distinct().Count()==5);
   Check("Unclosed CSV quotes are rejected",Reject(()=>InputData.Read("store_id,product_id,rating\n\"ST01,P01,4",true)));
   Check("Duplicate headers are rejected",Reject(()=>InputData.Read("store_id,store_id,rating\nST01,P01,4",true)));
   Check("Ordinary analysis requires 10000 valid records",Reject(()=>InputData.Read(InputData.Reference)));
   Check("Generator rejects 9999 records",Reject(()=>InputData.Generate(9999)));Check("Generator rejects 50001 records",Reject(()=>InputData.Generate(50001)));
   Check("Unknown filter is rejected",Reject(()=>Run(InputData.Reference,new(2,2,"UNKNOWN"))));Check("Invalid mapper partition count is rejected",Reject(()=>Run(InputData.Reference,new(0,2))));
   string generated=Generate(10000);Check("Seeded generator repeats byte-identical CSV",generated==Generate(10000));Check("Another seed changes the dataset",generated!=Generate(10000,10));
   var one=Run(generated,new(1,1),false);var many=Run(generated,new(7,5),false);
   Check("10000 records are genuinely processed",many.SelectedRows==10000&&many.StoreJob.MapEmissions==10000&&many.CubeJob.MapEmissions==10000);
   Check("Mapper counts conserve all records",many.StoreJob.Mappers.Sum(x=>x.Records)==10000&&many.CubeJob.Mappers.Sum(x=>x.Records)==10000);
   Check("Combiner reduces transferred records",many.StoreJob.CombinedPartials<10000&&many.StoreJob.ShuffledPartials==many.StoreJob.CombinedPartials);
   Check("Reducer observations conserve all records",many.StoreJob.Reducers.Sum(x=>x.Observations)==10000);
   Check("Partitioning does not alter store averages",Codec.Encode(one.Stores)==Codec.Encode(many.Stores));Check("Partitioning does not alter any cube level",Codec.Encode(one.Cube)==Codec.Encode(many.Cube));
   Check("Every cube cell matches independent SQL",many.Checks.All(x=>x.Passed));measured.Add(new{records=10000,mean=many.Total.Average,sum=many.Total.Sum,stores=many.Stores.Length,cubeRows=many.Cube.Length,many.NativeVersion});
   var max=Run(Generate(50000),new(8,4),false);Check("50000 records are genuinely processed and SQL-checked",max.SelectedRows==50000&&max.Checks.All(x=>x.Passed));measured.Add(new{records=50000,mean=max.Total.Average,sum=max.Total.Sum,stores=max.Stores.Length,cubeRows=max.Cube.Length,max.NativeVersion});
   Check("Exports include full store and cube CSV",File.ReadAllLines(Path.Combine(folder,sequence.ToString(),"store-ratings.csv")).Length==max.Stores.Length+1&&File.ReadAllLines(Path.Combine(folder,sequence.ToString(),"olap-cube.csv")).Length==max.Cube.Length+1);
   return new{passed=checks.Count,failed=0,checks,measured};
  }
  finally{if(Path.GetDirectoryName(Path.GetFullPath(folder))==Path.GetFullPath(parent)&&Directory.Exists(folder))Directory.Delete(folder,true);}
 }
}
