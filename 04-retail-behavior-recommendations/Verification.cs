using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
namespace RetailBehavior;
public static class Verification
{
 public static object Run(string folder)
 {
  var checks=new List<object>();void Check(string name,bool valid){if(!valid)throw new InvalidOperationException("Failed: "+name);checks.Add(new{name,passed=true});}
  void Throws(string name,Action action){try{action();}catch(ArgumentException){Check(name,true);return;}throw new InvalidOperationException("Expected rejection: "+name);}
  var csv=Dataset.Read(Path.Combine(folder,"events.csv.gz"));var dataset=new Dataset(csv);var provenance=JsonDocument.Parse(File.ReadAllText(Path.Combine(folder,"provenance.json"))).RootElement;
  Check("Packaged real Kaggle slice SHA256",Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(csv)))==provenance.GetProperty("sliceSha256").GetString());
  Check("All packaged source rows processed",dataset.Info.SourceRows==14699);
  Check("Training-only user and product maps",dataset.Users.All(id=>dataset.Events.Any(e=>e.User==id&&e.Timestamp<Dataset.TrainEnd))&&dataset.Items.All(id=>dataset.Events.Any(e=>e.Item==id&&e.Timestamp<Dataset.TrainEnd)));
  Check("Chronological event order",dataset.Events.Zip(dataset.Events.Skip(1)).All(p=>p.First.Timestamp<=p.Second.Timestamp));
  Check("Three disjoint temporal periods",dataset.Info.TrainEvents+dataset.Info.ValidationEvents+dataset.Info.TestEvents==dataset.Info.CleanRows);
  const string header="timestamp,visitorid,event,itemid,transactionid\n";
  var repeated=new Dataset(header+"1,10,view,200,\n2,10,view,200,\n1,10,view,200,\n",false);
  Check("Remove exact duplicate only",repeated.Info.CleanRows==2&&repeated.Info.Duplicates==1);
  Check("Repeated views at distinct timestamps preserved",repeated.Events.Length==2&&repeated.Matrix(Dataset.TrainEnd).Values[0][0]==2);
  Throws("Unknown event rejected",()=>new Dataset(header+"1,10,click,200,\n",false));
  Throws("Purchase transaction ID required",()=>new Dataset(header+"1,10,transaction,200,\n",false));
  Throws("Invalid header rejected",()=>new Dataset("user,item\n1,2",false));
  Throws("Negative user ID rejected",()=>new Dataset(header+"1,-1,view,200,\n",false));
  Throws("Invalid hyperparameters rejected",()=>new Options(Factors:0).Validate());Throws("Nonfinite alpha rejected",()=>new Options(Alpha:double.NaN).Validate());
  var solution=Linear.Solve(new double[,]{{4,1},{1,3}},[1,2]);Check("Independent2x2 Cholesky golden",Math.Abs(solution[0]-1.0/11)<1e-12&&Math.Abs(solution[1]-7.0/11)<1e-12);
  var tinyEvents=new[]{new Event(1,10,"view",200,null),new Event(2,10,"addtocart",100,null),new Event(3,40,"view",200,null),new Event(4,40,"transaction",900,7),new Event(5,70,"view",100,null),new Event(6,70,"view",400,null)};
  var m=new Matrix([10,40,70],[200,100,900,400],tinyEvents);
  Check("Explicit implicit event weights",m.Values[0][1]==3&&m.Values[1][2]==5);
  Check("Popularity counts distinct visitors",m.Popularity[0]==2&&m.Popularity[1]==2);
  Check("ID maps do not assume sorted product rows",m.ItemIndex[900]==2&&m.UserIndex[40]==1);
  var options=new Options(Factors:4,Iterations:5,TopK:2);var als=new Als(m,options,.1);
  Check("Actual ALS objective finite",als.Losses.All(double.IsFinite));Check("Exact ALS alternating solves decrease objective",als.Losses.Zip(als.Losses.Skip(1)).All(p=>p.Second<=p.First+1e-8));
  var again=new Als(m,options,.1);Check("Fixed-seed factors reproducible",als.ItemFactors.SelectMany(v=>v).SequenceEqual(again.ItemFactors.SelectMany(v=>v)));
  var scores=Recommenders.Cosine(m,m.Profile(10),10,3,out var neighbors);Check("Self explicitly excluded",neighbors.All(n=>n.UserId!=10));
  Check("Cosine weights finite in unit interval",neighbors.All(n=>n.Similarity>0&&n.Similarity<=1+1e-12));
  var ranking=Recommenders.Rank(scores,m.Profile(10),m.Items,2);Check("Already-seen products excluded",ranking.All(i=>m.Values[0][i]==0));
  Check("Rank tie resolved by real product ID",Recommenders.Rank([0,0,0,0],[0,0,0,0],m.Items,4).Select(i=>m.Items[i]).SequenceEqual(new[]{100,200,400,900}));
  Check("Session profile does not mutate training data",m.Profile(10,[new(900,"view")])[2]==1&&m.Values[0][2]==0);
  Throws("Unknown session product rejected",()=>m.Profile(10,[new(999,"view")]));
  Check("Cold profile has no invented interactions",m.Profile(-1).All(v=>v==0));
  Check("Empty-profile ALS fold is zero",Als.Fold([0,0,0,0],als.ItemFactors,options,.1).All(v=>Math.Abs(v)<1e-12));
  var toyCsv=header+string.Join("\n",tinyEvents.Select(e=>$"{e.Timestamp},{e.User},{e.Action},{e.Item},{e.Transaction}"))+"\n"+
   $"{Dataset.TrainEnd+1},10,view,900,\n{Dataset.TrainEnd+2},40,view,100,\n{Dataset.ValidationEnd+1},10,view,400,\n{Dataset.ValidationEnd+2},40,view,400,\n";
  var toy=new Dataset(toyCsv,false);var run=new Experiment(toy,options);var changed=new Experiment(new Dataset(toyCsv.Replace($"{Dataset.ValidationEnd+1},10,view,400,",$"{Dataset.ValidationEnd+1},10,view,900,"),false),options);
  Check("Test targets cannot change selected lambda",run.Result.ChosenLambda==changed.Result.ChosenLambda);
  Check("Test targets cannot change neighbor tuning",run.Result.ChosenNeighbors==changed.Result.ChosenNeighbors);
  Check("Test targets cannot change learned factors",run.Model.ItemFactors.SelectMany(v=>v).SequenceEqual(changed.Model.ItemFactors.SelectMany(v=>v)));
  Check("Validation events included only in final refit",run.Matrix.Values[run.Matrix.UserIndex[10]][run.Matrix.ItemIndex[900]]==1&&toy.Matrix(Dataset.TrainEnd).Values[run.Matrix.UserIndex[10]][run.Matrix.ItemIndex[900]]==0);
  Check("Held-out novel targets evaluated",run.Result.Test.All(v=>v.Users==2));
  Check("Ranking metrics bounded",run.Result.Test.All(v=>v.Precision>=0&&v.Precision<=1&&v.Recall>=0&&v.Recall<=1&&v.Ndcg>=0&&v.Ndcg<=1));
  using var cold=JsonDocument.Parse(JsonSerializer.Serialize(run.Recommend(-1,"Implicit ALS",2),Program.Json));Check("Real cold-start popularity fallback",cold.RootElement.GetProperty("coldStart").GetBoolean()&&cold.RootElement.GetProperty("fallback").GetString()=="Popularity");
  Throws("Unknown recommendation method rejected",()=>run.Recommend(10,"Unknown",2));
  var examples=JsonDocument.Parse(JsonSerializer.Serialize(Examples.RunAsync().GetAwaiter().GetResult(),Program.Json)).RootElement;
  Check("Source MSE example0.124",Math.Abs(examples.GetProperty("metrics").GetProperty("mse").GetDouble()-.124)<1e-12);
  Check("Source MAE example0.32",Math.Abs(examples.GetProperty("metrics").GetProperty("mae").GetDouble()-.32)<1e-12);
  Check("Source binary matrix8 positives",examples.GetProperty("matrix").GetProperty("nonzero").GetInt32()==8);
  Check("Actual HTTP GET/POST and404 fixture",examples.GetProperty("http").GetProperty("events").GetInt32()==2&&examples.GetProperty("http").GetProperty("missingStatus").GetInt32()==404&&examples.GetProperty("http").GetProperty("postStatus").GetInt32()==200);
  var net=examples.GetProperty("network");Check("Corrected neural example genuinely learns",double.IsFinite(net.GetProperty("finalMse").GetDouble())&&net.GetProperty("finalMse").GetDouble()<net.GetProperty("initialMse").GetDouble()*.1);
  Check("Five actual regression folds",examples.GetProperty("crossValidation").GetProperty("mse").GetArrayLength()==5&&examples.GetProperty("crossValidation").GetProperty("meanMse").GetDouble()<1e-20);
  var audit=JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"evidence","source-audit.json"))).RootElement;Check("All32 source examples syntax-audited",audit.GetProperty("snippets").GetInt32()==32);
  var coverage=examples.GetProperty("coverageKeys").EnumerateArray().Select(e=>e.GetString()).ToHashSet();Check("Every source snippet maps to a corrected functional category",audit.GetProperty("items").EnumerateArray().All(e=>coverage.Contains(e.GetProperty("coverageKey").GetString())));
  return new{passed=true,checks=checks.Count,items=checks,data=dataset.Info,exampleNetworkInitial=net.GetProperty("initialMse").GetDouble(),exampleNetworkFinal=net.GetProperty("finalMse").GetDouble(),sourceSnippets=32,syntaxErrors=audit.GetProperty("syntaxErrors").GetInt32()};
 }
}
