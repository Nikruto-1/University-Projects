using System.Diagnostics;
namespace VideoRanking;
public sealed record RunRequest(string QueryId="Q1",string? QueryText=null,double K1=1.2,double B=0.75,int Iterations=200,int[]? Grades=null,QueryEmbedding? Embedding=null);
public sealed record Metrics(double? ApAt10,double? NdcgAt10,int Relevant,int Retrieved,int Cutoff=10);
public sealed record Match(string QueryToken,string DocumentToken,double Similarity);
public sealed record LexicalTerm(string Term,int DocumentFrequency,int TermFrequency,double Idf,double Contribution);
public sealed record RankedVideo(int Rank,string Id,string Text,double Score,int? Grade,LexicalTerm[]? Terms=null,Match[]? Matches=null);
public sealed record Timing(double MedianMicroseconds,double P95Microseconds,double MeanMicroseconds,int Iterations,int Warmup,string Scope);
public sealed record MethodResult(string Method,bool Available,string? UnavailableReason,RankedVideo[] Ranking,Metrics? Metrics,Timing? Timing);
public sealed record QueryEvaluation(string QueryId,string Origin,MethodResult[] Methods);
public sealed record Coverage(string[] Known,string[] Missing,int Total,double Ratio);
public sealed record RunResult(string QueryId,string QueryText,string QueryOrigin,string Fingerprint,RunRequest Options,MethodResult[] Methods,QueryEvaluation[] Evaluation,object[] MacroMetrics,Coverage QueryCoverage,object Corpus,string JudgmentProtocol,string BenchmarkScope);
public sealed class Ranker
{
 public static readonly string[] Methods={"BM25","FastText","ColBERT"};
 public const string Scope="Warm scoring with five fixed documents: query lexical tokenisation, BM25/FastText query mean or cached ColBERT MaxSim, and sorting. Document vectors/index and query ColBERT encoding are prepared beforehand. Excludes model encoding, download, file I/O, network, JSON and explanation generation; methods have different offline costs. Microbenchmarks on five documents are not production throughput estimates.";
 public readonly Dataset Data;
 private readonly string[][] docs;
 private readonly double[][] averages;
 private readonly TokenRow[] tokens;
 public Ranker(Dataset data){Data=data;docs=data.Corpus.Documents.Select(d=>Dataset.Tokenize(d.Text)).ToArray();averages=docs.Select(d=>Mean(d,data.FastText.Vectors,300)).ToArray();tokens=data.Corpus.Documents.Select(d=>data.Colbert.Rows.Single(r=>r.Id==d.Id&&r.Role=="document")).ToArray();}
 public static double[] Mean(string[] words,Dictionary<string,double[]> lookup,int dimensions){var found=words.Where(lookup.ContainsKey).Select(w=>lookup[w]).ToArray();var v=new double[dimensions];foreach(var w in found)for(var j=0;j<v.Length;j++)v[j]+=w[j];if(found.Length>0)for(var j=0;j<v.Length;j++)v[j]/=found.Length;return v;}
 public static double Cosine(double[] a,double[] b){var aa=a.Sum(x=>x*x);var bb=b.Sum(x=>x*x);return aa<1e-24||bb<1e-24?0:a.Zip(b,(x,y)=>x*y).Sum()/Math.Sqrt(aa*bb);}
 public static double MaxSim(double[][] q,double[][] d)=>q.Sum(v=>d.Max(w=>v.Zip(w,(x,y)=>x*y).Sum()));
 public static Metrics Evaluate(int[] rankedGrades,int totalRelevant,int k=10)
 {
  if(k<1||totalRelevant<0||rankedGrades.Any(g=>g is <0 or >3))throw new ArgumentException("Invalid metric inputs.");
  var chosen=rankedGrades.Take(k).ToArray();var seen=0;double ap=0;for(var i=0;i<chosen.Length;i++)if(chosen[i]>=2){seen++;ap+=(double)seen/(i+1);}var denom=Math.Min(totalRelevant,k);
  double Dcg(IEnumerable<int> grades)=>grades.Take(k).Select((g,i)=>(Math.Pow(2,g)-1)/Math.Log2(i+2)).Sum();var ideal=Dcg(rankedGrades.OrderDescending());
  return new(denom==0?null:ap/denom,ideal==0?null:Dcg(chosen)/ideal,totalRelevant,chosen.Length,k);
 }
 public static void Validate(RunRequest request){if(!double.IsFinite(request.K1)||request.K1 is <0.1 or >3||!double.IsFinite(request.B)||request.B is <0 or >1)throw new ArgumentException("BM25 requires k1 0.1–3 and b 0–1.");if(request.Iterations is <20 or >1000)throw new ArgumentException("Iterations must be 20–1000.");if(request.QueryText is {Length:>500}||request.QueryText is { } s&&string.IsNullOrWhiteSpace(s))throw new ArgumentException("Query must have 1–500 characters.");if(request.Grades is { } g&&(g.Length!=5||g.Any(x=>x is <0 or >3)))throw new ArgumentException("Provide exactly five relevance grades 0–3.");}
 public LexicalTerm[] Bm25Terms(string text,int document,double k1,double b)
 {
  var avg=docs.Average(d=>d.Length);var terms=Dataset.Tokenize(text).Distinct(StringComparer.Ordinal);return terms.Select(t=>{var df=docs.Count(d=>d.Contains(t));var tf=docs[document].Count(w=>w==t);var idf=Math.Log(1+(docs.Length-df+0.5)/(df+0.5));var contribution=tf==0?0:idf*tf*(k1+1)/(tf+k1*(1-b+b*docs[document].Length/avg));return new LexicalTerm(t,df,tf,idf,contribution);}).ToArray();
 }
 private TokenRow? QueryTokens(string text)=>Data.Colbert.Rows.SingleOrDefault(r=>r.Role=="query"&&Dataset.Canonical(r.Text)==Dataset.Canonical(text));
 public double[] Scores(string method,string text,double k1=1.2,double b=0.75)
 {
  return method switch{
   "BM25"=>Enumerable.Range(0,docs.Length).Select(i=>Bm25Terms(text,i,k1,b).Sum(t=>t.Contribution)).ToArray(),
   "FastText"=>FastScores(text),
   "ColBERT"=>QueryTokens(text) is { } q?tokens.Select(d=>MaxSim(q.Vectors,d.Vectors)).ToArray():throw new ArgumentException("This new query has no local ColBERT token vectors. Prepare embeddings with tools/ColbertEncoder first."),
   _=>throw new ArgumentException("Unknown method.")};
 }
 private double[] FastScores(string text){var mean=Mean(Dataset.Tokenize(text),Data.FastText.Vectors,300);return averages.Select(d=>Cosine(mean,d)).ToArray();}
 public int[] Order(double[] scores)=>Enumerable.Range(0,scores.Length).OrderByDescending(i=>scores[i]).ThenBy(i=>Data.Corpus.Documents[i].Id,StringComparer.Ordinal).ToArray();
 public Coverage GetCoverage(string text){var w=Dataset.Tokenize(text);var known=w.Where(Data.FastText.Vectors.ContainsKey).ToArray();return new(known,w.Where(t=>!Data.FastText.Vectors.ContainsKey(t)).ToArray(),w.Length,w.Length==0?0:(double)known.Length/w.Length);}
 public MethodResult Rank(string method,string text,int[]? grades,double k1,double b,int iterations,bool explain)
 {
  if(method=="ColBERT"&&QueryTokens(text)==null)return new(method,false,"Only explicitly cached queries have genuine local ColBERT vectors. Prepare new query embeddings offline to enable this method.",[],null,null);
  var scores=Scores(method,text,k1,b);var order=Order(scores);var ranking=order.Select((index,rank)=>{
   var doc=Data.Corpus.Documents[index];var q=QueryTokens(text);Match[]? matches=null;
   if(explain&&method=="ColBERT"&&q!=null){matches=q.Vectors.Select((v,i)=>{var best=Enumerable.Range(0,tokens[index].Vectors.Length).Select(j=>(j,score:v.Zip(tokens[index].Vectors[j],(x,y)=>x*y).Sum())).OrderByDescending(x=>x.score).ThenBy(x=>x.j).First();return new Match(q.Tokens[i],tokens[index].Tokens[best.j],best.score);}).ToArray();}
   return new RankedVideo(rank+1,doc.Id,doc.Text,scores[index],grades?[index],explain&&method=="BM25"?Bm25Terms(text,index,k1,b):null,matches);
  }).ToArray();
  Timing? timing=null;if(iterations>0){for(var i=0;i<20;i++)Order(Scores(method,text,k1,b));var times=new double[iterations];for(var i=0;i<iterations;i++){var start=Stopwatch.GetTimestamp();Order(Scores(method,text,k1,b));times[i]=Stopwatch.GetElapsedTime(start).TotalMicroseconds;}Array.Sort(times);timing=new(times[times.Length/2],times[(int)Math.Ceiling(times.Length*0.95)-1],times.Average(),iterations,20,Scope);}
  return new(method,true,null,ranking,grades is null?null:Evaluate(order.Select(i=>grades[i]).ToArray(),grades.Count(g=>g>=2)),timing);
 }
 public RunResult Run(RunRequest request)
 {
  if(request.Embedding is {} embedding)return new Ranker(Data.WithEmbedding(embedding,request.QueryText??embedding.QueryText)).Run(request with{QueryText=request.QueryText??embedding.QueryText,Embedding=null});
  Validate(request);var selected=Data.Corpus.Queries.SingleOrDefault(q=>q.Id==request.QueryId);if(request.QueryText==null&&selected==null)throw new ArgumentException("Unknown query ID.");var text=request.QueryText?.Trim()??selected!.Text;var frozen=Data.Corpus.Queries.SingleOrDefault(q=>Dataset.Canonical(q.Text)==Dataset.Canonical(text));var grades=request.Grades??frozen?.Grades;
  var results=Methods.Select(m=>Rank(m,text,grades,request.K1,request.B,request.Iterations,true)).ToArray();
  var evaluation=Data.Corpus.Queries.Select(q=>new QueryEvaluation(q.Id,q.Origin,Methods.Select(m=>Rank(m,q.Text,q.Grades,request.K1,request.B,0,false)).ToArray())).ToArray();
  object[] macro=Methods.Select(m=>(object)new{method=m,mapAt10=evaluation.Average(q=>q.Methods.Single(x=>x.Method==m).Metrics!.ApAt10),ndcgAt10=evaluation.Average(q=>q.Methods.Single(x=>x.Method==m).Metrics!.NdcgAt10),queryCount=evaluation.Length,scope="Q1 original plus four explicitly author-created supplemental probes; frozen manual judgments; not a representative benchmark."}).ToArray();
  return new(frozen?.Id??"custom",text,frozen?.Origin??"user-defined; no teacher judgments",Data.Fingerprint,request,results,evaluation,macro,GetCoverage(text),new{documents=Data.Corpus.Documents,tokenLengths=docs.Select(d=>d.Length),averageTokenLength=docs.Average(d=>d.Length),stopWords=Dataset.StopWords.Order().ToArray()},Data.Corpus.JudgmentProtocol,Scope);
 }
}
