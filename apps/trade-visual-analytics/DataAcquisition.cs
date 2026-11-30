using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
namespace TradeVisualAnalytics;

public static class DataAcquisition
{
    public static readonly string[] Reporters=["USA","CHN","DEU","UKR","POL","SWE","IND","BRA","ZAF","KEN","NGA","EGY","BGD","VNM","UGA","TZA","RWA","NPL","MDG","ETH"];
    static readonly Dictionary<string,string> Aliases=new(){["ROM"]="ROU",["TMP"]="TLS",["ZAR"]="COD",["SUD"]="SDN"};
    public static async Task<Snapshot> Fetch(string cache)
    {
        Directory.CreateDirectory(cache);
        using var client=new HttpClient{Timeout=TimeSpan.FromSeconds(90)};
        client.DefaultRequestHeaders.UserAgent.ParseAdd("UniversityProjects-TradeLens/1.0");
        var downloads=new List<Download>();
        async Task<JsonDocument> Get(string url,string name)
        {
            string file=Path.Combine(cache,name);byte[] bytes;
            if(File.Exists(file))bytes=await File.ReadAllBytesAsync(file);
            else
            {
                bytes=[];
                for(int attempt=0;attempt<3;attempt++)
                {
                    try{bytes=await client.GetByteArrayAsync(url);break;}
                    catch(HttpRequestException ex) when(attempt<2&&ex.StatusCode!=System.Net.HttpStatusCode.NotFound){await Task.Delay(1000*(attempt+1));}
                }
                using(var parsed=JsonDocument.Parse(bytes)){}
                await File.WriteAllBytesAsync(file,bytes);
            }
            downloads.Add(new(url,Convert.ToHexStringLower(SHA256.HashData(bytes)),bytes.Length));
            Console.Error.WriteLine($"Fetched {name}: {bytes.Length} bytes");return JsonDocument.Parse(bytes);
        }
        using var metadata=await Get("https://api.worldbank.org/v2/country?format=json&per_page=400","countries-raw.json");
        if(metadata.RootElement[0].GetProperty("pages").GetInt32()!=1)throw new InvalidDataException("Country metadata pagination changed.");
        var countries=metadata.RootElement[1].EnumerateArray().Where(c=>c.GetProperty("region").GetProperty("id").GetString()!="NA")
          .Select(c=>new Country(c.GetProperty("id").GetString()!,c.GetProperty("name").GetString()!,
          c.GetProperty("region").GetProperty("id").GetString()!,c.GetProperty("region").GetProperty("value").GetString()!,
          c.GetProperty("incomeLevel").GetProperty("id").GetString()!,c.GetProperty("incomeLevel").GetProperty("value").GetString()!))
          .Select(c=>string.IsNullOrEmpty(c.IncomeId)?c with{IncomeId="INX",Income="Not classified"}:c).OrderBy(x=>x.Id).ToArray();
        var ids=countries.Select(c=>c.Id).ToHashSet();
        var values=new Dictionary<(string,int),double?[]>();
        string[] indicators=["NE.TRD.GNFS.ZS","TX.VAL.MRCH.CD.WT","TM.VAL.MRCH.CD.WT"];
        for(int i=0;i<indicators.Length;i++)
        {
            using var doc=await Get($"https://api.worldbank.org/v2/country/all/indicator/{indicators[i]}?format=json&source=2&date=1960:2023&per_page=20000",indicators[i]+".json");
            if(doc.RootElement[0].GetProperty("pages").GetInt32()!=1)throw new InvalidDataException("WDI pagination changed; do not silently truncate.");
            foreach(var item in doc.RootElement[1].EnumerateArray())
            {
                string id=item.GetProperty("countryiso3code").GetString()!;
                if(!ids.Contains(id)||item.GetProperty("value").ValueKind==JsonValueKind.Null)continue;
                double value=item.GetProperty("value").GetDouble();
                if(!double.IsFinite(value)||value<0)throw new InvalidDataException("Unexpected negative or non-finite trade measure.");
                var key=(id,int.Parse(item.GetProperty("date").GetString()!,CultureInfo.InvariantCulture));
                if(!values.TryGetValue(key,out var row))values[key]=row=new double?[3];
                if(row[i] is not null)throw new InvalidDataException("Duplicate WDI key.");row[i]=value;
            }
        }
        var flows=new List<TradeFlow>();var gaps=new List<AvailabilityGap>();
        foreach(string reporter in Reporters)
        {
            string url=$"https://wits.worldbank.org/API/V1/SDMX/V21/datasource/tradestats-trade/reporter/{reporter.ToLowerInvariant()}/year/2023/partner/all/product/Total/indicator/XPRT-TRD-VL?format=JSON";
            string gapFile=Path.Combine(cache,$"wits-{reporter.ToLowerInvariant()}-2023.unavailable.json");
            if(File.Exists(gapFile)){gaps.Add(Codec.Read<AvailabilityGap>(gapFile));continue;}
            JsonDocument response;
            try{response=await Get(url,$"wits-{reporter.ToLowerInvariant()}-2023.json");}
            catch(HttpRequestException ex) when(ex.StatusCode==System.Net.HttpStatusCode.NotFound)
            {var gap=new AvailabilityGap(reporter,url,404,"No response data for the requested reporter/year. Not imputed.");gaps.Add(gap);File.WriteAllText(gapFile,Codec.Encode(gap));Console.Error.WriteLine($"No 2023 WITS data for {reporter} (404).");continue;}
            using var doc=response;
            var root=doc.RootElement;var dims=root.GetProperty("structure").GetProperty("dimensions");
            var series=dims.GetProperty("series").EnumerateArray().ToArray();
            int partnerIndex=Array.FindIndex(series,x=>x.GetProperty("id").GetString()=="PARTNER");
            var partners=series[partnerIndex].GetProperty("values");
            var times=dims.GetProperty("observation")[0].GetProperty("values");
            if(series.Single(x=>x.GetProperty("id").GetString()=="INDICATOR").GetProperty("values")[0].GetProperty("id").GetString()!="XPRT-TRD-VL")throw new InvalidDataException("Unexpected WITS indicator.");
            foreach(var row in root.GetProperty("dataSets")[0].GetProperty("series").EnumerateObject())
            {
                string partner=partners[int.Parse(row.Name.Split(':')[partnerIndex],CultureInfo.InvariantCulture)].GetProperty("id").GetString()!;
                partner=Aliases.GetValueOrDefault(partner,partner);
                if(!ids.Contains(partner)||partner==reporter)continue; // Exclude WLD, regions, unclassified partners and self-flows.
                foreach(var point in row.Value.GetProperty("observations").EnumerateObject())
                {
                    int year=int.Parse(times[int.Parse(point.Name.Split(':')[0],CultureInfo.InvariantCulture)].GetProperty("id").GetString()!,CultureInfo.InvariantCulture);
                    if(point.Value[0].ValueKind==JsonValueKind.Null)continue;
                    double usd=point.Value[0].GetDouble()*1000; // WITS unit is US$ THOUSAND, not US$.
                    if(double.IsFinite(usd)&&usd>0)flows.Add(new(reporter,partner,year,usd));
                }
            }
            await Task.Delay(200);
        }
        if(flows.GroupBy(x=>(x.Reporter,x.Partner,x.Year)).Any(g=>g.Count()!=1))throw new InvalidDataException("Duplicate WITS flow.");
        var observations=values.OrderBy(x=>x.Key.Item1).ThenBy(x=>x.Key.Item2).Select(x=>new Observation(x.Key.Item1,x.Key.Item2,x.Value[0],x.Value[1],x.Value[2])).ToArray();
        return new(DateTimeOffset.UtcNow,countries,observations,flows.OrderBy(x=>x.Reporter).ThenBy(x=>x.Partner).ToArray(),downloads.ToArray(),Reporters,gaps.ToArray());
    }
}
