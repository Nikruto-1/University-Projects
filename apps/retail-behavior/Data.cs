using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
namespace RetailBehavior;
public sealed record Event(long Timestamp,int User,string Action,int Item,int? Transaction)
{public double Weight=>Action switch{"view"=>1,"addtocart"=>3,"transaction"=>5,_=>throw new ArgumentException("Unknown event.")};}
public sealed record DataInfo(int SourceRows,int CleanRows,int Duplicates,int TrainEvents,int ValidationEvents,int TestEvents,int Users,int Items,string Sha256,long TrainEnd,long ValidationEnd,long TestEnd);
public sealed class Dataset
{
 public Event[] Events{get;} public int[] Users{get;} public int[] Items{get;} public DataInfo Info{get;}
 public const long TrainEnd=1438387200000,ValidationEnd=1439596800000,TestEnd=1441065600000;
 public Dataset(string csv,bool full=true)
 {
  var lines=csv.Replace("\r\n","\n").Split('\n',StringSplitOptions.RemoveEmptyEntries);if(lines.Length<2||lines[0].TrimStart('\uFEFF')!="timestamp,visitorid,event,itemid,transactionid")throw new ArgumentException("Expected timestamp,visitorid,event,itemid,transactionid CSV columns.");
  var rows=new List<Event>();
  foreach(var line in lines.Skip(1))
  {
   var c=line.Split(',');if(c.Length!=5||!long.TryParse(c[0],NumberStyles.None,CultureInfo.InvariantCulture,out var t)||!int.TryParse(c[1],out var u)||!int.TryParse(c[3],out var i)||t<0||u<0||i<0||c[2] is not ("view" or "addtocart" or "transaction"))throw new ArgumentException("Invalid event row.");
   int? transaction=null;if(c[4].Length>0){if(!int.TryParse(c[4],out var tr)||tr<0)throw new ArgumentException("Invalid transaction ID.");transaction=tr;}
   if(c[2]=="transaction"&&transaction is null)throw new ArgumentException("Transaction event requires its ID.");
   rows.Add(new(t,u,c[2],i,transaction));
  }
  Events=rows.Distinct().OrderBy(e=>e.Timestamp).ThenBy(e=>e.User).ThenBy(e=>e.Item).ThenBy(e=>e.Action,StringComparer.Ordinal).ThenBy(e=>e.Transaction).ToArray();
  var train=Events.Where(e=>e.Timestamp<TrainEnd).ToArray();Users=train.Select(e=>e.User).Distinct().Order().ToArray();Items=train.Select(e=>e.Item).Distinct().Order().ToArray();
  if(full&&(Users.Length<10||Items.Length<10||Events.Length>50000))throw new ArgumentException("The educational dataset requires 10–800 training users, 10–500 items, at most50,000 rows.");
  if(Users.Length>800||Items.Length>500)throw new ArgumentException("Dataset exceeds the bounded educational catalogue.");
  Info=new(rows.Count,Events.Length,rows.Count-Events.Length,train.Length,Events.Count(e=>e.Timestamp>=TrainEnd&&e.Timestamp<ValidationEnd),Events.Count(e=>e.Timestamp>=ValidationEnd&&e.Timestamp<TestEnd),Users.Length,Items.Length,Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(csv))),TrainEnd,ValidationEnd,TestEnd);
 }
 public static string Read(string path){using var input=File.OpenRead(path);using var gzip=new GZipStream(input,CompressionMode.Decompress);using var reader=new StreamReader(gzip,Encoding.UTF8);return reader.ReadToEnd();}
 public static Dataset Load(string path)=>new(Read(path));
 public Matrix Matrix(long cutoff)=>new(Users,Items,Events.Where(e=>e.Timestamp<cutoff));
}
public sealed class Matrix
{
 public int[] Users{get;} public int[] Items{get;} public double[][] Values{get;} public double[] Popularity{get;} public Dictionary<int,int> UserIndex{get;} public Dictionary<int,int> ItemIndex{get;}
 public Matrix(int[] users,int[] items,IEnumerable<Event> events)
 {
  Users=users;Items=items;UserIndex=users.Select((id,i)=>(id,i)).ToDictionary(x=>x.id,x=>x.i);ItemIndex=items.Select((id,i)=>(id,i)).ToDictionary(x=>x.id,x=>x.i);Values=users.Select(_=>new double[items.Length]).ToArray();
  foreach(var e in events)if(UserIndex.TryGetValue(e.User,out var u)&&ItemIndex.TryGetValue(e.Item,out var i))Values[u][i]+=e.Weight;
  Popularity=new double[items.Length];for(var u=0;u<users.Length;u++)for(var i=0;i<items.Length;i++)if(Values[u][i]>0)Popularity[i]+=1; // Distinct training visitors, not raw events.
 }
 public double[] Profile(int user,IEnumerable<SessionEvent>? session=null)
 {
  var p=UserIndex.TryGetValue(user,out var u)?(double[])Values[u].Clone():new double[Items.Length];
  if(session is not null)foreach(var e in session){if(!ItemIndex.TryGetValue(e.ItemId,out var i)||e.Action is not("view" or "addtocart" or "transaction"))throw new ArgumentException("Unknown product or session action.");p[i]+=e.Action=="view"?1:e.Action=="addtocart"?3:5;}
  return p;
 }
}
public sealed record SessionEvent(int ItemId,string Action);
public sealed record Options(int Factors=12,int Iterations=10,double Alpha=20,int TopK=5,int Neighbors=15,int Seed=9)
{
 public void Validate(){if(Factors is <4 or >16||Iterations is <3 or >15||TopK is <1 or >10||Neighbors is <1 or >50||Seed is <0 or >1000000||!double.IsFinite(Alpha)||Alpha<1||Alpha>40)throw new ArgumentException("Parameters exceed the documented bounds.");}
}
