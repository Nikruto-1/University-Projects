using System.Globalization;
using System.Text.Json;
namespace CarCompass;

public static class Verifier {
    public static void Run(Catalog catalog,string root) {
        var checks=new List<string>();
        void Check(string name,bool value){if(!value)throw new InvalidOperationException(name);checks.Add(name);}
        void Near(string name,double actual,double expected,double tolerance=1e-8)=>Check(name,Math.Abs(actual-expected)<=tolerance);
        var cars=catalog.Cars;
        Check("Unique catalogue identifiers",cars.Select(c=>c.Id).Distinct().Count()==cars.Length);
        Check("Every vehicle meets declared feature rules",cars.All(Catalog.ValidFeatures));
        Check("Positive finite prices and estimates",cars.All(c=>double.IsFinite(c.Price)&&c.Price>0&&double.IsFinite(c.EstimatedPrice)&&c.EstimatedPrice>0));
        Check("Mileage units converted correctly",cars.All(c=>Math.Abs(c.MileageMiles*1.609344-c.MileageKm)<=.500001));
        Check("Imperial MPG conversion",cars.All(c=>Math.Abs(282.480936/c.Mpg-c.LitresPer100Km)<=.000501));
        Check("Valid learned clusters",cars.All(c=>c.Cluster>=0&&c.Cluster<catalog.Model.Centers.Length));
        string Group(Car c)=>$"{c.Brand}|{c.Model}|{c.Year}|{c.EngineSize:R}|{c.Transmission}|{c.Fuel}";
        var groups=cars.GroupBy(Group).ToArray();
        Check("No configuration group crosses dataset partitions",groups.All(g=>g.Select(c=>c.Split).Distinct().Count()==1));
        Check("Three nonempty partitions",new[]{"train","validation","test"}.All(s=>cars.Any(c=>c.Split==s)));
        var train=cars.Where(c=>c.Split=="train").ToArray();
        Func<Car,double>[] raw=[c=>c.Year,c=>c.MileageMiles,c=>c.EngineSize,c=>c.Mpg,c=>c.Tax];
        for(var i=0;i<5;i++)Near($"Scaler mean fits train only: feature {i}",catalog.Model.Mean[i],train.Average(raw[i]),1e-6);
        Func<Car,string>[] cats=[c=>c.Brand,c=>c.Model,c=>c.Transmission,c=>c.Fuel];
        for(var i=0;i<4;i++)Check($"Category dictionary fits train only: feature {i}",catalog.Model.Categories[i].ToHashSet().SetEquals(train.Select(cats[i])));
        var references=JsonSerializer.Deserialize<Reference[]>(File.ReadAllText(Path.Combine(root,"results/reference-predictions.json")),Catalog.Json)!;
        foreach(var reference in references)Near("C# prediction agrees with Python "+reference.Car.Id,catalog.Model.Predict(reference.Car),reference.Prediction,1e-6);
        var experiment=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"results/experiment.json"))).RootElement;
        var lines=File.ReadAllLines(Path.Combine(root,"results/test-predictions.csv"));var headers=lines[0].Split(',');var values=lines.Skip(1).Select(l=>l.Split(',')).ToArray();
        var y=values.Select(v=>double.Parse(v[1],CultureInfo.InvariantCulture)).ToArray();
        Check("Predictions cover the complete test partition",values.Length==cars.Count(c=>c.Split=="test")&&values.Select(v=>v[0]).ToHashSet().SetEquals(cars.Where(c=>c.Split=="test").Select(c=>c.Id)));
        Check("Test labels match catalogue",values.All(v=>Math.Abs(catalog.ById[v[0]].Price-double.Parse(v[1],CultureInfo.InvariantCulture))<1e-8));
        var avg=y.Average();var total=y.Sum(v=>(v-avg)*(v-avg));
        foreach(var model in experiment.GetProperty("priceModels").EnumerateArray()) {
            var name=model.GetProperty("name").GetString()!;var col=Array.IndexOf(headers,name);Check("Predictions exist: "+name,col>=2);
            var predicted=values.Select(v=>double.Parse(v[col],CultureInfo.InvariantCulture)).ToArray();var squared=y.Select((v,i)=>(v-predicted[i])*(v-predicted[i])).Sum();var report=model.GetProperty("test");
            Near("Independent MAE: "+name,y.Select((v,i)=>Math.Abs(v-predicted[i])).Average(),report.GetProperty("mae").GetDouble(),1e-6);
            Near("Independent RMSE: "+name,Math.Sqrt(squared/y.Length),report.GetProperty("rmse").GetDouble(),1e-6);
            Near("Independent R2: "+name,1-squared/total,report.GetProperty("r2").GetDouble(),1e-8);
        }
        var best=experiment.GetProperty("priceModels").EnumerateArray().Where(m=>m.GetProperty("name").GetString()!="Median").MinBy(m=>m.GetProperty("validation").GetProperty("mae").GetDouble());
        Check("Deployment selected by validation MAE",best.GetProperty("name").GetString()==catalog.Model.Name);
        var controlled=cars[0] with {Price=7500};var onlyPrice=new Preferences {MinPrice=5000,MaxPrice=10000,Method="baseline",Weights=new(1,0,0,0,0,0)};
        Near("Known budget utility: midpoint",catalog.Score(controlled,onlyPrice).Score,.5);
        Near("Known budget utility: lower boundary",catalog.Score(controlled with {Price=5000},onlyPrice).Score,1);
        Near("Known budget utility: upper boundary",catalog.Score(controlled with {Price=10000},onlyPrice).Score,0);
        Check("All-zero weights rejected",catalog.Validate(new Preferences {Weights=new(0,0,0,0,0,0)})!=null);
        Check("Reversed budget rejected",catalog.Validate(new Preferences {MinPrice=20000,MaxPrice=10000})!=null);
        Check("Unknown categories rejected",catalog.Validate(new Preferences {Brand="<script>"})!=null);
        Check("Unknown method rejected",catalog.Validate(new Preferences {Method="unknown"})!=null);
        Check("Non-finite preference rejected",catalog.Validate(new Preferences {MaxPrice=double.NaN})!=null);
        Check("Null weights rejected",catalog.Validate(new Preferences {Weights=null})!=null);
        Check("Null category rejected",catalog.Validate(new Preferences {Brand=null!})!=null);
        foreach(var brand in new[]{"","Ford","BMW","Toyota"})foreach(var method in new[]{"baseline","hybrid","diverse"}) {
            var p=new Preferences {Brand=brand,Method=method,MaxPrice=22000,MinYear=2014,MaxMileageKm=120000};var r=catalog.Recommend(p);
            var expected=cars.Count(c=>c.Price>=3000&&c.Price<=22000&&c.Year>=2014&&c.MileageKm<=120000&&(brand==""||c.Brand==brand));
            Check($"Exact eligible count {brand}/{method}",r.Eligible==expected);
            Check($"Result limit {brand}/{method}",r.Items.Length==Math.Min(10,expected));
            Check($"Hard constraints {brand}/{method}",r.Items.All(i=>catalog.Eligible(i.Car,p)));
            Check($"No repeated cars {brand}/{method}",r.Items.Select(i=>i.Car.Id).Distinct().Count()==r.Items.Length);
            Check($"Deterministic ranking {brand}/{method}",r.Items.Select(i=>i.Car.Id).SequenceEqual(catalog.Recommend(p).Items.Select(i=>i.Car.Id)));
            foreach(var item in r.Items) {
                Near("Normalized weights "+item.Car.Id,item.Components.Sum(c=>c.Weight),1);
                Near("Preference contributions "+item.Car.Id,item.Components.Sum(c=>c.Contribution),item.PreferenceScore);
                var utility=method=="baseline"?item.PreferenceScore:.85*item.PreferenceScore+.15*item.ValueScore;
                Near("Hybrid algebra "+item.Car.Id,item.UtilityScore,utility);
                if(method=="diverse") {
                    var preceding=r.Items.TakeWhile(v=>v.Car.Id!=item.Car.Id).ToArray();
                    var similarity=preceding.Length==0?0:preceding.Max(v=>Catalog.Similarity(v.Car,item.Car));
                    Near("Diversity algebra "+item.Car.Id,item.Score,.85*utility-.15*similarity);
                }else Near("Final score "+item.Car.Id,item.Score,utility);
            }
        }
        var impossible=catalog.Recommend(new Preferences {MinPrice=0,MaxPrice=101,MinYear=2020,MaxMileageKm=1});
        Check("Empty results remain empty",impossible.Eligible==0&&impossible.Items.Length==0);
        var constrained=new Preferences {Fuel="Petrol",Transmission="Automatic",Brand="Toyota",MaxPrice=50000,MaxMileageKm=1000000,MinYear=2000};
        Check("Combined fuel/transmission/make filters",catalog.Recommend(constrained).Items.All(i=>i.Car.Fuel=="Petrol"&&i.Car.Transmission=="Automatic"&&i.Car.Brand=="Toyota"));
        var historical = new Preferences { MinPrice = 0, MaxPrice = 25000, MinYear = 1980, MaxYear = 2010,
            MaxMileageKm = 1609344, Brand = "Vauxhall", Fuel = "Diesel", Transmission = "Automatic" };
        var historicalResult = catalog.Recommend(historical);
        var expectedHistorical = cars.Count(c => c.Brand == "Vauxhall" && c.Fuel == "Diesel" &&
            c.Transmission == "Automatic" && c.Year <= 2010 && c.Price <= 25000);
        Check("Upper year and catalogue filters have the exact eligible count", expectedHistorical > 0 && historicalResult.Eligible == expectedHistorical);
        Check("Every shown Vauxhall meets the upper year filter", historicalResult.Items.Length > 0 &&
            historicalResult.Items.All(i => i.Car.Year <= 2010 && catalog.Eligible(i.Car, historical)));
        Check("Reversed year range rejected", catalog.Validate(historical with { MinYear = 2011 }) is not null);
        var audiA4 = new Preferences { MinPrice = 0, MaxPrice = 5000, MinYear = 1980,
            MaxMileageKm = 1609344, Brand = "Audi", RequiredModel = "A4", Fuel = "Petrol", Transmission = "Automatic" };
        var audiResult = catalog.Recommend(audiA4);
        var expectedA4 = cars.Count(c => c.Brand == "Audi" && c.Model == "A4" &&
            c.Fuel == "Petrol" && c.Transmission == "Automatic" && c.Price <= 5000);
        Check("Model and other filters combine", expectedA4 > 0 && audiResult.Eligible == expectedA4 &&
            audiResult.Items.All(i => i.Car.Model == "A4" && catalog.Eligible(i.Car, audiA4)));
        Check("Incompatible make and model rejected", catalog.Validate(audiA4 with { Brand = "Toyota" }) is not null);
        Check("Model may be selected without a make", catalog.Validate(audiA4 with { Brand = "" }) is null);
        Check("Similarity boundary identical cars",Math.Abs(Catalog.Similarity(cars[0],cars[0])-1)<1e-8);
        File.WriteAllText(Path.Combine(root,"results/verification.json"),JsonSerializer.Serialize(new{passed=checks.Count,checks},new JsonSerializerOptions(Catalog.Json){WriteIndented=true}));
        Console.WriteLine($"PASS: {checks.Count} catalogue, numerical, model-portability and recommendation checks");
    }
    sealed record Reference(Car Car,double Prediction);
}
