namespace Pathway;
public sealed record Options(int Seed=9){public void Validate(){if(Seed is <0 or >1000000)throw new ArgumentException("Seed must be0–1000000.");}}
public sealed record Prediction(string UserId,string ItemId,double Actual,double Raw,double Clipped);
public sealed record Metrics(string Method,int Count,double Mse,double Rmse,double Mae,double ClippedMse,double ClippedRmse,double ClippedMae,Prediction[] Predictions);
public sealed record Trial(double Lambda,double TrainMse,double ValidationMse,double ValidationMae,double CoefficientNorm);
public sealed record BlendTrial(double LearnedWeight,double ValidationMse);
public sealed record ExperimentResult(Options Options,string DataFingerprint,int Users,int Items,int Categories,int Observations,Partition Split,Trial[] Trials,BlendTrial[] BlendTrials,double ChosenLambda,double ChosenLearnedWeight,RidgeModel Model,Metrics[] Test,double FinalTrainingMse,int UnseenTrainingItems,string Scope);
public sealed record Contribution(string Category,double Feature,double Coefficient,double ContributionValue);
public sealed record Recommendation(string ItemId,int Rank,double Score,double RawScore,double Intercept,Contribution[] Contributions);
public sealed record RecommendationResult(string ProfileId,string Method,int CandidateCount,string[] ExcludedIds,Recommendation[] Recommendations);
public sealed class Experiment
{
 public static readonly string[] Methods=["Global mean","Content baseline","Ridge regression","Validated blend"];
 public Dataset Dataset{get;}public ExperimentResult Result{get;} public double TrainingMean{get;}
 public Experiment(Dataset data,Options? options=null)
 {
  Dataset=data;options??=new();options.Validate();var split=data.Split(options.Seed);var trials=new List<Trial>();
  foreach(var lambda in new[]{.001,.01,.1,1}){var model=RidgeModel.Fit(data,split.Train,lambda);var train=Evaluate("train",split.Train,r=>model.Predict(data.Features(r.UserId,r.ItemId)));var val=Evaluate("validation",split.Validation,r=>model.Predict(data.Features(r.UserId,r.ItemId)));trials.Add(new(lambda,train.Mse,val.Mse,val.Mae,model.Coefficients.Skip(1).Sum(v=>v*v)));}
  var chosen=trials.OrderBy(t=>t.ValidationMse).ThenBy(t=>t.Lambda).First().Lambda;var validationModel=RidgeModel.Fit(data,split.Train,chosen);
  var blendTrials=new[]{0.0,.25,.5,.75,1}.Select(weight=>new BlendTrial(weight,Evaluate("blend",split.Validation,r=>weight*validationModel.Predict(data.Features(r.UserId,r.ItemId))+(1-weight)*data.Content(r.UserId,r.ItemId)).Mse)).ToArray();var blend=blendTrials.OrderBy(t=>t.ValidationMse).ThenBy(t=>t.LearnedWeight).First().LearnedWeight;
  var finalRows=split.Train.Concat(split.Validation).ToArray();var final=RidgeModel.Fit(data,finalRows,chosen);TrainingMean=finalRows.Average(r=>r.Value);
  double Score(string method,Rating r)=>method switch{"Global mean"=>TrainingMean,"Content baseline"=>data.Content(r.UserId,r.ItemId),"Ridge regression"=>final.Predict(data.Features(r.UserId,r.ItemId)),_=>blend*final.Predict(data.Features(r.UserId,r.ItemId))+(1-blend)*data.Content(r.UserId,r.ItemId)};
  Result=new(options,data.Fingerprint,7,13,6,data.Ratings.Length,split,trials.ToArray(),blendTrials,chosen,blend,final,Methods.Select(m=>Evaluate(m,split.Test,r=>Score(m,r))).ToArray(),Evaluate("train+validation",finalRows,r=>final.Predict(data.Features(r.UserId,r.ItemId))).Mse,data.Data.Resources.Count(i=>!finalRows.Any(r=>r.ItemId==i.Id)),"Author-designed project data from work01;7 held-out ratings, not real learner outcomes. Split is seeded per-profile, not chronological. Null ratings remain unknown.");
 }
 public static Metrics Evaluate(string name,Rating[] rows,Func<Rating,double> predict)
 {
  if(rows.Length==0)throw new ArgumentException("Evaluation needs held-out observations.");var points=rows.Select(r=>{var v=predict(r);if(!double.IsFinite(v))throw new ArgumentException("Prediction must be finite.");return new Prediction(r.UserId,r.ItemId,r.Value,v,Math.Clamp(v,1,5));}).ToArray();var mse=points.Average(p=>Math.Pow(p.Raw-p.Actual,2));var clipped=points.Average(p=>Math.Pow(p.Clipped-p.Actual,2));return new(name,rows.Length,mse,Math.Sqrt(mse),points.Average(p=>Math.Abs(p.Raw-p.Actual)),clipped,Math.Sqrt(clipped),points.Average(p=>Math.Abs(p.Clipped-p.Actual)),points);
 }
 public RecommendationResult Recommend(string profile,string method="Ridge regression",int topK=3,double[]? preferences=null,string[]? excluded=null)
 {
  if(!Methods.Contains(method)||topK is <1 or >13)throw new ArgumentException("Choose a known method and TopK1–13.");
  _=Dataset.Features(profile,Dataset.Data.Resources[0].Id,preferences);excluded??=[];
  if(excluded.Length>13||excluded.Distinct(StringComparer.Ordinal).Count()!=excluded.Length||excluded.Any(id=>!Dataset.Data.Resources.Any(i=>i.Id==id)))throw new ArgumentException("Excluded IDs must be unique known resources.");
  var seen=Result.Split.Train.Concat(Result.Split.Validation).Where(r=>r.UserId==profile).Select(r=>r.ItemId).Concat(excluded).ToHashSet(StringComparer.Ordinal);
  var candidates=Dataset.Data.Resources.Where(i=>!seen.Contains(i.Id)).Select(i=>{
   var x=Dataset.Features(profile,i.Id,preferences);var beta=method switch{"Global mean"=>new[]{TrainingMean,0,0,0,0,0,0},"Content baseline"=>new[]{1.0,4,4,4,4,4,4},"Ridge regression"=>Result.Model.Coefficients,_=>Result.Model.Coefficients.Select((b,j)=>Result.ChosenLearnedWeight*b+(1-Result.ChosenLearnedWeight)*(j==0?1:4)).ToArray()};
   var contributions=Dataset.Data.Categories.Select((c,j)=>new Contribution(c.Id,x[j+1],beta[j+1],x[j+1]*beta[j+1])).ToArray();var raw=beta[0]+contributions.Sum(c=>c.ContributionValue);return new Recommendation(i.Id,0,Math.Clamp(raw,1,5),raw,beta[0],contributions);
  }).OrderByDescending(x=>x.RawScore).ThenBy(x=>x.ItemId,StringComparer.Ordinal).ToArray();
  return new(profile,method,candidates.Length,seen.Order(StringComparer.Ordinal).ToArray(),candidates.Take(topK).Select((r,i)=>r with{Rank=i+1}).ToArray());
 }
}
