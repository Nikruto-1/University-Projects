using System.Diagnostics;
namespace ImmuneProjection;
public sealed record Confusion(int TN,int FP,int FN,int TP);
public sealed record RocPoint(double Fpr,double Tpr);
public sealed record Classification(string Method,double Accuracy,double Precision,double Recall,double F1,double Auc,double Milliseconds,int Cells,Confusion Confusion,RocPoint[] Roc,int[] Predictions,double[] Scores);
public static class HandoutExample
{
    public static Classification Metrics(string method,int[] truth,int[] predicted,double[] scores,double milliseconds=0,int cells=0)
    {
        int tn=0,fp=0,fn=0,tp=0;for(int i=0;i<truth.Length;i++){if(truth[i]==1){if(predicted[i]==1)tp++;else fn++;}else{if(predicted[i]==1)fp++;else tn++;}}
        double precision=tp+fp>0?tp/(double)(tp+fp):0,recall=tp+fn>0?tp/(double)(tp+fn):0;
        var points=new List<RocPoint>{new(0,0)};int pos=truth.Count(x=>x==1),neg=truth.Length-pos;int tpCurve=0,fpCurve=0;
        foreach(var group in Enumerable.Range(0,truth.Length).OrderByDescending(i=>scores[i]).GroupBy(i=>scores[i])){foreach(int i in group){if(truth[i]==1)tpCurve++;else fpCurve++;}points.Add(new(fpCurve/(double)neg,tpCurve/(double)pos));}
        double auc=0;for(int i=1;i<points.Count;i++)auc+=(points[i].Fpr-points[i-1].Fpr)*(points[i].Tpr+points[i-1].Tpr)/2;
        return new(method,(tp+tn)/(double)truth.Length,precision,recall,precision+recall>0?2*precision*recall/(precision+recall):0,auc,milliseconds,cells,new(tn,fp,fn,tp),points.ToArray(),predicted,scores);
    }
    public static object Run(string root,int seed=9,bool sourceScaler=false,CancellationToken token=default)
    {
        var data=Data.Transactions(root);var(trainIds,testIds)=Data.ExampleSplit(root);var rawTrain=trainIds.Select(i=>data.X[i]).ToArray();var scaler=Standardizer.Fit(sourceScaler?data.X:rawTrain);var train=scaler.Transform(rawTrain);var test=scaler.Transform(testIds.Select(i=>data.X[i]).ToArray());var labels=trainIds.Select(i=>data.Labels[i]).ToArray();var truth=testIds.Select(i=>data.Labels[i]).ToArray();var normal=train.Where((_,i)=>labels[i]==0).ToArray();var anomalies=train.Where((_,i)=>labels[i]==1).ToArray();var results=new List<Classification>();
        foreach(string method in new[]{"NSA","CSA","source-AIN"})
        {
            token.ThrowIfCancellationRequested();var random=new RandomSource((uint)seed);var clock=Stopwatch.StartNew();var cells=new List<double[]>();
            if(method=="NSA")
            {
                var min=Enumerable.Range(0,5).Select(j=>normal.Min(row=>row[j])-1).ToArray();var max=Enumerable.Range(0,5).Select(j=>normal.Max(row=>row[j])+1).ToArray();
                for(int attempts=0;attempts<15000&&cells.Count<150;attempts++){var cell=Enumerable.Range(0,5).Select(j=>min[j]+random.Next()*(max[j]-min[j])).ToArray();if(normal.All(row=>Linear.Distance(cell,row)>=.12))cells.Add(cell);}
            }
            else if(method=="CSA")
            {
                cells=Enumerable.Range(0,60).Select(_=>Enumerable.Range(0,5).Select(_=>random.Normal()).ToArray()).ToList();
                for(int generation=0;generation<25;generation++)
                {
                    token.ThrowIfCancellationRequested();var ranked=cells.Select(cell=>(Cell:cell,Affinity:anomalies.Average(a=>1/(1+Linear.Distance(cell,a))))).OrderByDescending(x=>x.Affinity).Take(30);var next=new List<double[]>();
                    foreach(var item in ranked){next.Add(item.Cell);for(int clone=0;clone<8;clone++)next.Add(item.Cell.Select(v=>v+.15*(1-item.Affinity)*random.Normal()).ToArray());}
                    // Preserve the handout's list truncation, rather than silently changing its CSA.
                    while(next.Count<60)next.Add(Enumerable.Range(0,5).Select(_=>random.Normal()).ToArray());cells=next.Take(60).ToList();
                }
            }
            else
            {
                cells=Enumerable.Range(0,50).Select(_=>Enumerable.Range(0,5).Select(_=>random.Normal()).ToArray()).ToList();
                for(int iteration=0;iteration<20;iteration++)
                {
                    token.ThrowIfCancellationRequested();var next=new List<double[]>();
                    foreach(var cell in cells)
                    {
                        double stimulation=anomalies.Average(a=>1/(1+Linear.Distance(cell,a)));var other=cells.Where(c=>!c.SequenceEqual(cell)).ToArray();double suppression=other.Length>0?other.Average(c=>1/(1+Linear.Distance(cell,c))):0;
                        if(stimulation>.35&&suppression<.65){next.Add(cell);for(int c=0;c<Math.Max(1,(int)(stimulation*5));c++)next.Add(cell.Select(v=>v+.12*random.Normal()).ToArray());}
                    }
                    while(next.Count<50)next.Add(Enumerable.Range(0,5).Select(_=>random.Normal()).ToArray());
                    cells=next.Count>50?next.OrderByDescending(cell=>anomalies.Average(a=>1/(1+Linear.Distance(cell,a)))).Take(50).ToList():next;
                }
            }
            var scores=test.Select(row=>method=="NSA"?-cells.Min(c=>Linear.Distance(row,c)):cells.Max(c=>1/(1+Linear.Distance(row,c)))).ToArray();double threshold=method=="NSA"?-.18:method=="CSA"?.7:.65;var predictions=scores.Select(score=>score>threshold?1:0).ToArray();clock.Stop();results.Add(Metrics(method,truth,predictions,scores,clock.Elapsed.TotalMilliseconds,cells.Count));
        }
        return new{seed,protocol=sourceScaler?"source-full-scaler (test-statistic leakage; educational reproduction only)":"train-only-scaler (corrected holdout)",records=1000,features=data.Features,normal=800,fraud=200,train=trainIds.Length,test=testIds.Length,trainNormal=normal.Length,trainFraud=anomalies.Length,testNormal=truth.Count(x=>x==0),testFraud=truth.Count(x=>x==1),trainIds,testIds,testLabels=truth,scalerMean=scaler.Mean,results,notes="Exact NumPy seed42 raw rows and source stratified split; C# xorshift seed controls detectors, not an identical NumPy random stream. NSA trains on normal rows; CSA/source-AIN also use fraud labels, so their information budgets differ. Thresholds are the supplied fixed values, not tuned on holdout. CSA preserves the source's order-based population truncation. Gaussian synthetic records are not real bank transactions. ROC/AUC use continuous scores; zero-denominator precision/recall/F1 are reported as zero, not hidden."};
    }
}
