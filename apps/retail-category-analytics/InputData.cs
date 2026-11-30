using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.VisualBasic.FileIO;
namespace RetailCategoryAnalytics;

public static partial class InputData
{
    public const string Header="transaction_id,store_id,product_id,quantity,amount,customer_id,event_ts";
    public static Product[] Catalog(string json)
    {
        if(string.IsNullOrWhiteSpace(json)||Encoding.UTF8.GetByteCount(json)>500_000)throw new ArgumentException("products.json: provide a JSON array no larger than 500 KB.");
        Product[] rows;
        try{rows=JsonSerializer.Deserialize<Product[]>(json,Codec.Input)??[];}catch(JsonException){throw new ArgumentException("products.json: invalid JSON or catalog schema. Required: product_id, category, name.");}
        if(rows.Length is <1 or >2000)throw new ArgumentException("The catalog must contain 1..2000 products.");
        var clean=rows.Select(x=> x is null ? throw new ArgumentException("Catalog rows cannot be null.") :new Product(x.ProductId?.Trim()??"",x.Category?.Trim()??"",x.Name?.Trim()??"")).ToArray();
        if(clean.Any(x=>!Id(x.ProductId)||string.IsNullOrWhiteSpace(x.Category)||x.Category.Length>100||string.IsNullOrWhiteSpace(x.Name)||x.Name.Length>160))throw new ArgumentException("Each product needs a product_id (1..64 characters), category (1..100) and name (1..160).");
        if(clean.Select(x=>x.ProductId).Distinct(StringComparer.Ordinal).Count()!=clean.Length)throw new ArgumentException("Duplicate product_id in catalog would multiply JOIN results; provide unique products.");
        return clean;
    }
    static bool Id(string value)=>!string.IsNullOrWhiteSpace(value)&&value.Length<=64&&!value.Any(char.IsControl);
    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(?:\.\d{1,7})?(?:Z|[+-]\d{2}:\d{2})$",RegexOptions.IgnoreCase)] private static partial Regex Offset();
    public static InputBatch Read(string csv,Product[] products,string source="sales.csv")
    {
        if(string.IsNullOrWhiteSpace(csv)||Encoding.UTF8.GetByteCount(csv)>3_000_000)throw new ArgumentException(source+": provide UTF-8 CSV no larger than 3 MB.");
        using var parser=new TextFieldParser(new StringReader(csv)){TextFieldType=FieldType.Delimited,HasFieldsEnclosedInQuotes=true,TrimWhiteSpace=true};parser.SetDelimiters(",");
        string[]? header;try{header=parser.ReadFields();}catch(MalformedLineException){throw new ArgumentException(source+": malformed CSV header.");}
        if(header is null||!header.Select((x,i)=>i==0?x.TrimStart('\uFEFF'):x).SequenceEqual(Header.Split(',')))throw new ArgumentException(source+": expected CSV header: "+Header);
        var ids=products.Select(x=>x.ProductId).ToHashSet(StringComparer.Ordinal);
        var keys=new Dictionary<(string,string),Sale>();var transactions=new Dictionary<string,(string,DateOnly,string)>();
        List<Sale> clean=[];List<DataIssue> issues=[];int count=0;
        while(!parser.EndOfData)
        {
            count++;if(count>30_000)throw new ArgumentException(source+": at most 30,000 data records per upload.");
            string[] fields;
            try{fields=parser.ReadFields()??[];}catch(MalformedLineException){issues.Add(new(source,count,"csv","Malformed CSV record"));continue;}
            if(fields.Length!=7){issues.Add(new(source,count,"columns","Expected seven columns"));continue;}
            string tx=fields[0],store=fields[1],product=fields[2],customer=fields[5];
            if(!Id(tx)||!Id(store)||!Id(product)||!Id(customer)){issues.Add(new(source,count,"id","Missing or invalid identifier"));continue;}
            if(!int.TryParse(fields[3],NumberStyles.None,CultureInfo.InvariantCulture,out int qty)||qty is <1 or >1_000_000||
               !decimal.TryParse(fields[4],NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out decimal amount)||amount is <0 or >1_000_000_000||decimal.Round(amount,2)!=amount)
            {issues.Add(new(source,count,"value","Quantity must be a positive integer; amount a nonnegative line total with at most two decimal places"));continue;}
            if(!Offset().IsMatch(fields[6])||!DateTimeOffset.TryParse(fields[6],CultureInfo.InvariantCulture,DateTimeStyles.None,out var ts))
            {issues.Add(new(source,count,"timestamp","event_ts must be ISO 8601 with Z or an explicit UTC offset"));continue;}
            if(!ids.Contains(product)){issues.Add(new(source,count,"unknown_product","product_id is not present in the catalog"));continue;}
            var date=DateOnly.FromDateTime(ts.UtcDateTime);
            var sale=new Sale(tx,store,product,qty,amount,customer,ts.UtcDateTime,date);
            var key=(tx,product);
            if(keys.TryGetValue(key,out var previous)){issues.Add(new(source,count,previous==sale?"duplicate":"conflict","Repeated (transaction_id, product_id); first valid record retained"));continue;}
            var metadata=(store,date,customer);
            if(transactions.TryGetValue(tx,out var old)&&old!=metadata){issues.Add(new(source,count,"receipt_conflict","Receipt lines must have the same store, UTC sales date and customer"));continue;}
            keys.Add(key,sale);transactions[tx]=metadata;clean.Add(sale);
        }
        return new(clean.ToArray(),products,count,issues.ToArray());
    }
    public static string Csv(IEnumerable<Sale> rows)
    {
        static string Q(string text)=>"\""+text.Replace("\"","\"\"")+"\"";
        return Header+"\n"+string.Join('\n',rows.Select(x=>string.Join(',',Q(x.TransactionId),Q(x.StoreId),Q(x.ProductId),x.Quantity.ToString(CultureInfo.InvariantCulture),x.Amount.ToString("F2",CultureInfo.InvariantCulture),Q(x.CustomerId),x.EventTs.ToString("yyyy-MM-ddTHH:mm:ss'Z'",CultureInfo.InvariantCulture))))+"\n";
    }
    public static object Demo(int days=30,int receiptsPerDay=30,int seed=9)
    {
        if(days is <1 or >62||receiptsPerDay is <1 or >100||seed is <0 or >1_000_000)throw new ArgumentException("days: 1..62; receiptsPerDay: 1..100; seed: 0..1000000.");
        Product[] catalog=[new("P01","Books","C# in practice"),new("P02","Books","Data systems"),new("P03","Electronics","Keyboard"),new("P04","Electronics","USB hub"),new("P05","Office","Notebook"),new("P06","Office","Desk lamp"),new("P07","Home","Travel cup"),new("P08","Home","Storage box"),new("P09","Books","SQL guide"),new("P10","Office","Pen set"),new("P11","Home","Organizer"),new("P12","Electronics","Mouse")];
        decimal[] prices=[420,510,1250,680,85,960,320,240,390,110,170,780];
        var rng=new Random(seed);List<Sale> rows=[];var start=new DateTime(2025,9,1,0,0,0,DateTimeKind.Utc);
        for(int d=0;d<days;d++)for(int t=0;t<receiptsPerDay;t++)
        {
            string tx=$"T{d+1:00}-{t+1:000}";string customer=$"C{rng.Next(1,81):000}";string store=$"S{t%3+1:00}";
            var stamp=start.AddDays(d).AddHours(8+t%12).AddMinutes(t%60);var selected=Enumerable.Range(0,catalog.Length).OrderBy(_=>rng.Next()).Take(rng.Next(1,4));
            foreach(int index in selected){int qty=rng.Next(1,5);rows.Add(new(tx,store,catalog[index].ProductId,qty,prices[index]*qty,customer,stamp,DateOnly.FromDateTime(stamp)));}
        }
        string csv=Csv(rows);
        // Deliberate duplicate, unknown product and invalid quantity demonstrate the cleaning audit.
        csv+=Csv(rows.Take(1)).Split('\n')[1]+"\nBAD1,S01,UNKNOWN,1,10.00,C001,2025-09-01T10:00:00Z\nBAD2,S01,P01,-1,10.00,C001,2025-09-01T10:00:00Z\n";
        var last=DateOnly.FromDateTime(start.AddDays(days-1));
        var refresh=rows.Where(x=>x.SalesDate==last).Select(x=>x with{Amount=x.Amount+10m}).ToArray();
        return new{salesCsv=csv,productsJson=JsonSerializer.Serialize(catalog,Codec.Input),refreshCsv=Csv(refresh),
            parameters=new AnalysisParameters("2025-09-01",last.ToString("yyyy-MM-dd")),seed,days,receiptsPerDay,
            provenance="Deterministic synthetic retail transactions, not real commercial or personal data. Amount is the line total, not a unit price. All timestamps are UTC."};
    }
}
