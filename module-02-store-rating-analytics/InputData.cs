using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
namespace StoreRatingAnalytics;
public static partial class InputData
{
 public const string Reference="store_id,product_id,rating\nST01,P01,5\nST01,P02,3\nST02,P01,4\n";
 [GeneratedRegex("^[A-Za-z0-9_][A-Za-z0-9_.-]{0,39}$",RegexOptions.CultureInvariant)]private static partial Regex IdPattern();
 public static string Hash(string text)=>Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
 static IEnumerable<string[]> Parse(string text)
 {
  var fields=new List<string>();var field=new StringBuilder();bool quoted=false,closed=false;
  for(int i=0;i<text.Length;i++)
  {
   char c=text[i];if(i==0&&c=='\ufeff')continue;
   if(quoted){if(c=='"'){if(i+1<text.Length&&text[i+1]=='"'){field.Append('"');i++;}else{quoted=false;closed=true;}}else field.Append(c);continue;}
   if(c=='"'){if(field.Length!=0||closed)throw new ArgumentException("Invalid quote in CSV field.");quoted=true;continue;}
   if(c==','||c=='\n'||c=='\r')
   {
    fields.Add(field.ToString());field.Clear();closed=false;
    if(c!=','){if(c=='\r'&&i+1<text.Length&&text[i+1]=='\n')i++;yield return fields.ToArray();fields.Clear();}
   }
   else{if(closed){if(c is ' ' or '\t')continue;throw new ArgumentException("Unexpected text after closing CSV quote.");}field.Append(c);}
  }
  if(quoted)throw new ArgumentException("Unclosed CSV quote.");
  if(field.Length>0||fields.Count>0||closed){fields.Add(field.ToString());yield return fields.ToArray();}
 }
 public static Batch Read(string csv,bool allowSmall=false)
 {
  if(string.IsNullOrWhiteSpace(csv)||Encoding.UTF8.GetByteCount(csv)>2_500_000)throw new ArgumentException("Provide a nonempty CSV no larger than 2.5 MB.");
  using var rows=Parse(csv).GetEnumerator();if(!rows.MoveNext())throw new ArgumentException("Missing CSV header.");
  var header=rows.Current.Select(x=>x.Trim().ToLowerInvariant()).ToArray();string[] needed=["store_id","product_id","rating"];
  if(header.Length!=3||header.Distinct().Count()!=3||needed.Except(header).Any())throw new ArgumentException("CSV columns must be store_id, product_id, rating (any order).");
  int si=Array.IndexOf(header,"store_id"),pi=Array.IndexOf(header,"product_id"),ri=Array.IndexOf(header,"rating"),dataRows=0,rejected=0,record=1;
  var values=new List<Rating>();var issues=new List<Issue>();
  while(rows.MoveNext())
  {
   record++;var row=rows.Current;if(row.Length==1&&string.IsNullOrWhiteSpace(row[0]))continue;
   if(++dataRows>50000)throw new ArgumentException("At most 50000 data records are supported.");
   string? reason=null;decimal rating=0;string store="",product="";
   if(row.Length!=3)reason="column_count";
   else
   {
    store=row[si].Trim();product=row[pi].Trim();var raw=row[ri].Trim();
    if(!IdPattern().IsMatch(store)||!IdPattern().IsMatch(product))reason="invalid_id";
    else if(!decimal.TryParse(raw,NumberStyles.AllowLeadingSign|NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out rating))reason="invalid_rating";
    else if(rating<1||rating>5)reason="rating_out_of_range";
    else if(decimal.Round(rating,6)!=rating)reason="rating_precision";
   }
   if(reason is not null){rejected++;if(issues.Count<200)issues.Add(new(record,reason));continue;}
   values.Add(new(store,product,rating)); // Identical rows are separate observations, never deduplicated.
  }
  if(!allowSmall&&values.Count<10000)throw new ArgumentException("The assignment requires 10000–50000 valid rating records, before filters.");
  if(values.Count==0)throw new ArgumentException("No valid ratings.");
  if(values.Select(x=>x.Store).Distinct().Take(21).Count()>20||values.Select(x=>x.Product).Distinct().Take(101).Count()>100)throw new ArgumentException("This teaching application supports at most 20 stores and 100 products.");
  return new(values.ToArray(),dataRows,rejected,issues.ToArray(),Hash(csv));
 }
 public static object Generate(int records=20000,int seed=9,int stores=12,int products=40)
 {
  if(records is <10000 or >50000)throw new ArgumentException("Generate 10000–50000 records.");
  if(stores is <2 or >20||products is <2 or >100)throw new ArgumentException("Choose 2–20 stores and 2–100 products.");
  uint state=unchecked((uint)seed);if(state==0)state=0x9e3779b9;
  int Next(int limit){state^=state<<13;state^=state>>17;state^=state<<5;return(int)(state%(uint)limit);}
  var csv=new StringBuilder("store_id,product_id,rating\n");
  for(int i=0;i<records;i++)
  {
   int s=Next(stores),p=Next(products),rating=Math.Clamp(3+Next(5)-2+(s%3)-1+(p%3==0?1:0),1,5);
   csv.Append("ST").Append((s+1).ToString("00",CultureInfo.InvariantCulture)).Append(",P").Append((p+1).ToString("000",CultureInfo.InvariantCulture)).Append(',').Append(rating).Append('\n');
  }
  var text=csv.ToString();return new{csv=text,records,seed,stores,products,source="Synthetic teaching data; not real store reviews.",generator="xorshift32-v1",sha256=Hash(text)};
 }
}
