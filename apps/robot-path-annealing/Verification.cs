using System.Text.Json;
namespace RobotPathAnnealing;
public static class Verification
{
    public static object Run()
    {
        var checks=new List<object>();int passed=0;
        void Check(string name,Action test){test();checks.Add(new{name,passed=true});passed++;}
        void Require(bool value){if(!value)throw new InvalidOperationException("Verification failed.");}
        void Near(double a,double b,double tolerance=1e-9)=>Require(Math.Abs(a-b)<=tolerance);
        var box=new Obstacle("test",new(1,1,1),new(2,2,2));var defaults=new Options();
        Check("segment crossing despite both endpoints outside",()=>Require(Geometry.Intersects(new(0,1.5,1.5),new(3,1.5,1.5),box)));
        Check("parallel non-crossing segment",()=>Require(!Geometry.Intersects(new(0,3,1.5),new(3,3,1.5),box)));
        Check("face contact is collision",()=>Require(Geometry.Intersects(new(0,1,1),new(3,1,1),box)));
        Check("zero-length point inside",()=>Require(Geometry.Intersects(new(1.5,1.5,1.5),new(1.5,1.5,1.5),box)));
        Check("zero-length point outside distance",()=>Near(Geometry.SegmentDistance(new(3,3,3),new(3,3,3),box),Math.Sqrt(3)));
        Check("minimum clearance attained inside segment",()=>Near(Geometry.SegmentDistance(new(0,3,1.5),new(3,3,1.5),box),1));
        Check("diagonal corner clearance",()=>Near(Geometry.SegmentDistance(new(0,0,3),new(3,3,3),box),1));
        Check("inflated obstacle catches robot volume",()=>Require(!Geometry.Intersects(new(.8,0,1.5),new(.8,3,1.5),box)&&Geometry.Intersects(new(.8,0,1.5),new(.8,3,1.5),box.Inflate(.25))));
        Check("exact segment distance against independent dense point samples",()=>
        {
            var random=new RandomSource(99);
            for(int k=0;k<30;k++)
            {
                var a=new V3(random.Next()*4,random.Next()*4,random.Next()*4);var b=new V3(random.Next()*4,random.Next()*4,random.Next()*4);double sample=double.PositiveInfinity;
                for(int i=0;i<=10000;i++){var p=a+(b-a)*(i/10000d);double sum=0;for(int axis=0;axis<3;axis++){double gap=Math.Max(0,Math.Max(1-p.At(axis),p.At(axis)-2));sum+=gap*gap;}sample=Math.Min(sample,Math.Sqrt(sum));}
                double exact=Geometry.SegmentDistance(a,b,box);Require(exact<=sample+1e-9&&sample-exact<.001);
            }
        });
        Check("fixed initial corridor safe across permitted robot sizes",()=>{foreach(double r in new[]{.1,.25,.5})Require(Geometry.Evaluate(World.Initial(),defaults with{Radius=r}).Feasible);});
        Check("straight route actually collides",()=>Require(Geometry.Evaluate([World.Start,World.Goal],defaults).Collisions>0));
        Check("out-of-bounds route rejected",()=>Require(!Geometry.Evaluate([World.Start,new(-1,0,0),World.Goal],defaults).Feasible));
        Check("positive proximity penalty before contact",()=>{var fit=Geometry.Evaluate([new(1,1,6),new(9,1,6)],defaults);Require(fit.Feasible&&fit.Proximity>0);});
        Check("Metropolis probability",()=>{Near(Search.Probability(2,4),Math.Exp(-.5));Near(Search.Probability(-1,4),1);Near(Search.Probability(1,0),0);});
        Check("invalid numerical options rejected",()=>{try{(defaults with{Cooling=double.NaN}).Validate();throw new InvalidOperationException();}catch(ArgumentException){};});
        Check("invalid budget rejected",()=>{try{(defaults with{Budget=0}).Validate();throw new InvalidOperationException();}catch(ArgumentException){};});
        var results=new List<object>();
        foreach(string algorithm in new[]{"SA","GA"})
        {
            var run=Search.Solve(algorithm,defaults,9);var repeat=Search.Solve(algorithm,defaults,9);
            Check(algorithm+" exact evaluation budget",()=>Require(run.Evaluations==defaults.Budget));
            Check(algorithm+" returned route geometrically safe",()=>{Require(Geometry.Evaluate(run.Route,defaults).Feasible);Near(Geometry.Evaluate(run.Route,defaults).Score,run.Fitness.Score);});
            Check(algorithm+" fixed endpoints and dimensional bounds",()=>Require(run.Route[0]==World.Start&&run.Route[^1]==World.Goal&&run.Fitness.InBounds));
            Check(algorithm+" best score non-increasing",()=>{for(int i=1;i<run.History.Length;i++)Require(run.History[i].BestScore<=run.History[i-1].BestScore+1e-10);});
            Check(algorithm+" repeated seed retains every route coordinate",()=>Require(run.Route.SequenceEqual(repeat.Route)&&run.Fitness==repeat.Fitness));
            Check(algorithm+" seed affects actual search",()=>Require(!run.Route.SequenceEqual(Search.Solve(algorithm,defaults,10).Route)));
            Check(algorithm+" improves constructive corridor",()=>Require(run.Fitness.Score<Geometry.Evaluate(World.Initial(),defaults).Score));
            Check(algorithm+" convergence metric uses objective evaluations",()=>Require(run.EvaluationsToWithinOnePercent>=1&&run.EvaluationsToWithinOnePercent<=run.LastImprovement));
            results.Add(new{algorithm,run.Fitness,run.AcceptedWorse,run.UnsafeCandidates});
        }
        var grid=Geometry.GridReference(.25);
        Check("grid reference route safe including diagonal edges",()=>Require(Geometry.Evaluate(grid.Route,defaults).Feasible));
        Check("reference length independently recomputed",()=>Near(grid.Length,grid.Route.Zip(grid.Route.Skip(1),(a,b)=>(a-b).Norm).Sum()));
        Check("lower bound does not exceed feasible routes",()=>Require(grid.Length>=(World.Goal-World.Start).Norm));
        Check("sample standard deviation",()=>Near(Search.Sd(new[]{1d,2d,3d}),1));
        var example=JsonSerializer.SerializeToElement(HandoutExample.Run(),Program.Json);
        Check("ten NumPy seed42 city coordinates retained",()=>Near(HandoutExample.Cities[0].X,37.454011884736246));
        Check("Held-Karp optimum matches independent known ten-city tour length",()=>Near(HandoutExample.Exact(),290.30677377778757,1e-8));
        foreach(string name in new[]{"classic","adaptive"})
        {
            var e=example.GetProperty(name);var route=e.GetProperty("route").EnumerateArray().Select(x=>x.GetInt32()).ToArray();
            Check("TSP "+name+" tour is a full permutation and closed length",()=>{Require(route.Order().SequenceEqual(Enumerable.Range(0,10)));Near(e.GetProperty("length").GetDouble(),HandoutExample.Length(route));Require(e.GetProperty("length").GetDouble()>=HandoutExample.Exact()-1e-8);});
        }
        Check("handout adaptive code really executes extra cooling",()=>Require(example.GetProperty("adaptive").GetProperty("extraHalvings").GetInt32()>0));
        return new{passed,failed=0,checks,results,gridLength=grid.Length,tspExact=HandoutExample.Exact(),scope="Geometry, real SA/GA runs and source-example reproduction. No claim of global continuous optimality."};
    }
}
