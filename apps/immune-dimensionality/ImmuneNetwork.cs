namespace ImmuneProjection;
public sealed record ImmuneModel(double[][] Cells,Epoch[] History)
{
    public static ImmuneModel Fit(double[][] train,Options options,int seed,CancellationToken token=default)
    {
        var random=new RandomSource((uint)seed);int d=train[0].Length;
        var network=Enumerable.Range(0,Math.Min(12,options.Memory)).Select(_=>train[random.Int(train.Length)].Select(v=>v+.05*random.Normal()).ToArray()).ToArray();
        var history=new List<Epoch>();
        double Error(double[] cell)=>train.Min(x=>Linear.Squared(x,cell));
        Epoch Snapshot(int epoch,int clones,int suppressed,int capped)
        {var errors=train.Select(x=>network.Min(c=>Linear.Squared(x,c))).ToArray();return new(epoch,network.Length,clones,suppressed,capped,errors.Average(e=>1/(1+Math.Sqrt(e))),Math.Sqrt(errors.Average()));}
        history.Add(Snapshot(0,0,0,0));
        for(int epoch=1;epoch<=options.Epochs;epoch++)
        {
            token.ThrowIfCancellationRequested();var memory=new List<double[]>(network);var ids=Enumerable.Range(0,train.Length).ToArray();random.Shuffle(ids);int cloneCount=0;
            foreach(int id in ids)
            {
                var antigen=train[id];var selected=network.OrderBy(c=>Linear.Squared(c,antigen)).Take(3).ToArray();var best=selected[0].ToArray();double bestDistance=Linear.Squared(best,antigen);
                foreach(var parent in selected)
                {
                    double affinity=1/(1+Linear.Distance(parent,antigen));
                    for(int c=0;c<options.Clones;c++)
                    {
                        double attraction=.25+.5*random.Next();var clone=new double[d];
                        for(int j=0;j<d;j++)clone[j]=parent[j]+attraction*(antigen[j]-parent[j])+options.Mutation*(1-affinity)*random.Normal();
                        cloneCount++;double distance=Linear.Squared(clone,antigen);if(distance<bestDistance){best=clone;bestDistance=distance;}
                    }
                }
                memory.Add(best);
            }
            // Affinity selection and explicit pairwise network suppression.
            var ranked=memory.Select(cell=>(Cell:cell,Error:Error(cell))).OrderBy(x=>x.Error).ToArray();var retained=new List<(double[] Cell,double Error)>();int suppressed=0;
            foreach(var item in ranked)
            {
                if(retained.Any(other=>Linear.Squared(item.Cell,other.Cell)<options.Suppression*options.Suppression)){suppressed++;continue;}
                retained.Add(item);
            }
            int capped=Math.Max(0,retained.Count-options.Memory);
            // A documented resource limit: farthest-first diversity chooses the remaining slots.
            var bounded=new List<(double[] Cell,double Error)> {retained[0]};retained.RemoveAt(0);
            while(bounded.Count<options.Memory&&retained.Count>0)
            {
                int next=Enumerable.Range(0,retained.Count).MaxBy(i=>bounded.Min(other=>Linear.Squared(retained[i].Cell,other.Cell))/(1+retained[i].Error));bounded.Add(retained[next]);retained.RemoveAt(next);
            }
            network=bounded.Select(x=>x.Cell.ToArray()).ToArray();if(network.Length<3)throw new ArgumentException("Suppression leaves fewer than three prototypes. Reduce the suppression radius.");
            history.Add(Snapshot(epoch,cloneCount,suppressed,capped));
        }
        return new(network,history.ToArray());
    }
}
