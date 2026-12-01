using System.Text.Json;
namespace Pathway;
public static class Verification
{
 public static object Run(string path)
 {
  var checks=new List<object>();void Check(string name,bool value){checks.Add(new{name,passed=value});if(!value)throw new InvalidOperationException(name);}bool Throws(Action action){try{action();return false;}catch(ArgumentException){return true;}}
  bool Near(double a,double b,double e=1e-9)=>Math.Abs(a-b)<e;
  var d=Dataset.Load(path);var x=new Experiment(d);var s=x.Result.Split;
  Check("Original concept:7 profiles,6 categories,13 learning blocks",d.Data.Profiles.Length==7&&d.Data.Categories.Length==6&&d.Data.Resources.Length==13);
  Check("Only33 observed explicit ratings, missing values stay unknown",d.Ratings.Length==33&&d.Data.Ratings.Sum(r=>r.Count(v=>v is null))==58);
  Check("CSV round trip preserves complete observed values",new Dataset(d.Data,d.Csv).Fingerprint==d.Fingerprint);
  Check("Fractional labels retain full precision in model cache fingerprints",new Dataset(d.Data,d.Csv.Replace(",5\n",",4.1234567890123\n")).Fingerprint!=new Dataset(d.Data,d.Csv.Replace(",5\n",",4.1234567890124\n")).Fingerprint);
  Check("CSV rejects unknown identifiers",Throws(()=>new Dataset(d.Data,d.Csv.Replace("beginner,","stranger,"))));
  Check("CSV rejects ratings outside1–5",Throws(()=>new Dataset(d.Data,d.Csv.Replace(",5\n",",0\n"))));
  Check("CSV rejects duplicate pairs",Throws(()=>new Dataset(d.Data,d.Csv+d.Csv.Split('\n')[1]+"\n")));
  Check("CSV rejects incomplete profile splits",Throws(()=>new Dataset(d.Data,string.Join('\n',d.Csv.Split('\n').Where(l=>!l.StartsWith("beginner,"))))));
  Check("Split sizes19 train,7 validation,7 test",s.Train.Length==19&&s.Validation.Length==7&&s.Test.Length==7);
  Check("Train/validation/test pairs are disjoint",s.Train.Concat(s.Validation).Concat(s.Test).Select(r=>(r.UserId,r.ItemId)).Distinct().Count()==33);
  Check("Every profile has independent validation and test ratings",d.Data.Profiles.All(p=>s.Validation.Count(r=>r.UserId==p.Id)==1&&s.Test.Count(r=>r.UserId==p.Id)==1));
  Check("Seeded split independent of input row order",JsonSerializer.Serialize(d.Split(9))==JsonSerializer.Serialize(new Dataset(d.Data,"user_id,item_id,rating\n"+string.Join('\n',d.Ratings.Reverse().Select(r=>$"{r.UserId},{r.ItemId},{r.Value}"))).Split(9)));
  Check("Different seed changes held-out pairs",JsonSerializer.Serialize(d.Split(9))!=JsonSerializer.Serialize(d.Split(10)));
  Check("Content feature identity matches first-project formula",d.Ratings.All(r=>Near(d.Content(r.UserId,r.ItemId),d.Features(r.UserId,r.ItemId).Skip(1).Sum()*4+1)));
  var a=new double[,]{{4,1},{1,3}};var solved=RidgeModel.Solve(a,[1,2]);Check("Cholesky matches manual2×2 solution",Near(solved[0],1.0/11)&&Near(solved[1],7.0/11));
  Check("Non-positive-definite system is rejected",Throws(()=>RidgeModel.Solve(new double[,]{{0}},[1])));
  Check("Validation chooses best raw MSE, no test selection",x.Result.ChosenLambda==x.Result.Trials.OrderBy(t=>t.ValidationMse).ThenBy(t=>t.Lambda).First().Lambda);
  Check("Blend weight uses validation only",x.Result.ChosenLearnedWeight==x.Result.BlendTrials.OrderBy(t=>t.ValidationMse).ThenBy(t=>t.LearnedWeight).First().LearnedWeight);
  var final=s.Train.Concat(s.Validation).ToArray();Check("Final model refits train plus validation26 rows",x.Result.Model.TrainingRows==26);
  var b=x.Result.Model.Coefficients;var grad=new double[7];foreach(var r in final){var f=d.Features(r.UserId,r.ItemId);var err=x.Result.Model.Predict(f)-r.Value;for(int j=0;j<7;j++)grad[j]+=f[j]*err/final.Length;}for(int j=1;j<7;j++)grad[j]+=x.Result.ChosenLambda*b[j];Check("All7 final normal equations hold",grad.Max(Math.Abs)<1e-10);
  Check("Regularisation shrinks non-intercept coefficient norm",x.Result.Trials.Zip(x.Result.Trials.Skip(1),(p,q)=>p.CoefficientNorm+1e-9>=q.CoefficientNorm).All(v=>v));
  var testIds=s.Test.Select(r=>(r.UserId,r.ItemId)).ToHashSet();var changed=new Dataset(d.Data,"user_id,item_id,rating\n"+string.Join('\n',d.Ratings.Select(r=>$"{r.UserId},{r.ItemId},{(testIds.Contains((r.UserId,r.ItemId))?6-r.Value:r.Value)}")));var y=new Experiment(changed);
  Check("Changing all test labels leaves selected parameters unchanged",y.Result.ChosenLambda==x.Result.ChosenLambda&&y.Result.ChosenLearnedWeight==x.Result.ChosenLearnedWeight);
  Check("Changing all test labels leaves trained coefficients unchanged",y.Result.Model.Coefficients.SequenceEqual(x.Result.Model.Coefficients));
  var hand=Experiment.Evaluate("manual",[new("a","b",2),new("a","c",4)],r=>r.ItemId=="b"?0:5);Check("Manual raw MSE2.5/MAE1.5 and clipped MSE1",Near(hand.Mse,2.5)&&Near(hand.Mae,1.5)&&Near(hand.ClippedMse,1));
  Check("Four models evaluated on the same7 frozen ratings",x.Result.Test.Length==4&&x.Result.Test.All(m=>m.Count==7&&m.Predictions.Select(p=>(p.UserId,p.ItemId,p.Actual)).SequenceEqual(x.Result.Test[0].Predictions.Select(p=>(p.UserId,p.ItemId,p.Actual)))));
  var restored=JsonSerializer.Deserialize<RidgeModel>(JsonSerializer.Serialize(x.Result.Model,Dataset.Json),Dataset.Json)!;Check("Saved JSON model reproduces actual predictions",d.Ratings.All(r=>Near(restored.Predict(d.Features(r.UserId,r.ItemId)),x.Result.Model.Predict(d.Features(r.UserId,r.ItemId)))));
  var rec=x.Recommend("beginner",topK:13);Check("Previously rated training and validation items excluded",rec.Recommendations.All(r=>!final.Any(p=>p.UserId=="beginner"&&p.ItemId==r.ItemId)));
  Check("Each recommendation has an exact additive explanation",rec.Recommendations.All(r=>Near(r.RawScore,r.Intercept+r.Contributions.Sum(c=>c.ContributionValue))));
  Check("Scores clip to1–5 but raw scores remain available",rec.Recommendations.All(r=>Near(r.Score,Math.Clamp(r.RawScore,1,5))));
  var ties=x.Recommend("custom","Global mean",13,[3,3,3,3,3,3]);Check("Equal scores ordered by stable resource ID",ties.Recommendations.Select(r=>r.ItemId).SequenceEqual(d.Data.Resources.Select(r=>r.Id).Order(StringComparer.Ordinal)));
  Check("New preference-only profile works without fabricated ratings",x.Recommend("custom",preferences:[5,1,1,1,1,1]).CandidateCount==13);
  Check("Invalid interest vector is rejected",Throws(()=>x.Recommend("custom",preferences:[0,1,1,1,1,1])));
  Check("Unknown exclusion and duplicate exclusions rejected",Throws(()=>x.Recommend("beginner",excluded:["missing"]))&&Throws(()=>x.Recommend("beginner",excluded:["aspnet-apis","aspnet-apis"])));
  Check("Unsupported method and TopK rejected",Throws(()=>x.Recommend("beginner","missing"))&&Throws(()=>x.Recommend("beginner",topK:14)));
  Check("Out-of-range split seed rejected",Throws(()=>new Experiment(d,new(-1))));
  Check("First-project six roadmap tracks preserve valid prerequisites",d.Data.RoadmapTracks.Length==6&&d.Data.RoadmapNodes.All(n=>n.PrerequisiteIds.All(p=>d.Data.RoadmapNodes.Any(m=>m.Id==p))));
  Check("Every resource track links to an original roadmap",d.Data.Resources.All(r=>r.TrackId is null||d.Data.RoadmapTracks.Any(t=>t.Id==r.TrackId)));
  return new{passed=true,checks=checks.Count,items=checks};
 }
}
