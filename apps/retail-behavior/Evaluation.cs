using System.Diagnostics;
namespace RetailBehavior;
public sealed record UserMetric(int UserId,int Targets,int Hits,int Returned,double Precision,double Recall,double Ndcg,double Mse,double Mae,int[] Recommended,int[] Relevant);
public sealed record Metrics(string Method,int Users,int ColdUsers,int ColdItems,int RepeatedTargets,double Precision,double Recall,double Ndcg,double HitRate,double BinaryMse,double BinaryMae,UserMetric[] PerUser);
public sealed record Trial(string Method,int? Neighbors,double? Lambda,double ValidationNdcg,double ValidationRecall,double Milliseconds,double[] Losses);
public sealed record TrainingResult(Options Options,DataInfo Data,Trial[] Trials,double ChosenLambda,int ChosenNeighbors,Metrics[] Test,double Milliseconds,double[] Losses,int TrainUsers,int TrainItems,int TrainInteractions,double[][] UserFactors,double[][] ItemFactors);
public sealed class Experiment
{
 public Dataset Data{get;} public Options Options{get;} public Matrix Matrix{get;} public Als Model{get;} public TrainingResult Result{get;}
 public Experiment(Dataset data,Options options,CancellationToken token=default)
 {
  options.Validate();Data=data;Options=options;var watch=Stopwatch.StartNew();var train=data.Matrix(Dataset.TrainEnd);var trials=new List<Trial>();
  foreach(var lambda in new[]{.1,1.0})
  {
   var sw=Stopwatch.StartNew();var model=new Als(train,options,lambda,token);sw.Stop();var metrics=Evaluate(data,train,model,"Implicit ALS",options,Dataset.TrainEnd,Dataset.ValidationEnd,options.Neighbors);
   trials.Add(new("Implicit ALS",null,lambda,metrics.Ndcg,metrics.Recall,sw.Elapsed.TotalMilliseconds,model.Losses));
  }
  foreach(var neighbors in new[]{5,15,30}){var sw=Stopwatch.StartNew();var metrics=Evaluate(data,train,null,"User cosine",options,Dataset.TrainEnd,Dataset.ValidationEnd,neighbors);sw.Stop();trials.Add(new("User cosine",neighbors,null,metrics.Ndcg,metrics.Recall,sw.Elapsed.TotalMilliseconds,[]));}
  var chosen=trials.Where(t=>t.Method=="Implicit ALS").OrderByDescending(t=>t.ValidationNdcg).ThenByDescending(t=>t.ValidationRecall).ThenBy(t=>t.Lambda).First();
  var chosenNeighbors=trials.Where(t=>t.Method=="User cosine").OrderByDescending(t=>t.ValidationNdcg).ThenByDescending(t=>t.ValidationRecall).ThenBy(t=>t.Neighbors).First().Neighbors!.Value;
  Matrix=data.Matrix(Dataset.ValidationEnd);Model=new Als(Matrix,options,chosen.Lambda!.Value,token);
  var test=new[]{"Popularity","User cosine","Implicit ALS"}.Select(method=>Evaluate(data,Matrix,Model,method,options,Dataset.ValidationEnd,Dataset.TestEnd,chosenNeighbors)).ToArray();watch.Stop();
  Result=new(options,data.Info,trials.ToArray(),chosen.Lambda.Value,chosenNeighbors,test,watch.Elapsed.TotalMilliseconds,Model.Losses,Matrix.Users.Length,Matrix.Items.Length,Matrix.Values.Sum(row=>row.Count(w=>w>0)),Model.UserFactors,Model.ItemFactors);
 }
 public static Metrics Evaluate(Dataset data,Matrix matrix,Als? model,string method,Options options,long from,long until,int neighbors)
 {
  var rows=data.Events.Where(e=>e.Timestamp>=from&&e.Timestamp<until).ToArray();var coldUsers=rows.Where(e=>!matrix.UserIndex.ContainsKey(e.User)).Select(e=>e.User).Distinct().Count();var coldItems=0;var repeated=0;var users=new List<UserMetric>();
  foreach(var group in rows.Where(e=>matrix.UserIndex.ContainsKey(e.User)).GroupBy(e=>e.User).OrderBy(g=>g.Key))
  {
   var user=matrix.UserIndex[group.Key];var profile=matrix.Values[user];var targets=new HashSet<int>();
   foreach(var id in group.Select(e=>e.Item).Distinct()){if(!matrix.ItemIndex.TryGetValue(id,out var i)){coldItems++;continue;}if(profile[i]>0){repeated++;continue;}targets.Add(i);}
   if(targets.Count==0)continue;
   var scores=method=="Popularity"?Recommenders.Popular(matrix):method=="User cosine"?Recommenders.Cosine(matrix,profile,group.Key,neighbors,out _):model!.UserScores(user);
   var ranking=Recommenders.Rank(scores,profile,matrix.Items,options.TopK);var hit=ranking.Count(targets.Contains);double dcg=0;for(var p=0;p<ranking.Length;p++)if(targets.Contains(ranking[p]))dcg+=1/Math.Log2(p+2);var ideal=Enumerable.Range(0,Math.Min(options.TopK,targets.Count)).Sum(p=>1/Math.Log2(p+2));
   var candidates=Enumerable.Range(0,matrix.Items.Length).Where(i=>profile[i]==0).ToArray();double mse=0,mae=0;foreach(var i in candidates){var e=(targets.Contains(i)?1:0)-Math.Clamp(scores[i],0,1);mse+=e*e;mae+=Math.Abs(e);}
   users.Add(new(group.Key,targets.Count,hit,ranking.Length,hit/(double)options.TopK,hit/(double)targets.Count,ideal>0?dcg/ideal:0,mse/candidates.Length,mae/candidates.Length,ranking.Select(i=>matrix.Items[i]).ToArray(),targets.Select(i=>matrix.Items[i]).Order().ToArray()));
  }
  double Mean(Func<UserMetric,double> f)=>users.Count==0?0:users.Average(f);
  return new(method,users.Count,coldUsers,coldItems,repeated,Mean(v=>v.Precision),Mean(v=>v.Recall),Mean(v=>v.Ndcg),users.Count==0?0:users.Count(v=>v.Hits>0)/(double)users.Count,Mean(v=>v.Mse),Mean(v=>v.Mae),users.ToArray());
 }
 public object Recommend(int user,string method,int k,SessionEvent[]? session=null)
 {
  if(k is <1 or >10||session is {Length:>100})throw new ArgumentException("Choose 1–10 products and at most100 session events.");
  if(method is not("Popularity" or "User cosine" or "Implicit ALS"))throw new ArgumentException("Unknown recommendation method.");
  var profile=Matrix.Profile(user,session);var cold=profile.All(v=>v==0);Neighbor[] neighbors=[];var scores=cold||method=="Popularity"?Recommenders.Popular(Matrix):method=="User cosine"?Recommenders.Cosine(Matrix,profile,user,Result.ChosenNeighbors,out neighbors):session is {Length:>0}||!Matrix.UserIndex.ContainsKey(user)?Model.Scores(profile):Model.UserScores(Matrix.UserIndex[user]);
  var ranked=Recommenders.Rank(scores,profile,Matrix.Items,k);return new{userId=user,method,coldStart=cold,fallback=cold?"Popularity":null,seenProducts=profile.Count(v=>v>0),sessionEvents=session?.Length??0,neighbors,recommendations=ranked.Select((i,rank)=>new{rank=rank+1,itemId=Matrix.Items[i],score=scores[i],trainingVisitors=Matrix.Popularity[i],explanation=cold?"No historical signals: distinct-visitor popularity.":method=="Implicit ALS"?"Learned implicit factors; score is not a probability or product rating.":method=="User cosine"?"Weighted support from similar training visitors.":"Distinct visitors in the training snapshot."}).ToArray()};
 }
}
