namespace RobotPathAnnealing;

public static class HandoutExample
{
    // Exactly np.random.RandomState(42).rand(10,2)*100 from the supplied example.
    public static readonly V3[] Cities=[new(37.454011884736246,95.07143064099162,0),new(73.1993941811405,59.86584841970366,0),new(15.601864044243651,15.599452033620265,0),new(5.8083612168199465,86.61761457749351,0),new(60.11150117432088,70.80725777960456,0),new(2.0584494295802447,96.99098521619943,0),new(83.24426408004217,21.233911067827616,0),new(18.182496720710063,18.34045098534338,0),new(30.42422429595377,52.475643163223786,0),new(43.194501864211574,29.122914019804192,0)];
    public static double Length(int[] route){double sum=0;for(int i=0;i<route.Length;i++)sum+=(Cities[route[i]]-Cities[route[(i+1)%route.Length]]).Norm;return sum;}
    public static double Exact()
    {
        int n=Cities.Length,states=1<<(n-1);var dp=new double[states,n];
        for(int s=0;s<states;s++)for(int j=0;j<n;j++)dp[s,j]=double.PositiveInfinity;dp[0,0]=0;
        for(int mask=0;mask<states;mask++)for(int last=0;last<n;last++)
        {
            if(!double.IsFinite(dp[mask,last]))continue;
            for(int next=1;next<n;next++)if((mask&(1<<(next-1)))==0){int value=mask|(1<<(next-1));dp[value,next]=Math.Min(dp[value,next],dp[mask,last]+(Cities[next]-Cities[last]).Norm);}
        }
        return Enumerable.Range(1,n-1).Min(j=>dp[states-1,j]+(Cities[j]-Cities[0]).Norm);
    }
    public static object Run(int seed=9)
    {
        var shuffle=new RandomSource((uint)seed);int[] initial=Enumerable.Range(0,10).ToArray();
        for(int i=9;i>0;i--){int j=shuffle.Int(i+1);(initial[i],initial[j])=(initial[j],initial[i]);}
        object Solve(bool adaptive)
        {
            var random=new RandomSource((uint)(seed+100));var route=initial.ToArray();var best=route.ToArray();double current=Length(route),bestLength=current,temperature=1000;int stale=0,iterations=0,worse=0,halvings=0;var history=new List<object>();
            for(int i=0;i<10000;i++)
            {
                var candidate=route.ToArray();int a=random.Int(10),b=random.Int(9);if(b>=a)b++;(candidate[a],candidate[b])=(candidate[b],candidate[a]);
                double value=Length(candidate),delta=value-current;
                if(delta<0||random.Next()<Search.Probability(delta,temperature)){if(delta>0)worse++;route=candidate;current=value;}
                if(current<bestLength){best=route.ToArray();bestLength=current;stale=0;}else stale++;
                iterations=i+1;if(i%10==0)history.Add(new{iteration=iterations,bestLength,temperature});
                if(adaptive&&stale>200){temperature/=2;stale=0;halvings++;}else temperature*=.995;
                if(temperature<1)break;
            }
            return new{algorithm=adaptive?"handout-adaptive":"classic",route=best,length=bestLength,iterations,acceptedWorse=worse,extraHalvings=halvings,finalTemperature=temperature,history};
        }
        return new{cities=Cities,initialRoute=initial,initialLength=Length(initial),exactLength=Exact(),seed,randomGenerator="xorshift32-v1 for route and transitions; NumPy MT19937 seed42 coordinates retained",classic=Solve(false),adaptive=Solve(true),correction="The supplied adaptive code T/=2 accelerates cooling. It does not slow cooling or reheat. Python random was not seeded in the handout; C# adds an explicit seed, so identical numeric tours are not claimed."};
    }
}
