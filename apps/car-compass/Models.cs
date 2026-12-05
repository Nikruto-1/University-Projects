using System.Text.Json;
namespace CarCompass;

public sealed record Car {
    public string Id {get;init;}="";
    public string Brand {get;init;}="";
    public string Model {get;init;}="";
    public int Year {get;init;}
    public double Price {get;init;}
    public double MileageMiles {get;init;}
    public double MileageKm {get;init;}
    public string Transmission {get;init;}="";
    public string Fuel {get;init;}="";
    public double Tax {get;init;}
    public double Mpg {get;init;}
    public double LitresPer100Km {get;init;}
    public double EngineSize {get;init;}
    public double EstimatedPrice {get;init;}
    public int Cluster {get;init;}
    public string Split {get;init;}="";
    public string ValuationMode {get;init;}="";
}
public sealed record Weights(double Price=2,double Year=2,double Mileage=2,double Economy=2,double Engine=1,double Brand=1) {
    public double[] Values()=>[Price,Year,Mileage,Economy,Engine,Brand];
}
public sealed record Preferences {
    public double MinPrice {get;init;}=3000;
    public double MaxPrice {get;init;}=20000;
    public int MinYear {get;init;}=2012;
    public int MaxYear {get;init;}=2020;
    public int TargetYear {get;init;}=2018;
    public double MaxMileageKm {get;init;}=160000;
    public double TargetEngine {get;init;}=1.6;
    public string Fuel {get;init;}="";
    public string Transmission {get;init;}="";
    public string Brand {get;init;}="";
    public string PreferredBrand {get;init;}="";
    public string RequiredModel {get;init;}="";
    public string Method {get;init;}="hybrid";
    public int Limit {get;init;}=10;
    public Weights? Weights {get;init;}=new();
}
public sealed record ScorePart(string Key,double Value,double Weight,double Contribution);
public sealed record Recommendation(Car Car,double Score,double UtilityScore,double PreferenceScore,double ValueScore,double DiversityPenalty,ScorePart[] Components);
public sealed record RecommendationSet(int Eligible,Recommendation[] Items);
public sealed class PriceModel {
    public string Name {get;set;}="";
    public string Kind {get;set;}="forest";
    public double[] Coefficients {get;set;}=[];
    public double Intercept {get;set;}
    public double[] Mean {get;set;}=[];
    public double[] Scale {get;set;}=[];
    public string[][] Categories {get;set;}=[];
    public Tree[] Trees {get;set;}=[];
    public double[] ClusterMean {get;set;}=[];
    public double[] ClusterScale {get;set;}=[];
    public double[][] Centers {get;set;}=[];
    static string[] CategoryValues(Car c)=>[c.Brand,c.Model,c.Transmission,c.Fuel];
    public string[] UnknownCategories(Car c)=>CategoryValues(c).Where((v,i)=>!Categories[i].Contains(v,StringComparer.Ordinal)).ToArray();
    public double[] Transform(Car c) {
        double[] raw=[c.Year,c.MileageMiles,c.EngineSize,c.Mpg,c.Tax];
        var x=new double[5+Categories.Sum(a=>a.Length)];
        for(var i=0;i<5;i++)x[i]=(raw[i]-Mean[i])/Scale[i];
        var offset=5;var vals=CategoryValues(c);
        for(var i=0;i<Categories.Length;i++) {var j=Array.IndexOf(Categories[i],vals[i]);if(j>=0)x[offset+j]=1;offset+=Categories[i].Length;}
        return x;
    }
    public double Predict(Car c) {
        var x=Transform(c);var total=0d;
        if(Kind=="ridge")return Math.Exp(Intercept+x.Zip(Coefficients,(a,b)=>a*b).Sum())-1;
        foreach(var t in Trees) {
            var n=0;
            while(t.Left[n]!=-1) { // sklearn trees branch on float32 feature values.
                n=(float)x[t.Feature[n]]<=t.Threshold[n]?t.Left[n]:t.Right[n];
            }
            total+=t.Value[n];
        }
        return Math.Exp(total/Trees.Length)-1;
    }
    public double[] ClusterVector(Car c) {
        double[] raw=[c.Year,c.MileageMiles,c.EngineSize,c.Mpg];
        return raw.Select((v,i)=>(v-ClusterMean[i])/ClusterScale[i]).ToArray();
    }
}
public sealed class Tree {
    public int[] Left {get;set;}=[];
    public int[] Right {get;set;}=[];
    public int[] Feature {get;set;}=[];
    public double[] Threshold {get;set;}=[];
    public double[] Value {get;set;}=[];
}
public sealed class Catalog {
    public static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web);
    public Car[] Cars {get;}
    public Dictionary<string,Car> ById {get;}
    public Dictionary<string,string[]> ModelsByBrand {get;}
    public PriceModel Model {get;}
    public JsonElement Provenance {get;}
    readonly HashSet<string> brands,fuels,transmissions;
    public Catalog(IWebHostEnvironment env) : this(env.ContentRootPath) {}
    public Catalog(string root) {
        Cars=JsonSerializer.Deserialize<Car[]>(File.ReadAllText(Path.Combine(root,"data/catalog.json")),Json)!;
        Model=JsonSerializer.Deserialize<PriceModel>(File.ReadAllText(Path.Combine(root,"data/model.json")),Json)!;
        Provenance=JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(Path.Combine(root,"data/provenance.json")));
        ById=Cars.ToDictionary(c=>c.Id);brands=Cars.Select(c=>c.Brand).ToHashSet();fuels=Cars.Select(c=>c.Fuel).ToHashSet();transmissions=Cars.Select(c=>c.Transmission).ToHashSet();
        ModelsByBrand = Cars.GroupBy(c => c.Brand).ToDictionary(group => group.Key,
            group => group.Select(c => c.Model).Distinct().Order(StringComparer.OrdinalIgnoreCase).ToArray());
    }
    public static bool ValidFeatures(Car c)=>c.Year is >=1980 and <=2020 && c.Brand is {Length:>0 and <=40} && c.Model is {Length:>0 and <=80} && c.Transmission is "Manual" or "Automatic" or "Semi-Auto" && c.Fuel is "Petrol" or "Diesel" or "Hybrid" or "Electric" or "Other" && double.IsFinite(c.MileageMiles) && c.MileageMiles is >=0 and <=1000000 && double.IsFinite(c.EngineSize) && c.EngineSize is >=.1 and <=8 && double.IsFinite(c.Mpg) && c.Mpg is >=1 and <=500 && double.IsFinite(c.Tax) && c.Tax is >=0 and <=3000;
    public string? Validate(Preferences p) {
        if(!double.IsFinite(p.MinPrice)||!double.IsFinite(p.MaxPrice)||p.MinPrice<0||p.MaxPrice>300000||p.MinPrice>=p.MaxPrice)return "Invalid budget: 0 ≤ minimum < maximum ≤ 300000 GBP";
        if(p.MinYear is <1980 or >2020||p.MaxYear < p.MinYear||p.MaxYear > 2020||p.TargetYear is <1980 or >2020)return "Years must be between 1980 and 2020 and the minimum must not exceed the maximum";
        if(!double.IsFinite(p.MaxMileageKm)||p.MaxMileageKm<=0||p.MaxMileageKm>1609344)return "Invalid mileage limit";
        if(!double.IsFinite(p.TargetEngine)||p.TargetEngine<.1||p.TargetEngine>8)return "Invalid engine size";
        if(p.Method is not ("baseline" or "hybrid" or "diverse")||p.Limit is <1 or >30)return "Invalid method or result limit";
        if(p.Weights is null||p.Weights.Values().Any(v=>!double.IsFinite(v)||v<0||v>10)||p.Weights.Values().Sum()<=0)return "At least one weight must be positive (0–10)";
        if(p.Brand is null||p.RequiredModel is null||p.PreferredBrand is null||p.Fuel is null||p.Transmission is null)return "Categories cannot be null";
        if((p.Brand!=""&&!brands.Contains(p.Brand))||(p.PreferredBrand!=""&&!brands.Contains(p.PreferredBrand))||(p.Fuel!=""&&!fuels.Contains(p.Fuel))||(p.Transmission!=""&&!transmissions.Contains(p.Transmission)))return "Unknown category";
        if (p.RequiredModel != "" && !(p.Brand == ""
            ? ModelsByBrand.Values.Any(models => models.Contains(p.RequiredModel))
            : ModelsByBrand[p.Brand].Contains(p.RequiredModel))) return "Unknown model for the selected make";
        return null;
    }
    public bool Eligible(Car c,Preferences p)=>c.Price>=p.MinPrice&&c.Price<=p.MaxPrice&&c.Year>=p.MinYear&&c.Year<=p.MaxYear&&c.MileageKm<=p.MaxMileageKm&&(p.Brand==""||c.Brand==p.Brand)&&(p.RequiredModel==""||c.Model==p.RequiredModel)&&(p.Fuel==""||c.Fuel==p.Fuel)&&(p.Transmission==""||c.Transmission==p.Transmission);
    public Recommendation Score(Car c,Preferences p) {
        double Clip(double v)=>Math.Clamp(v,0,1);
        double[] values=[Clip(1-(c.Price-p.MinPrice)/(p.MaxPrice-p.MinPrice)),Clip(1-Math.Abs(c.Year-p.TargetYear)/20d),Clip(1-c.MileageKm/p.MaxMileageKm),Clip(1-c.LitresPer100Km/20d),Clip(1-Math.Abs(c.EngineSize-p.TargetEngine)/4d),p.PreferredBrand==""?.5:c.Brand==p.PreferredBrand?1:0];
        string[] names=["price","year","mileage","economy","engine","brand"];
        var weights=p.Weights!.Values();var sum=weights.Sum();
        var comp=values.Select((v,i)=>new ScorePart(names[i],v,weights[i]/sum,v*weights[i]/sum)).ToArray();
        var preference=comp.Sum(c=>c.Contribution);
        var value=Clip(.5+(c.EstimatedPrice-c.Price)/Math.Max(1,c.EstimatedPrice));
        var score=p.Method=="baseline"?preference:.85*preference+.15*value;
        return new(c,score,score,preference,value,0,comp);
    }
    public RecommendationSet Recommend(Preferences p) {
        var eligible=Cars.Where(c=>Eligible(c,p)).ToArray();
        var ranked=eligible.Select(c=>Score(c,p)).OrderByDescending(c=>c.Score).ThenBy(c=>c.Car.Id,StringComparer.Ordinal).ToArray();
        if(p.Method!="diverse")return new(eligible.Length,ranked.Take(p.Limit).ToArray());
        var pool=ranked.Take(2000).ToList();var selected=new List<Recommendation>();
        while(selected.Count<p.Limit&&pool.Count>0) {
            var next=pool.Select(c=> {
                var similarity=selected.Count==0?0:selected.Max(s=>Similarity(c.Car,s.Car));
                var penalty=.15*similarity;return c with {Score=.85*c.UtilityScore-penalty,DiversityPenalty=penalty};
            }).OrderByDescending(c=>c.Score).ThenBy(c=>c.Car.Id,StringComparer.Ordinal).First();
            selected.Add(next);pool.RemoveAll(c=>c.Car.Id==next.Car.Id);
        }
        return new(eligible.Length,selected.ToArray());
    }
    public static double Similarity(Car a,Car b)=>.50*(a.Brand==b.Brand&&a.Model==b.Model?1:0)+.30*(a.Cluster==b.Cluster?1:0)+.20*Math.Max(0,1-Math.Abs(a.Year-b.Year)/10d);
    public object[] Similar(Car c) {
        var x=Model.ClusterVector(c);
        return Cars.Where(a=>a.Id!=c.Id).Select(a=>new {car=a,distance=Model.ClusterVector(a).Zip(x,(u,v)=>(u-v)*(u-v)).Sum(),sameCluster=a.Cluster==c.Cluster}).OrderBy(a=>a.distance).ThenBy(a=>a.car.Id).Take(6).Cast<object>().ToArray();
    }
}
