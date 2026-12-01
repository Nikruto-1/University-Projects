namespace RetailBehavior;
public static class Behavior
{
 public static object Analyze(Dataset data)
 {
  var events=data.Events.Where(e=>e.Timestamp<Dataset.ValidationEnd).ToArray();var matrix=data.Matrix(Dataset.ValidationEnd);var transitions=new Dictionary<(string,string),int>();int sessions=0;
  foreach(var g in events.GroupBy(e=>e.User))
  {
   Event? previous=null;foreach(var e in g.OrderBy(e=>e.Timestamp)){if(previous is null||e.Timestamp-previous.Timestamp>30*60*1000)sessions++;else{var key=(previous.Action,e.Action);transitions[key]=transitions.GetValueOrDefault(key)+1;}previous=e;}
  }
  var segments=events.GroupBy(e=>e.User).GroupBy(g=>g.Any(e=>e.Action=="transaction")?"buyers":g.Any(e=>e.Action=="addtocart")?"cart":"browsers").Select(g=>new{segment=g.Key,users=g.Count()}).ToArray();
  var popular=Enumerable.Range(0,matrix.Items.Length).OrderByDescending(i=>matrix.Popularity[i]).ThenBy(i=>matrix.Items[i]).Take(16).ToArray();var userIndices=Enumerable.Range(0,matrix.Users.Length).OrderByDescending(u=>matrix.Values[u].Count(v=>v>0)).ThenBy(u=>matrix.Users[u]).Take(12).ToArray();
  return new{cutoff=Dataset.ValidationEnd,events=events.Length,sessions,segments,actions=events.GroupBy(e=>e.Action).Select(g=>new{action=g.Key,count=g.Count(),users=g.Select(e=>e.User).Distinct().Count()}).ToArray(),daily=events.GroupBy(e=>DateTimeOffset.FromUnixTimeMilliseconds(e.Timestamp).UtcDateTime.ToString("yyyy-MM-dd")).OrderBy(g=>g.Key).Select(g=>new{date=g.Key,events=g.Count()}).ToArray(),transitions=transitions.Select(k=>new{from=k.Key.Item1,to=k.Key.Item2,count=k.Value}).OrderByDescending(e=>e.count).ToArray(),matrix=new{users=userIndices.Select(u=>matrix.Users[u]),items=popular.Select(i=>matrix.Items[i]),values=userIndices.Select(u=>popular.Select(i=>matrix.Values[u][i]))},note="Pre-August15 snapshot only; segments are descriptive groups, not conversion-rate estimates. Transitions only within30-minute sessions."};
 }
}
