using System.Text.Json;
namespace ImmuneProjection;
public static class Verification
{
    public static object Run(string root)
    {
        var checks=new List<object>();int passed=0;
        void Check(string name,Action test){test();passed++;checks.Add(new{name,passed=true});}
        void Require(bool value){if(!value)throw new InvalidOperationException("Verification failed.");}
        void Near(double a,double b,double tolerance=1e-8)=>Require(Math.Abs(a-b)<tolerance);
        Check("source data digests",()=>Data.VerifyFiles(root));var wine=Data.Wine(root);var(trainIds,testIds)=Data.WineSplit();
        Check("178 rows and 13 numeric features",()=>Require(wine.X.Length==178&&wine.X.All(x=>x.Length==13)));
        Check("124/54 disjoint fixed feature-only split",()=>Require(trainIds.Length==124&&testIds.Length==54&&!trainIds.Intersect(testIds).Any()&&trainIds.Concat(testIds).Distinct().Count()==178));
        Check("class is not an input feature",()=>{Near(wine.X[0][0],14.23);Require(wine.Labels[0]==1&&wine.Features.Length==13);});
        var scaler=Standardizer.Fit(trainIds.Select(i=>wine.X[i]).ToArray());var train=scaler.Transform(trainIds.Select(i=>wine.X[i]).ToArray());var test=scaler.Transform(testIds.Select(i=>wine.X[i]).ToArray());
        Check("train centering and population variance",()=>{for(int j=0;j<13;j++){Near(train.Average(x=>x[j]),0);Near(train.Average(x=>x[j]*x[j]),1);}});
        Check("constant feature scale is finite",()=>Near(Standardizer.Fit([[1d,2],[1d,4]]).Scale[0],1));
        var(values,vectors)=Linear.Eigen(new double[,]{{2,1},{1,2}});
        Check("symmetric eigensolver known values",()=>{Near(values[0],3);Near(values[1],1);});
        Check("eigenvectors orthonormal",()=>{Near(vectors[0].Zip(vectors[1],(a,b)=>a*b).Sum(),0);Near(vectors[0].Sum(x=>x*x),1);});
        var pca=Pca.Fit(train);var projected=pca.Transform(test);var quality=Linear.Quality(test,projected);using var reference=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"numeric-reference.json")));var expected=reference.RootElement;
        Check("fixed split matches independent NumPy preparation",()=>Require(expected.GetProperty("trainIds").EnumerateArray().Select(x=>x.GetInt32()).SequenceEqual(trainIds)));
        Check("PCA eigenvalue ratios match independent NumPy eigh",()=>{for(int j=0;j<13;j++)Near(pca.Ratios[j],expected.GetProperty("pcaRatios")[j].GetDouble());});
        Check("PCA holdout distances match independent NumPy projection",()=>{for(int i=0;i<8;i++)for(int j=0;j<8;j++)Near(Linear.Distance(projected[i],projected[j]),expected.GetProperty("firstEightTestDistances")[i][j].GetDouble());});
        Check("aligned stress matches independent NumPy",()=>Near(quality.Stress,expected.GetProperty("stress").GetDouble()));
        Check("trustworthiness matches independent NumPy ranks",()=>Near(quality.Trustworthiness,expected.GetProperty("trustworthiness").GetDouble()));
        Check("neighbour overlap matches independent NumPy ranks",()=>Near(quality.NeighborRecall,expected.GetProperty("neighborRecall").GetDouble()));
        Check("identical representation has perfect geometry",()=>{var q=Linear.Quality(test,test);Near(q.Stress,0);Near(q.Trustworthiness,1);Near(q.NeighborRecall,1);});
        Check("stress removes uniform projection scale",()=>Near(Linear.Quality(test,test.Select(x=>x.Select(v=>3*v).ToArray()).ToArray()).Stress,0));
        Check("metric rejects invalid neighbour count",()=>{try{Linear.Quality(test,projected,27);throw new InvalidOperationException();}catch(ArgumentException){};});
        var options=new Options();var immune=ImmuneModel.Fit(train,options,9);var again=ImmuneModel.Fit(train,options,9);
        Check("immune memory respects actual resource cap",()=>Require(immune.Cells.Length>=3&&immune.Cells.Length<=options.Memory));
        Check("pairwise suppression radius holds",()=>{for(int i=0;i<immune.Cells.Length;i++)for(int j=i+1;j<immune.Cells.Length;j++)Require(Linear.Distance(immune.Cells[i],immune.Cells[j])>=options.Suppression-1e-10);});
        Check("cloning and suppression genuinely execute",()=>Require(immune.History.Skip(1).All(e=>e.Clones==124*3*options.Clones)&&immune.History.Sum(e=>e.Suppressed)>0));
        Check("same seed reproduces immune memory",()=>Require(immune.Cells.Zip(again.Cells).All(p=>p.First.SequenceEqual(p.Second))));
        Check("different seed changes immune memory",()=>Require(!JsonSerializer.Serialize(immune.Cells).Equals(JsonSerializer.Serialize(ImmuneModel.Fit(train,options,10).Cells))));
        var mapping=new Sammon(immune.Cells,options.MappingSteps);var mapped=mapping.Transform(test);string frozen=JsonSerializer.Serialize(mapping.Coordinates);
        Check("Sammon optimizer decreases actual landmark loss",()=>Require(mapping.History[^1]<mapping.History[0]&&mapping.History.Zip(mapping.History.Skip(1),(a,b)=>b<=a+1e-12).All(x=>x)));
        Check("held-out projection finite and two-dimensional",()=>Require(mapped.Length==54&&mapped.All(row=>row.Length==2&&row.All(double.IsFinite))));
        Check("query transformation does not refit landmarks",()=>{_=mapping.Transform(test.Reverse().ToArray());Require(frozen==JsonSerializer.Serialize(mapping.Coordinates));});
        Check("query transform independent of other test rows",()=>Require(mapping.Transform(test[0]).SequenceEqual(mapping.Transform([test[0]])[0])));
        Check("landmark identity has exact embedded coordinate",()=>Require(mapping.Transform(immune.Cells[0]).SequenceEqual(mapping.Coordinates[0])));
        var result=Experiments.Compare(wine,options with{Repeats=1});
        Check("both methods produce all display coordinates with heldout metrics",()=>Require(result.Methods.Length==2&&result.Methods.All(m=>m.Runs[0].Coordinates.Length==178&&m.Runs[0].Quality.EvaluatedPoints==54)));
        var poisoned=wine with{X=wine.X.Select((row,i)=>testIds.Contains(i)?row.Select(v=>v+50).ToArray():row.ToArray()).ToArray()};var poisonedResult=Experiments.Compare(poisoned,options with{Repeats=1});
        Check("test statistic poisoning cannot change scaler or immune fit",()=>{Require(result.TrainMean.SequenceEqual(poisonedResult.TrainMean)&&result.TrainScale.SequenceEqual(poisonedResult.TrainScale));Require(JsonSerializer.Serialize(result.Methods[1].Runs[0].Prototypes)==JsonSerializer.Serialize(poisonedResult.Methods[1].Runs[0].Prototypes));});
        Check("invalid settings rejected",()=>{try{(options with{Mutation=double.NaN}).Validate();throw new InvalidOperationException();}catch(ArgumentException){};});
        var transactions=Data.Transactions(root);var(et,ev)=Data.ExampleSplit(root);
        Check("source fraud data counts and stratified split",()=>Require(transactions.X.Length==1000&&transactions.Labels.Count(x=>x==1)==200&&et.Length==700&&ev.Length==300&&!et.Intersect(ev).Any()&&ev.Count(i=>transactions.Labels[i]==1)==60));
        var metrics=HandoutExample.Metrics("test",[0,0,1,1],[0,1,0,1],[.1,.4,.35,.8]);
        Check("confusion counts and derived metrics",()=>{Require(metrics.Confusion==new Confusion(1,1,1,1));Near(metrics.Accuracy,.5);Near(metrics.F1,.5);});
        Check("ROC uses continuous scores and tie groups",()=>{Near(metrics.Auc,.75);Near(HandoutExample.Metrics("ties",[0,1],[0,0],[.5,.5]).Auc,.5);});
        Check("zero-positive predictions retain zero recall",()=>Near(HandoutExample.Metrics("all-normal",[0,1],[0,0],[.1,.2]).Recall,0));
        var example=JsonSerializer.SerializeToElement(HandoutExample.Run(root),Program.Json);
        Check("three source algorithms really execute on 300 test rows",()=>Require(example.GetProperty("results").GetArrayLength()==3&&example.GetProperty("results").EnumerateArray().All(r=>r.GetProperty("predictions").GetArrayLength()==300)));
        Check("default example scaler is train-only",()=>Require(example.GetProperty("protocol").GetString()!.StartsWith("train-only")));
        return new{passed,failed=0,checks,pcaReference=quality,immuneCells=immune.Cells.Length,initialSammonStress=mapping.History[0],finalSammonStress=mapping.History[^1],scope="Real C# aiNet/Sammon/PCA, independent NumPy PCA/metric oracle, no test-data fit, fixed-source three-algorithm example."};
    }
}
