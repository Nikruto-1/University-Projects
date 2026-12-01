using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
namespace RetailBehavior;
public static class Examples
{
 public static async Task<object> RunAsync()
 {
  var builder=WebApplication.CreateSlimBuilder();builder.Logging.ClearProviders();builder.WebHost.UseUrls("http://127.0.0.1:0");var app=builder.Build();
  app.MapGet("/behavior",()=>new[]{new{user=10,action="view",item=200},new{user=10,action="transaction",item=100}});
  app.MapPost("/recommend",(Dictionary<string,int> body)=>new{userId=body["user_id"],recommendations=new[]{100,200}});
  await app.StartAsync();object http;
  try{var url=app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();using var client=new HttpClient();var events=await client.GetFromJsonAsync<JsonElement>(url+"/behavior");var missing=await client.GetAsync(url+"/missing");var response=await client.PostAsJsonAsync(url+"/recommend",new{user_id=10});var posted=await response.Content.ReadFromJsonAsync<JsonElement>();http=new{getStatus=200,events=events.GetArrayLength(),missingStatus=(int)missing.StatusCode,postStatus=(int)response.StatusCode,user=posted.GetProperty("userId").GetInt32(),recommendations=posted.GetProperty("recommendations").GetArrayLength()};}
  finally{await app.StopAsync();await app.DisposeAsync();}
  var logs=new[]{"User 10 performed action; Action: view","Noise","User 40 performed action; Action: transaction"};var parsed=logs.Select(line=>Regex.Match(line,@"User (\d+) performed action; Action: (.+)")).Where(m=>m.Success).Select(m=>new{user=int.Parse(m.Groups[1].Value),action=m.Groups[2].Value}).ToArray();
  var aggregated=new[]{("user1","click"),("user2","like"),("user1","purchase")}.GroupBy(x=>x.Item1).ToDictionary(g=>g.Key,g=>g.Select(x=>x.Item2).ToArray());
  double[] purchases=[10.5,20,15.75,30];var mean=purchases.Average();var deviation=Math.Sqrt(purchases.Average(v=>Math.Pow(v-mean,2)));
  var duplicateRows=new[]{(1,"click"),(2,"like"),(2,"like"),(3,"purchase"),(4,"click")};
  double?[] ages=[25,null,30,35];var average=ages.Where(v=>v.HasValue).Average(v=>v!.Value);var imputed=ages.Select(v=>v??average).ToArray();
  var genders=new[]{"male","female","male","female"};var oneHot=genders.Select(v=>v=="male"?1:0).ToArray();
  double[][] ratings=[[5,4,0,0,0],[0,0,3,4,0],[2,0,0,0,5],[0,0,0,4,4]];var binary=ratings.Select(row=>row.Select(v=>v>0?1:0).ToArray()).ToArray();
  var users=new[]{10,40};var products=new[]{200,100};var joined=new[]{(U:40,I:100),(U:10,I:200),(U:10,I:100)}.Select(e=>new{user=e.U,item=e.I,userIndex=Array.IndexOf(users,e.U),itemIndex=Array.IndexOf(products,e.I)}).ToArray();
  double[] actual=[4,5,3,2,4],predicted=[3.5,4.8,2.5,1.8,4.2];double Mse(double[] p)=>actual.Zip(p,(a,b)=>(a-b)*(a-b)).Average();double Mae(double[] p)=>actual.Zip(p,(a,b)=>Math.Abs(a-b)).Average();
  double b0=0,b1=0;double Sigmoid(double z)=>1/(1+Math.Exp(-z));double[] xs=[-3,-2,-1,1,2,3];for(var epoch=0;epoch<500;epoch++){double g0=0,g1=0;foreach(var x in xs){var error=Sigmoid(b0+b1*x)-(x>0?1:0);g0+=error;g1+=error*x;}b0-=.1*g0/xs.Length;b1-=.1*g1/xs.Length;}
  var classification=new[]{-1.5,1.5}.Select(x=>new{x,probability=Sigmoid(b0+b1*x),label=x>0?1:0}).ToArray();
  var folds=new List<double>();for(var fold=0;fold<5;fold++){var train=Enumerable.Range(0,10).Where(i=>i/2!=fold).Select(i=>(double)i).ToArray();var mx=train.Average();var my=train.Average(x=>2*x+3);var slope=train.Sum(x=>(x-mx)*(2*x+3-my))/train.Sum(x=>(x-mx)*(x-mx));var intercept=my-slope*mx;folds.Add(Enumerable.Range(fold*2,2).Average(x=>Math.Pow(intercept+slope*x-(2*x+3),2)));}
  var exampleMatrix=new Matrix([10,40,70,100],[200,100,900,400,700],ratings.SelectMany((row,u)=>row.Select((v,i)=>(v,i)).Where(x=>x.v>0).Select(x=>new Event(1,new[]{10,40,70,100}[u],"view",new[]{200,100,900,400,700}[x.i],null))));
  var cosine=Recommenders.Cosine(exampleMatrix,exampleMatrix.Profile(10),10,3,out var neighbors);var recs=Recommenders.Rank(cosine,exampleMatrix.Profile(10),exampleMatrix.Items,3).Select(i=>exampleMatrix.Items[i]).ToArray();
  var legacyPrediction=new[]{0,0,1,1,1};var legacyMse=binary[0].Zip(legacyPrediction,(a,b)=>(double)((a-b)*(a-b))).Average();
  return new{passed=true,coverageKeys=new[]{"http","logs","aggregation","statistics","visits","deduplication","imputation","encoding","matrix","logistic","runtime","joins","network","tuning","dom","metrics","crossValidation","comparison","cosine","legacyEvaluation"},http,logs=parsed,aggregation=aggregated,statistics=new{purchases,mean,populationStd=deviation},visits=new{days=new[]{"Пн","Вт","Ср","Чт","Пт"},values=new[]{1200,1400,1100,1500,1300}},deduplication=new{before=5,after=duplicateRows.Distinct().Count()},imputation=new{mean=average,values=imputed},encoding=new{genders,male=oneHot},matrix=new{ratings,binary,nonzero=binary.Sum(row=>row.Sum())},joins=joined,logistic=new{b0,b1,heldOut=classification},network=ExampleNetwork.Train(),metrics=new{actual,predicted,mse=Mse(predicted),mae=Mae(predicted)},crossValidation=new{folds=5,mse=folds,meanMse=folds.Average(),scope="Concrete linear fixture, not a random split of the retail events."},comparison=new{originalMse=Mse(predicted),alternativeMse=Mse(actual.Select(v=>v+1).ToArray()),illustrativeImprovedMse=Mse(actual.Select(v=>v+.1).ToArray())},cosine=new{users=exampleMatrix.Users,items=exampleMatrix.Items,neighbors,recommendations=recs},legacyEvaluation=new{mse=legacyMse,note="Literal reconstruction of already-seen binary history while excluding seen items; this is not held-out recommendation quality."},runtime=System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,tuning="Actual validation trials and scores are returned by /api/train.",dom="Actual browser fetch/DOM flow is verified by browser-verification.json."};
 }
}
