namespace TradeVisualAnalytics;

public sealed class TradeEngine
{
    public Snapshot Data {get;}
    readonly Dictionary<string,Country> countries;
    public TradeEngine(Snapshot data){Data=data;countries=data.Countries.ToDictionary(c=>c.Id);}
    public object Metadata()=>new{Data.FetchedAt,countries=Data.Countries,years=Data.Observations.Select(x=>x.Year).Distinct().Order().ToArray(),sankeyYears=Data.Flows.Select(x=>x.Year).Distinct().Order().ToArray(),
      records=new{countryYears=Data.Observations.Length,tradePct=Data.Observations.Count(x=>x.TradePct.HasValue),exports=Data.Observations.Count(x=>x.ExportUsd.HasValue),imports=Data.Observations.Count(x=>x.ImportUsd.HasValue),bilateralFlows=Data.Flows.Length},Data.RequestedReporters,Data.AvailabilityGaps,Data.Downloads};
    public Analysis Analyze(Query query)
    {
        if(query.Year<1960||query.Year>2023)throw new ArgumentException("Year must be between 1960 and 2023.");
        if(query.Top<3||query.Top>25)throw new ArgumentException("Top must be between 3 and 25.");
        var groups=query.IncomeGroups??new[]{"HIC","UMC","LMC","LIC","INX"};
        if(groups.Except(new[]{"HIC","UMC","LMC","LIC","INX"}).Any())throw new ArgumentException("Unknown income group.");
        var allowed=Data.Countries.Where(c=>groups.Contains(c.IncomeId)).Select(c=>c.Id).ToHashSet();
        var slice=Data.Observations.Where(x=>x.Year==query.Year&&allowed.Contains(x.Country)).ToArray();
        var comparison=slice.Where(x=>x.TradePct.HasValue).OrderByDescending(x=>x.TradePct).ThenBy(x=>x.Country)
          .Select(x=>new Comparison(x.Country,countries[x.Country].Name,countries[x.Country].RegionId,countries[x.Country].IncomeId,x.TradePct!.Value)).ToArray();
        var root=new TreeNode("world","Merchandise turnover",Children:slice.Where(x=>x.ExportUsd.HasValue||x.ImportUsd.HasValue).GroupBy(x=>countries[x.Country].RegionId).OrderBy(g=>g.Key)
          .Select(g=>new TreeNode(g.Key,countries[g.First().Country].Region,Children:g.OrderBy(x=>x.Country).Select(x=>new TreeNode(x.Country,countries[x.Country].Name,Children:new[]{
             x.ExportUsd is {} ex?new TreeNode(x.Country+"-exports","Exports",ex):null,
             x.ImportUsd is {} im?new TreeNode(x.Country+"-imports","Imports",im):null}.OfType<TreeNode>().ToArray())).ToArray())).ToArray());
        // The income filter applies to REPORTERS only: destinations remain all valid partner economies.
        var flows=Data.Flows.Where(x=>x.Year==query.Year&&allowed.Contains(x.Reporter)).ToArray();
        var topReporters=flows.GroupBy(x=>x.Reporter).OrderByDescending(g=>g.Sum(x=>x.Usd)).ThenBy(g=>g.Key).Take(8).Select(g=>g.Key).ToHashSet();
        var topPartners=flows.GroupBy(x=>x.Partner).OrderByDescending(g=>g.Sum(x=>x.Usd)).ThenBy(g=>g.Key).Take(8).Select(g=>g.Key).ToHashSet();
        var links=flows.GroupBy(x=>(Source:topReporters.Contains(x.Reporter)?"from-"+x.Reporter:"from-other",Target:topPartners.Contains(x.Partner)?"to-"+x.Partner:"to-other"))
          .Select(g=>new SankeyLink(g.Key.Source,g.Key.Target,g.Sum(x=>x.Usd))).OrderBy(x=>x.Source).ThenBy(x=>x.Target).ToArray();
        var nodes=links.SelectMany(x=>new[]{x.Source,x.Target}).Distinct().Order().Select(id=>new SankeyNode(id,id.EndsWith("other")?"Other economies":countries[id[(id.IndexOf('-')+1)..]].Name,id.StartsWith("from-")?"exporter":"destination")).ToArray();
        return new(query.Year,groups,slice.Length,allowed.Count,comparison,comparison.Take(query.Top).ToArray(),root,nodes,links,flows.Length,flows.Select(x=>x.Reporter).Distinct().Count(),flows.Sum(x=>x.Usd),
          slice.Where(x=>x.ExportUsd.HasValue).Sum(x=>x.ExportUsd!.Value),slice.Where(x=>x.ImportUsd.HasValue).Sum(x=>x.ImportUsd!.Value),
          allowed.Count-comparison.Length,allowed.Count-slice.Count(x=>x.ExportUsd.HasValue),allowed.Count-slice.Count(x=>x.ImportUsd.HasValue));
    }
}
public sealed record Comparison(string Id,string Name,string Region,string Income,double Value);
public sealed record Analysis(int Year,string[] IncomeGroups,int CountryYears,int EligibleEconomies,Comparison[] AllCountries,Comparison[] Comparison,TreeNode Sunburst,SankeyNode[] Nodes,SankeyLink[] Links,int FlowRecords,int ReportingEconomies,double FlowUsd,double ExportsUsd,double ImportsUsd,int MissingTradePct,int MissingExports,int MissingImports);
