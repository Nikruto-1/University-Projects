namespace TradeVisualAnalytics;
public static class Verification
{
    public static object Run(TradeEngine engine)
    {
        var checks=new List<object>();int passed=0;
        void Check(string name,bool ok){checks.Add(new{name,passed=ok});if(!ok)throw new InvalidDataException("Verification failed: "+name);passed++;}
        double Sum(TreeNode node)=>node.Value??(node.Children?.Sum(Sum)??0);
        bool Close(double a,double b)=>Math.Abs(a-b)<=Math.Max(0.01,Math.Abs(a)*1e-10);
        var d=engine.Data;var all=engine.Analyze(new());
        Check("More than 10000 real country-year records",d.Observations.Length>10000);
        Check("Unique country-year keys",d.Observations.Select(x=>(x.Country,x.Year)).Distinct().Count()==d.Observations.Length);
        Check("No aggregate regions in country metadata",d.Countries.All(x=>x.RegionId!="NA"));
        Check("More than 10000 non-null scalar observations",d.Observations.Sum(x=>(x.TradePct.HasValue?1:0)+(x.ExportUsd.HasValue?1:0)+(x.ImportUsd.HasValue?1:0))>10000);
        Check("Percentages above 100 retained",d.Observations.Any(x=>x.TradePct>100));
        Check("Null observations are retained as missing",d.Observations.Any(x=>x.TradePct is null||x.ExportUsd is null||x.ImportUsd is null));
        Check("Bilateral observations are unique",d.Flows.Select(x=>(x.Reporter,x.Partner,x.Year)).Distinct().Count()==d.Flows.Length);
        Check("No world/region/self trade flow",d.Flows.All(x=>x.Reporter!=x.Partner&&d.Countries.Any(c=>c.Id==x.Reporter)&&d.Countries.Any(c=>c.Id==x.Partner)));
        Check("Positive finite monetary weights",d.Flows.All(x=>double.IsFinite(x.Usd)&&x.Usd>0));
        Check("Sorted comparable percentages",all.Comparison.Zip(all.Comparison.Skip(1)).All(x=>x.First.Value>=x.Second.Value));
        Check("Sunburst leaves conserve merchandise totals",Close(Sum(all.Sunburst),all.ExportsUsd+all.ImportsUsd));
        Check("Sankey aggregation conserves bilateral weights",Close(all.Links.Sum(x=>x.Value),all.FlowUsd));
        Check("Sankey links refer to known side-specific nodes",all.Links.All(x=>all.Nodes.Any(n=>n.Id==x.Source&&n.Side=="exporter")&&all.Nodes.Any(n=>n.Id==x.Target&&n.Side=="destination")));
        Check("Graph bounded to 18 nodes",all.Nodes.Length<=18);
        foreach(string group in new[]{"HIC","UMC","LMC","LIC"})
        {
            var subset=engine.Analyze(new(2023,[group]));
            Check(group+" filter applies to all WDI countries",subset.AllCountries.All(x=>x.Income==group));
            Check(group+" flow count uses reporter classification",subset.FlowRecords==d.Flows.Count(x=>x.Year==2023&&d.Countries.Single(c=>c.Id==x.Reporter).IncomeId==group));
        }
        var empty=engine.Analyze(new(2023,[]));Check("Empty selection has no charts or values",empty.Comparison.Length==0&&empty.Links.Length==0&&Sum(empty.Sunburst)==0);
        bool rejected=false;try{engine.Analyze(new(2023,["bad"]));}catch(ArgumentException){rejected=true;}Check("Invalid group rejected",rejected);
        var historic=engine.Analyze(new(1960));Check("No fabricated historical bilateral flows",historic.FlowRecords==0&&historic.Links.Length==0);
        return new{passed,failed=0,checks,actual=new{countryYears=d.Observations.Length,tradePct=d.Observations.Count(x=>x.TradePct.HasValue),bilateral=d.Flows.Length,reporters=all.ReportingEconomies,all.FlowUsd,all.ExportsUsd,all.ImportsUsd}};
    }
}
