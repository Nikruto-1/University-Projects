using System.Diagnostics;
namespace ImmuneProjection;
public static class Experiments
{
    public static ProjectionResult Compare(Dataset data,Options options,CancellationToken token=default)
    {
        options.Validate();var(trainIds,testIds)=Data.WineSplit();var rawTrain=trainIds.Select(i=>data.X[i]).ToArray();var scaler=Standardizer.Fit(rawTrain);var train=scaler.Transform(rawTrain);var test=scaler.Transform(testIds.Select(i=>data.X[i]).ToArray());var all=scaler.Transform(data.X);
        // Small unmeasured runs exercise both code paths before measured fits.
        _=Pca.Fit(train).Transform(test);var warm=ImmuneModel.Fit(train,options with{Epochs=1,Memory=12},777,token);_=new Sammon(warm.Cells,3,token).Transform(test.Take(2).ToArray(),token);
        var summaries=new List<ProjectionSummary>();
        foreach(string method in new[]{"PCA","aiNet-Sammon"})
        {
            var runs=new List<ProjectionRun>();
            for(int repeat=0;repeat<options.Repeats;repeat++)
            {
                token.ThrowIfCancellationRequested();int seed=options.Seed+repeat;var clock=Stopwatch.StartNew();double fitTime,transformTime;double[][] testCoordinates,coordinates,prototypes=[],prototypeCoordinates=[];Epoch[] learning=[];double[] stress=[],ratios=[];int cells=0;
                if(method=="PCA")
                {
                    var pca=Pca.Fit(train);clock.Stop();fitTime=clock.Elapsed.TotalMilliseconds;clock.Restart();testCoordinates=pca.Transform(test);clock.Stop();transformTime=clock.Elapsed.TotalMilliseconds;coordinates=pca.Transform(all);ratios=pca.Ratios;
                }
                else
                {
                    var immune=ImmuneModel.Fit(train,options,seed,token);var mapping=new Sammon(immune.Cells,options.MappingSteps,token);clock.Stop();fitTime=clock.Elapsed.TotalMilliseconds;
                    clock.Restart();testCoordinates=mapping.Transform(test,token);clock.Stop();transformTime=clock.Elapsed.TotalMilliseconds;
                    coordinates=mapping.Transform(all,token);prototypes=immune.Cells;prototypeCoordinates=mapping.Coordinates;learning=immune.History;stress=mapping.History.ToArray();cells=prototypes.Length;
                }
                var quality=Linear.Quality(test,testCoordinates);runs.Add(new(method,seed,fitTime,transformTime,quality,coordinates,prototypes,prototypeCoordinates,learning,stress,ratios,cells));
            }
            summaries.Add(new(method,runs.Average(r=>r.Quality.Stress),Linear.Sd(runs.Select(r=>r.Quality.Stress)),runs.Average(r=>r.Quality.Trustworthiness),Linear.Sd(runs.Select(r=>r.Quality.Trustworthiness)),runs.Average(r=>r.Quality.NeighborRecall),runs.Average(r=>r.FitMilliseconds),runs.Average(r=>r.TransformMilliseconds),runs.ToArray()));
        }
        return new(options,13,2,trainIds,testIds,data.Labels,data.X,data.Features,scaler.Mean,scaler.Scale,summaries.ToArray(),Data.WineSha,"Fixed feature-only split seed9: 124 train / 54 holdout. Scaler, PCA, immune prototypes and landmark mapping fit on train only. Cultivar labels are display-only. Holdout points transform independently against frozen landmarks. Stress uses a post-hoc scalar alignment for metric evaluation only. Times exclude common scaling, quality metrics, full-display projection, HTTP and rendering; aiNet fit includes Sammon fit. PCA is deterministic across repeated seeds. aiNet learns prototypes, Sammon supplies the explicit nonlinear two-coordinate readout; no standalone aiNet feature projection is claimed.");
    }
    public static StudyRow[] Study(Dataset data,Options options,CancellationToken token=default)
    {
        options.Validate();var rows=new List<StudyRow>();
        foreach(string parameter in new[]{"suppression","memory","mutation"})
        foreach(double value in parameter switch{"suppression"=>new[]{.4,.9,1.6},"memory"=>new[]{16d,32d,48d},_=>new[]{.05,.15,.3}})
        {
            var changed=parameter switch{"suppression"=>options with{Suppression=value,Repeats=3},"memory"=>options with{Memory=(int)value,Repeats=3},_=>options with{Mutation=value,Repeats=3}};
            var result=Compare(data,changed,token);var method=result.Methods[1];rows.Add(new(parameter,value,3,method.MeanStress,method.SdStress,method.MeanTrustworthiness,method.MeanNeighborRecall,method.MeanFitMilliseconds,method.Runs.Average(r=>r.Cells)));
        }
        return rows.ToArray();
    }
}
