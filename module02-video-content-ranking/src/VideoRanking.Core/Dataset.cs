using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace VideoRanking;
public sealed record Video(string Id,string Text);
public sealed record Query(string Id,string Text,int[] Grades,string Origin);
public sealed record Corpus(int Variant,Video[] Documents,Query[] Queries,string JudgmentProtocol);
public sealed record TokenRow(string Id,string Role,string Text,string[] Tokens,double[][] Vectors,double EncodingSeconds);
public sealed record TokenCache(JsonElement Provenance,TokenRow[] Rows);
public sealed record WordCache(JsonElement Provenance,Dictionary<string,double[]> Vectors);
public sealed record QueryEmbedding(string QueryText,string Model,string Revision,string TokenizerSha256,string[] Tokens,double[][] Vectors,Dictionary<string,double[]> WordVectors);
public sealed class Dataset
{
 public static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web){WriteIndented=true};
 public Corpus Corpus{get;}
 public TokenCache Colbert{get;}
 public WordCache FastText{get;}
 public string Fingerprint{get;}
 public static readonly HashSet<string> StopWords=new(new[]{"в","з","і","й","та","як","того","для"},StringComparer.Ordinal);
 public static string[] Tokenize(string text)=>Regex.Matches(text.Normalize(NormalizationForm.FormKC).ToLowerInvariant(),@"\p{L}+").Select(m=>m.Value).Where(t=>!StopWords.Contains(t)).ToArray();
 public static string Canonical(string text)=>Regex.Replace(text.Trim().Normalize(NormalizationForm.FormKC).ToLowerInvariant(),@"\s+"," ");
 private Dataset(Corpus corpus,TokenCache colbert,WordCache fastText,string fingerprint){Corpus=corpus;Colbert=colbert;FastText=fastText;Fingerprint=fingerprint;}
 public Dataset WithEmbedding(QueryEmbedding e,string text)
 {
  if(e.QueryText==null||e.Model==null||e.Revision==null||e.TokenizerSha256==null||e.Tokens==null||e.Vectors==null||e.WordVectors==null||e.Tokens.Any(t=>t==null)||e.Vectors.Any(v=>v==null)||e.WordVectors.Values.Any(v=>v==null))throw new ArgumentException("Incomplete embedding file.");
  if(e.QueryText.Length>500||Canonical(e.QueryText)!=Canonical(text))throw new ArgumentException("The uploaded embedding must match the query text exactly.");
  if(e.Model!=Colbert.Provenance.GetProperty("model").GetString()||e.Revision!=Colbert.Provenance.GetProperty("revision").GetString()||e.TokenizerSha256!=Colbert.Provenance.GetProperty("tokenizerSha256").GetString())throw new ArgumentException("Embedding model, revision and tokenizer must match the bundled document encoder.");
  if(e.Tokens.Length is <1 or >128||e.Vectors.Length!=e.Tokens.Length||e.Tokens.Any(t=>t.Length>100)||e.Vectors.Any(v=>v.Length!=128||v.Any(x=>!double.IsFinite(x))||Math.Abs(Math.Sqrt(v.Sum(x=>x*x))-1)>1e-5))throw new ArgumentException("Expected 1–128 normalised 128-dimensional query token vectors.");
  if(e.WordVectors.Count>500||e.WordVectors.Any(x=>x.Key.Length>100||x.Value.Length!=300||x.Value.Any(v=>!double.IsFinite(v))))throw new ArgumentException("Expected at most 500 finite 300-dimensional fastText word vectors.");
  var words=new Dictionary<string,double[]>(FastText.Vectors,StringComparer.Ordinal);foreach(var row in e.WordVectors){if(!words.ContainsKey(row.Key))words[row.Key]=row.Value;}
  if(Tokenize(text).Any(t=>!words.ContainsKey(t)))throw new ArgumentException("The file must include fastText vectors for all new query words.");
  var rows=Colbert.Rows.Where(r=>r.Role!="query"||Canonical(r.Text)!=Canonical(text)).Append(new TokenRow("uploaded","query",e.QueryText,e.Tokens,e.Vectors,0)).ToArray();
  var hash=Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(e,Json))).ToLowerInvariant();return new(Corpus,new(Colbert.Provenance,rows),new(FastText.Provenance,words),Fingerprint+":"+hash);
 }
 public Dataset(string folder)
 {
  T Read<T>(string name)=>JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(folder,name)),Json)??throw new InvalidDataException(name);
  Corpus=Read<Corpus>("corpus.json");Colbert=Read<TokenCache>("colbert.json");FastText=Read<WordCache>("fasttext.json");
  if(Corpus.Documents.Length!=5||Corpus.Variant!=9||Corpus.Documents.Select(x=>x.Id).Distinct().Count()!=5)throw new InvalidDataException("Expected the five original variant9 videos.");
  if(Corpus.Queries.Any(q=>q.Grades.Length!=5||q.Grades.Any(g=>g is <0 or >3)))throw new InvalidDataException("Judgments require five integer grades 0–3.");
  foreach(var row in Colbert.Rows){if(row.Vectors.Length==0||row.Tokens.Length!=row.Vectors.Length||row.Vectors.Any(v=>v.Length!=128||v.Any(x=>!double.IsFinite(x))||Math.Abs(Math.Sqrt(v.Sum(x=>x*x))-1)>1e-5))throw new InvalidDataException("Invalid ColBERT token vectors.");}
  foreach(var d in Corpus.Documents){var row=Colbert.Rows.Single(x=>x.Id==d.Id&&x.Role=="document");if(row.Text!=d.Text)throw new InvalidDataException("Embedding text drift.");}
  foreach(var q in Corpus.Queries){var row=Colbert.Rows.Single(x=>x.Id==q.Id&&x.Role=="query");if(row.Text!=q.Text)throw new InvalidDataException("Query embedding text drift.");}
  if(FastText.Vectors.Any(x=>x.Value.Length!=300||x.Value.Any(v=>!double.IsFinite(v))))throw new InvalidDataException("Expected genuine 300-dimensional fastText vectors.");
  using var h=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);foreach(var name in new[]{"corpus.json","fasttext.json","colbert.json"})h.AppendData(File.ReadAllBytes(Path.Combine(folder,name)));Fingerprint=Convert.ToHexString(h.GetHashAndReset()).ToLowerInvariant();
 }
}
