using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace CareerMatch;

public record Job(string Id,string Title,string Company,string Track,int MinYears,bool Remote,string[] Required,string[] Preferred,string Description);
public record Resume(string Id,string Label,double Years,string Text,string Split);
public record Skill(string Id,string Label,string[] Aliases,string Url,string Exercise);
public record RankRequest(string ResumeText,double YearsExperience=0,string Method="hybrid",int TopK=10,bool RemoteOnly=false,string[]? ConfirmedSkills=null);
public record Components(double Tfidf,double Bm25,double Lsa,double SkillCoverage,double Experience,double[] Weighted);
public record Match(Job Job,double Score,Components Components,string[] Matched,string[] Missing,Skill[] Learning,string[] SharedTerms);
public record RankResponse(string Method,double ElapsedMs,string[] DetectedSkills,string[] UsedSkills,Match[] Matches,int EligibleJobs,string Notice);
public record Metrics(double Ndcg10,double Precision5,double Recall10,double Map10,double Mrr);

public sealed class Engine
{
    public static readonly string[] Methods=["tfidf","bm25","lsa","hybrid"];
    public const string Notice="Навчальні синтетичні вакансії та сценарії. Оцінка моделі не є ймовірністю працевлаштування. LSA навчається тільки на текстах вакансій; зовнішня мовна модель не використовується.";
    public Job[] Jobs {get;}
    public Resume[] Resumes {get;}
    public Skill[] Skills {get;}
    public Dictionary<string,Dictionary<string,int>> Qrels {get;}
    public string DataPath {get;}
    public string[] Vocabulary {get;}
    public double[][] Vectors {get;}
    public double[][] Basis {get;}
    public double[][] Latent {get;}
    public double[] Eigenvalues {get;}
    public double EigenResidual {get;}
    readonly Dictionary<string,int> vocab;
    readonly Dictionary<string,int>[] terms;
    readonly double[] idf;
    readonly int[] df;
    readonly double avgLength;
    readonly (Regex Pattern,string Id)[] aliases;
    readonly HashSet<string> stop=new("і й та з із на у в до за для що це як або the a an and of to in for with from is are using".Split(' '));
    static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web){WriteIndented=true};
    public Engine(string root)
    {
        DataPath=Path.Combine(root,"data");
        T Read<T>(string file)=>JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(DataPath,file)),Json)!;
        Jobs=Read<Job[]>("jobs.json"); Resumes=Read<Resume[]>("resumes.json");Skills=Read<Skill[]>("skills.json");Qrels=Read<Dictionary<string,Dictionary<string,int>>>("qrels.json");
        aliases=Skills.SelectMany(s=>s.Aliases.Append(s.Id).Distinct().Select(a=>(new Regex(@"(?<![\p{L}\p{N}])"+Regex.Escape(a)+@"(?![\p{L}\p{N}])",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant),s.Id))).OrderByDescending(a=>a.Item1.ToString().Length).ToArray();
        terms=Jobs.Select(j=>Counts(Text(j))).ToArray();
        Vocabulary=terms.SelectMany(d=>d.Keys).Distinct().Order(StringComparer.Ordinal).ToArray();
        vocab=Vocabulary.Select((t,i)=>(t,i)).ToDictionary(x=>x.t,x=>x.i);
        df=Vocabulary.Select(t=>terms.Count(d=>d.ContainsKey(t))).ToArray();
        idf=df.Select(f=>Math.Log((Jobs.Length+1.0)/(f+1))+1).ToArray();
        Vectors=terms.Select(Vector).ToArray();avgLength=terms.Average(d=>d.Values.Sum());
        var gram=new double[Jobs.Length,Jobs.Length];
        for(int i=0;i<Jobs.Length;i++) for(int j=0;j<Jobs.Length;j++) gram[i,j]=Dot(Vectors[i],Vectors[j]);
        var (values,eigenvectors)=SymmetricEigen(gram);
        int k=Math.Min(12,values.Count(v=>v>1e-9));Eigenvalues=values.Take(k).ToArray();
        Basis=Enumerable.Range(0,k).Select(c=>Enumerable.Range(0,Vocabulary.Length).Select(t=>Enumerable.Range(0,Jobs.Length).Sum(j=>Vectors[j][t]*eigenvectors[j,c])/Math.Sqrt(values[c])).ToArray()).ToArray();
        Latent=Vectors.Select(v=>Normalize(Basis.Select(u=>Dot(v,u)).ToArray())).ToArray();
        double residual=0;
        for(int c=0;c<k;c++)for(int i=0;i<Jobs.Length;i++){double err=Enumerable.Range(0,Jobs.Length).Sum(j=>gram[i,j]*eigenvectors[j,c])-values[c]*eigenvectors[i,c];residual+=err*err;}
        EigenResidual=Math.Sqrt(residual);
    }
    string Text(Job j)=>$"{j.Title} {j.Description} {string.Join(' ',j.Required)} {string.Join(' ',j.Preferred)}";
    public string[] Tokens(string text)
    {
        var s=text.ToLowerInvariant();foreach(var (pattern,id) in aliases)s=pattern.Replace(s," "+id+" ");
        return Regex.Matches(s,@"[\p{L}\p{N}]+").Select(m=>m.Value).Where(t=>t.Length>1&&!stop.Contains(t)).ToArray();
    }
    Dictionary<string,int> Counts(string text)=>Tokens(text).GroupBy(t=>t).ToDictionary(g=>g.Key,g=>g.Count());
    public string[] ExtractSkills(string text)=>Tokens(text).Where(t=>Skills.Any(s=>s.Id==t)).Distinct().Order(StringComparer.Ordinal).ToArray();
    public double[] Vector(Dictionary<string,int> counts)
    {
        var v=new double[Vocabulary.Length];foreach(var (term,tf) in counts)if(vocab.TryGetValue(term,out int i))v[i]=(1+Math.Log(tf))*idf[i];return Normalize(v);
    }
    public static double Dot(double[] a,double[] b)=>a.Zip(b,(x,y)=>x*y).Sum();
    public static double[] Normalize(double[] v){double n=Math.Sqrt(Dot(v,v));return n>1e-12?v.Select(x=>x/n).ToArray():v;}
    public RankResponse Rank(RankRequest req)
    {
        Validate(req);var watch=Stopwatch.StartNew();var query=Counts(req.ResumeText);var vector=Vector(query);
        var projected=Normalize(Basis.Select(u=>Dot(vector,u)).ToArray());var detected=ExtractSkills(req.ResumeText);
        var used=(req.ConfirmedSkills??detected).Distinct().Order(StringComparer.Ordinal).ToArray();var known=used.ToHashSet();
        var bm=new double[Jobs.Length];
        for(int j=0;j<Jobs.Length;j++)foreach(string term in query.Keys)
            if(vocab.TryGetValue(term,out int t)&&terms[j].TryGetValue(term,out int tf)){
                double weight=Math.Log(1+(Jobs.Length-df[t]+0.5)/(df[t]+0.5));
                bm[j]+=weight*tf*2.2/(tf+1.2*(0.25+0.75*terms[j].Values.Sum()/avgLength));
            }
        // Normalize against the full corpus before applying filters: filtering cannot alter scores.
        double maximum=bm.DefaultIfEmpty(0).Max();var matches=new List<Match>();
        for(int i=0;i<Jobs.Length;i++){
            var j=Jobs[i];if(req.RemoteOnly&&!j.Remote)continue;
            var matched=j.Required.Where(known.Contains).ToArray();var missing=j.Required.Where(s=>!known.Contains(s)).ToArray();
            double tfidf=Math.Clamp(Dot(vector,Vectors[i]),0,1),b=maximum>0?bm[i]/maximum:0,lsa=Math.Clamp(Dot(projected,Latent[i]),0,1);
            double skills=matched.Length/(double)j.Required.Length,exp=j.MinYears==0?1:Math.Min(1,req.YearsExperience/j.MinYears);
            // With no indexed words and no known skills, experience alone must not create matches.
            bool evidence=Dot(vector,vector)>1e-12||known.Count>0;
            double[] weighted=evidence?[0.4*b,0.2*lsa,0.3*skills,0.1*exp]:[0,0,0,0];
            double score=req.Method switch {"tfidf"=>tfidf,"bm25"=>b,"lsa"=>lsa,_=>weighted.Sum()};
            var shared=query.Keys.Where(terms[i].ContainsKey).OrderByDescending(t=>idf[vocab[t]]).ThenBy(t=>t,StringComparer.Ordinal).Take(8).ToArray();
            matches.Add(new(j,score,new(tfidf,b,lsa,skills,exp,weighted),matched,missing,missing.Select(s=>Skills.Single(x=>x.Id==s)).ToArray(),shared));
        }
        var ordered=matches.OrderByDescending(m=>m.Score).ThenBy(m=>m.Job.Id,StringComparer.Ordinal).Take(req.TopK).ToArray();watch.Stop();
        return new(req.Method,watch.Elapsed.TotalMilliseconds,detected,used,ordered,matches.Count,Notice);
    }
    public void Validate(RankRequest r){
        if(string.IsNullOrWhiteSpace(r.ResumeText)||r.ResumeText.Length>16000)throw new ArgumentException("Текст резюме має містити від 1 до 16000 символів.");
        if(!Methods.Contains(r.Method))throw new ArgumentException("Невідомий метод ранжування.");
        if(r.TopK is <1 or >100||!double.IsFinite(r.YearsExperience)||r.YearsExperience is <0 or >50)throw new ArgumentException("TopK: 1–100; досвід: 0–50 років.");
        if(r.ConfirmedSkills?.Any(s=>!Skills.Any(x=>x.Id==s))==true)throw new ArgumentException("Невідома навичка.");
    }
    public static Metrics Evaluate(string[] ranking,Dictionary<string,int> grades)
    {
        double Dcg(IEnumerable<int> a)=>a.Select((g,i)=>(Math.Pow(2,g)-1)/Math.Log2(i+2)).Sum();
        int total=grades.Count(x=>x.Value>=2);var labels=ranking.Select(id=>grades.GetValueOrDefault(id)).ToArray();
        double ideal=Dcg(grades.Values.OrderDescending().Take(10)),dcg=Dcg(labels.Take(10)),ap=0;int hits=0;
        for(int i=0;i<Math.Min(10,labels.Length);i++)if(labels[i]>=2){hits++;ap+=hits/(double)(i+1);}
        int first=Array.FindIndex(labels,g=>g>=2);
        return new(ideal>0?dcg/ideal:0,labels.Take(5).Count(g=>g>=2)/5.0,total>0?hits/(double)total:0,total>0?ap/Math.Min(total,10):0,first>=0?1.0/(first+1):0);
    }
    public object Benchmark()
    {
        var rows=new List<object>();var detail=new List<object>();
        foreach(string split in new[]{"development","validation","test"})foreach(string method in Methods){
            var measures=new List<Metrics>();var timings=new List<double>();
            foreach(var r in Resumes.Where(r=>r.Split==split)){
                var req=new RankRequest(r.Text,r.Years,method,100);var result=Rank(req);
                var m=Evaluate(result.Matches.Select(x=>x.Job.Id).ToArray(),Qrels[r.Id]);measures.Add(m);
                for(int rep=0;rep<12;rep++)timings.Add(Rank(req).ElapsedMs);
                detail.Add(new{resumeId=r.Id,split,method,metrics=m,top10=result.Matches.Take(10).Select(x=>x.Job.Id).ToArray()});
            }
            timings.Sort();rows.Add(new{split,method,profiles=measures.Count,ndcg10=measures.Average(x=>x.Ndcg10),precision5=measures.Average(x=>x.Precision5),recall10=measures.Average(x=>x.Recall10),map10=measures.Average(x=>x.Map10),mrr=measures.Average(x=>x.Mrr),medianMs=timings[timings.Count/2],p95Ms=timings[(int)Math.Ceiling(timings.Count*0.95)-1]});
        }
        return new{createdUtc=DateTime.UtcNow,runtime=System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,corpus=Jobs.Length,profiles=Resumes.Length,judgments=Qrels.Sum(x=>x.Value.Count),vocabulary=Vocabulary.Length,latentDimensions=Basis.Length,eigenResidual=EigenResidual,weights=new{bm25=.4,lsa=.2,skills=.3,experience=.1},timing="12 warm repetitions per profile; includes ranking/explanations, excludes startup/index, HTTP and UI. Environment-specific.",rows,detail,limitation="Авторська сценарна розмітка, не незалежна експертна оцінка. Синтетичний корпус; test: 6 профілів. Висновки не поширюються автоматично на реальні вакансії."};
    }
    public static (double[] Values,double[,] Vectors) SymmetricEigen(double[,] source)
    {
        int n=source.GetLength(0);var a=(double[,])source.Clone();var v=new double[n,n];for(int i=0;i<n;i++)v[i,i]=1;
        for(int iteration=0;iteration<100*n*n;iteration++){
            int p=0,q=1;double max=0;for(int i=0;i<n;i++)for(int j=i+1;j<n;j++)if(Math.Abs(a[i,j])>max){max=Math.Abs(a[i,j]);p=i;q=j;}
            if(max<1e-12)break;
            double phi=.5*Math.Atan2(2*a[p,q],a[q,q]-a[p,p]),c=Math.Cos(phi),s=Math.Sin(phi),app=a[p,p],aqq=a[q,q],apq=a[p,q];
            for(int i=0;i<n;i++)if(i!=p&&i!=q){double ip=a[i,p],iq=a[i,q];a[i,p]=a[p,i]=c*ip-s*iq;a[i,q]=a[q,i]=s*ip+c*iq;}
            a[p,p]=c*c*app-2*s*c*apq+s*s*aqq;a[q,q]=s*s*app+2*s*c*apq+c*c*aqq;a[p,q]=a[q,p]=0;
            for(int i=0;i<n;i++){double ip=v[i,p],iq=v[i,q];v[i,p]=c*ip-s*iq;v[i,q]=s*ip+c*iq;}
        }
        var order=Enumerable.Range(0,n).OrderByDescending(i=>a[i,i]).ToArray();var sorted=new double[n,n];for(int i=0;i<n;i++)for(int j=0;j<n;j++)sorted[i,j]=v[i,order[j]];
        return (order.Select(i=>a[i,i]).ToArray(),sorted);
    }
}
