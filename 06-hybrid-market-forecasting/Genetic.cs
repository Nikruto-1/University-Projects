namespace HybridMarketForecast;
public sealed record SearchResult(double[] Genes,double Score,FitTrace[] History);
public static class Genetic
{
 public static SearchResult Search(Func<double[],double> loss,double[] low,double[] high,int population,int generations,int seed,CancellationToken token,bool sourceMode=false,double crossover=.7,double mutation=.2,bool bits=false)
 {
  var r=new RandomSource((uint)seed);double[] Create()=>low.Select((l,i)=>bits?r.Int(2):l+(high[i]-l)*r.Next()).ToArray();var genes=Enumerable.Range(0,population).Select(_=>Create()).ToArray();var scores=genes.Select(loss).ToArray();var best=(double[])genes[Array.IndexOf(scores,scores.Min())].Clone();double score=scores.Min();var history=new List<FitTrace>{new(0,score)};
  int Pick(){int k=r.Int(population);for(int i=1;i<3;i++){int j=r.Int(population);if(scores[j]<scores[k])k=j;}return k;}
  for(int t=0;t<generations;t++)
  {
   token.ThrowIfCancellationRequested();var next=new double[population][];for(int k=0;k<population;k++)next[k]=(double[])genes[Pick()].Clone();
   for(int k=0;k+1<population;k+=2)if(r.Next()<crossover)
   {
    if(bits){int a=1+r.Int(low.Length),b=1+r.Int(low.Length-1);if(b>=a)b++;else(a,b)=(b,a);for(int j=a;j<b;j++)(next[k][j],next[k+1][j])=(next[k+1][j],next[k][j]);}
    else for(int j=0;j<low.Length;j++){double gamma=sourceMode?-.5+2*r.Next():r.Next(),a=next[k][j],b=next[k+1][j];next[k][j]=(1-gamma)*a+gamma*b;next[k+1][j]=gamma*a+(1-gamma)*b;}
   }
   for(int k=0;k<population;k++)if(r.Next()<mutation)for(int j=0;j<low.Length;j++)if(r.Next()<.2)next[k][j]=bits?1-next[k][j]:next[k][j]+(sourceMode?.2:.12*(high[j]-low[j]))*r.Normal();
   if(!sourceMode)for(int k=0;k<population;k++)for(int j=0;j<low.Length;j++)next[k][j]=Math.Clamp(next[k][j],low[j],high[j]);
   if(!sourceMode)next[0]=(double[])best.Clone();genes=next;scores=genes.Select(loss).ToArray();int winner=Array.IndexOf(scores,scores.Min());if(scores[winner]<score){score=scores[winner];best=(double[])genes[winner].Clone();}history.Add(new(t+1,score));
  }
  return new(best,score,history.ToArray());
 }
}
