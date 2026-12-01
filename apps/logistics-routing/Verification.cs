namespace LogisticsRouting;

public static class Verification
{
    public static object Run(string sql)
    {
        var checks=new List<object>();void Check(string name,bool valid){if(!valid)throw new InvalidOperationException("Verification failed: "+name);checks.Add(new{name,passed=true});}
        void Throws(string name,Action action){try{action();}catch(ArgumentException){Check(name,true);return;}throw new InvalidOperationException("Expected rejection: "+name);}
        var o=new Options(Repeats:1,Population:12,Iterations:12);var s=Database.Load(sql,o);var r=new Routing(s,o);
        Check("Actual SQL loads two warehouses and nine deliveries",s.Depots.Length==2&&s.Deliveries.Length==9);
        Check("Complete SQL distance matrix",s.Distances.Length==121);
        Check("SQL derived Euclidean distance",Math.Abs(r.Edge(-1,1).Km-Math.Sqrt(34))<1e-10);
        Check("Time uses 0.55 km per minute",Math.Abs(r.Edge(-1,1).Minutes-Math.Sqrt(34)/.55)<1e-10);
        var single=r.Route(0,[0]);var time=2*Math.Sqrt(34)/.55+6;var cost=4*Math.Sqrt(34)+.12*time+.02*3*Math.Sqrt(34)/.55+40;
        Check("Hand-computed single route cost and return",Math.Abs(single.Cost-cost)<1e-10&&Math.Abs(single.Duration-time)<1e-10);
        Check("Service included in route time",Math.Abs(single.Stops[0].Departure-single.Stops[0].Start-6)<1e-12);
        Check("Empty vehicle has zero fixed cost",r.Route(0,[]).Cost==0&&r.Route(0,[]).Feasible);
        var waiting=r.Route(1,[7]);Check("Early arrival waits until ready time",waiting.Stops[0].Waiting>0&&waiting.Stops[0].Start==40);
        var lateScenario=s with{Deliveries=s.Deliveries.Select(d=>d.Id==1?d with{Due=1}:d).ToArray()};Check("Time window violation is never presented as feasible",!new Routing(lateScenario,o).Route(0,[0]).Feasible);
        var low=new Routing(s with{Depots=s.Depots.Select(d=>d with{Capacity=1}).ToArray()},o);Check("Cargo capacity is hard",!low.Route(0,[0]).Feasible);
        var shift=new Routing(s with{Depots=s.Depots.Select(d=>d with{ShiftEnd=5}).ToArray()},o);Check("Warehouse return deadline is hard",!shift.Route(0,[0]).Feasible);
        Throws("Duplicate delivery permutation rejected",()=>r.Decode([0,0,2,3,4,5,6,7,8]));
        Throws("NaN configuration rejected",()=>new Options(Traffic:double.NaN).Validate());Throws("Unbounded record count rejected",()=>new Options(Deliveries:10).Validate());Throws("Incomplete matrix rejected",()=>Database.Validate(s with{Distances=s.Distances.Skip(1).ToArray()}));
        var exact=r.Exact();Check("Full exact reference is feasible",exact.Feasible&&exact.Plan!.Feasible);Check("Exact delivers every ID once",exact.Plan!.Routes.SelectMany(x=>x.Sequence).Order().SequenceEqual(Enumerable.Range(1,9)));
        Check("Exact costs equal component sum",Math.Abs(exact.Plan.Cost-exact.Plan.Routes.Sum(v=>v.Cost))<1e-10);
        var fourOptions=o with{Deliveries=4};var small=new Routing(Database.Load(sql,fourOptions),fourOptions);Plan? brute=null;var permutation=Enumerable.Range(0,4).ToArray();
        void Visit(int k){if(k==4){var p=small.Decode(permutation);if(brute is null||Plan.Better(p,brute))brute=p;return;}for(var i=k;i<4;i++){(permutation[k],permutation[i])=(permutation[i],permutation[k]);Visit(k+1);(permutation[k],permutation[i])=(permutation[i],permutation[k]);}}
        Visit(0);Check("Exact subset enumeration matches all four-customer permutations and splits",Math.Abs(small.Exact().Plan!.Cost-brute!.Cost)<1e-9);
        var impossibleOptions=o with{Capacity=5};var impossible=new Routing(Database.Load(sql,impossibleOptions),impossibleOptions);Check("Exact proves infeasibility when total cargo exceeds fleet capacity",!impossible.Exact().Feasible);
        Check("Random keys stable tie handling",Search.Keys([.8,.2,.2,.1]).SequenceEqual(new[]{3,1,2,0}));
        var random=new Random(9);Check("DE donors distinct and exclude target",Enumerable.Range(0,100).All(_=>{var d=Search.Donors(random,12,4);return d.Length==3&&d.Distinct().Count()==3&&!d.Contains(4);}));
        Check("Triangular membership peak and boundaries",Fuzzy.Triangle(.5,0,.5,1)==1&&Fuzzy.Triangle(0,0,.5,1)==0&&Fuzzy.Triangle(1,0,.5,1)==0);
        var easy=Fuzzy.Infer(0,0,0);var hard=Fuzzy.Infer(1,1,1);Check("Mamdani difficulty responds to adverse inputs",easy.Difficulty<25&&hard.Difficulty>75);
        Check("Centroid independently reconstructs aggregate",Math.Abs(hard.Difficulty-hard.Aggregated.Select((v,i)=>v*i*.5).Sum()/hard.Aggregated.Sum())<1e-12);
        Check("Fuzzy rules cover input grid without NaN",Enumerable.Range(0,11).All(a=>Enumerable.Range(0,11).All(b=>Enumerable.Range(0,11).All(c=>double.IsFinite(Fuzzy.Infer(a/10.0,b/10.0,c/10.0).Difficulty)))));
        foreach(var name in new[]{"ACO","DE","Fuzzy greedy"})
        {
            var a=Search.Run(name,r,9,exact,default);var b=Search.Run(name,r,9,exact,default);
            Check(name+" deterministic solution for a fixed seed",a.Plan.Cost==b.Plan.Cost&&a.Plan.Routes.SelectMany(x=>x.Sequence).SequenceEqual(b.Plan.Routes.SelectMany(x=>x.Sequence)));
            Check(name+" cannot outperform proven optimum",!a.Plan.Feasible||a.Plan.Cost>=exact.Plan.Cost-1e-8);
            Check(name+" visits all customers exactly once",a.Plan.Routes.SelectMany(x=>x.Sequence).Order().SequenceEqual(Enumerable.Range(1,9)));
            Check(name+" best-so-far history retains feasibility",a.History.Zip(a.History.Skip(1)).All(p=>!p.First.Feasible||p.Second.Feasible&&p.Second.Cost<=p.First.Cost+1e-10));
            if(name!="Fuzzy greedy")Check(name+" equal complete-candidate budget",a.Evaluations==o.Population*(o.Iterations+1));
        }
        var no=Search.Run("DE",impossible,9,impossible.Exact(),default);Check("Infeasible search has no invented optimality gap",!no.Plan.Feasible&&no.GapPercent is null);
        var db=Path.Combine(Path.GetTempPath(),"logistics-proof-"+Guid.NewGuid().ToString("N")+".duckdb");
        try{Database.Prepare(sql,db);var loaded=Database.Load(sql,o,db);Check("Persistent DuckDB round trip",loaded.Deliveries.SequenceEqual(s.Deliveries)&&loaded.Distances.SequenceEqual(s.Distances));Throws("Existing database never overwritten",()=>Database.Prepare(sql,db));}finally{if(File.Exists(db))File.Delete(db);}
        return new{passed=true,checks=checks.Count,items=checks,exactCost=exact.Plan.Cost,exactPrefixes=exact.Prefixes};
    }
}
