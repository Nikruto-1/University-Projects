using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
namespace Pathway;
public sealed record Localized(string En,string Uk);
public sealed record Category(string Id,Localized Name);
public sealed record Profile(string Id,Localized Name,Localized Description);
public sealed record Resource(string Id,Localized Title,Localized Description,double[] Weights,int PositiveVotes,int TotalVotes,string? TrackId);
public sealed record RoadmapNode(string Id,string? TrackId,Localized Title,Localized Description,string[] PrerequisiteIds,string Url,string Kind);
public sealed record RoadmapTrack(string Id,Localized Title,Localized Description,string[] NodeIds);
public sealed record ProjectData(Category[] Categories,Profile[] Profiles,int[][] Preferences,Resource[] Resources,int?[][] Ratings,RoadmapNode[] RoadmapNodes,RoadmapTrack[] RoadmapTracks,string[] FoundationIds);
public sealed record Rating(string UserId,string ItemId,double Value);
public sealed record Partition(Rating[] Train,Rating[] Validation,Rating[] Test);
public sealed class Dataset
{
 public static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web){WriteIndented=true};
 public ProjectData Data{get;} public Rating[] Ratings{get;} public string Csv{get;} public string Fingerprint{get;}
 public Dataset(ProjectData data,string? csv=null)
 {
  Data=data;
  if(data.Categories.Length!=6||data.Profiles.Length!=7||data.Resources.Length!=13||data.Preferences.Length!=7||data.Preferences.Any(p=>p.Length!=6||p.Any(v=>v is <1 or >5))||data.Resources.Any(r=>r.Weights.Length!=6||r.Weights.Any(w=>!double.IsFinite(w)||w<0)||r.Weights.Sum()<=0))throw new ArgumentException("The original project schema must be7 profiles,6 categories and13 resources.");
  if(csv is null){Ratings=data.Ratings.SelectMany((row,u)=>row.Select((r,i)=>(r,i)).Where(x=>x.r.HasValue).Select(x=>new Rating(data.Profiles[u].Id,data.Resources[x.i].Id,x.r!.Value))).ToArray();}
  else
  {
   if(csv.Length>20000)throw new ArgumentException("CSV is limited to20KB.");var lines=csv.Replace("\r","").Trim().Split('\n');
   if(lines.Length<2||lines[0].Trim()!="user_id,item_id,rating")throw new ArgumentException("CSV columns: user_id,item_id,rating.");
   Ratings=lines.Skip(1).Select(line=>{var c=line.Trim().Split(',');if(c.Length!=3||!double.TryParse(c[2],NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var value))throw new ArgumentException("Each CSV row needs a user_id,item_id and numeric rating.");return new Rating(c[0].Trim(),c[1].Trim(),value);}).ToArray();
  }
  if(Ratings.Length>91||Ratings.Any(r=>!data.Profiles.Any(p=>p.Id==r.UserId)||!data.Resources.Any(i=>i.Id==r.ItemId)||!double.IsFinite(r.Value)||r.Value is <1 or >5))throw new ArgumentException("Use known user/item IDs and ratings1–5, at most91 pairs.");
  if(Ratings.Select(r=>(r.UserId,r.ItemId)).Distinct().Count()!=Ratings.Length)throw new ArgumentException("Each user/item pair must be unique.");
  if(data.Profiles.Any(u=>Ratings.Count(r=>r.UserId==u.Id)<3))throw new ArgumentException("Every one of the7 profiles needs at least3 ratings for separate train/validation/test.");
  Ratings=Ratings.OrderBy(r=>r.UserId,StringComparer.Ordinal).ThenBy(r=>r.ItemId,StringComparer.Ordinal).ToArray();
  Csv="user_id,item_id,rating\n"+string.Join('\n',Ratings.Select(r=>$"{r.UserId},{r.ItemId},{r.Value.ToString("R",CultureInfo.InvariantCulture)}"))+"\n";
  Fingerprint=Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(Csv)));
 }
 public static Dataset Load(string path,string? csv=null)=>new(JsonSerializer.Deserialize<ProjectData>(File.ReadAllText(path),Json)??throw new ArgumentException("Missing project data."),csv);
 public Partition Split(int seed)
 {
  if(seed is <0 or >1000000)throw new ArgumentException("Seed must be0–1000000.");var train=new List<Rating>();var validation=new List<Rating>();var test=new List<Rating>();
  foreach(var user in Data.Profiles){var ordered=Ratings.Where(r=>r.UserId==user.Id).OrderBy(r=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(FormattableString.Invariant($"{seed}|{r.UserId}|{r.ItemId}")))),StringComparer.Ordinal).ToArray();test.Add(ordered[0]);validation.Add(ordered[1]);train.AddRange(ordered.Skip(2));}
  return new(train.ToArray(),validation.ToArray(),test.ToArray());
 }
 public double[] Preferences(string user)=>Data.Preferences[Array.FindIndex(Data.Profiles,p=>p.Id==user)].Select(x=>(double)x).ToArray();
 public double[] Features(string user,string item,double[]? preferences=null)
 {
  var u=Array.FindIndex(Data.Profiles,p=>p.Id==user);var resource=Data.Resources.FirstOrDefault(r=>r.Id==item)??throw new ArgumentException("Unknown resource.");
  if(u<0&&user!="custom")throw new ArgumentException("Unknown profile.");var p=preferences??(u>=0?Preferences(user):throw new ArgumentException("Custom profile needs6 interests."));
  if(p.Length!=6||p.Any(v=>!double.IsFinite(v)||v is <1 or >5))throw new ArgumentException("Interests must be6 finite numbers from1 to5.");
  return new[]{1.0}.Concat(p.Select((v,i)=>(v-1)/4*resource.Weights[i]/resource.Weights.Sum())).ToArray();
 }
 public double Content(string user,string item,double[]? p=null)=>1+4*Features(user,item,p).Skip(1).Sum();
}
