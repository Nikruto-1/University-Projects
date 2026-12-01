namespace RetailBehavior;
public static class ExampleNetwork
{
 public static object Train()
 {
  // Two categorical inputs -> separate2D embeddings -> concatenation ->16 ReLU -> linear rating.
  var rng=new Random(42);double[] Randoms(int n)=>Enumerable.Range(0,n).Select(_=>(rng.NextDouble()-.5)*.2).ToArray();
  var users=Enumerable.Range(0,4).Select(_=>Randoms(2)).ToArray();var items=Enumerable.Range(0,5).Select(_=>Randoms(2)).ToArray();var hidden=Enumerable.Range(0,16).Select(_=>Randoms(4)).ToArray();var bias=Enumerable.Repeat(.1,16).ToArray();var output=Randoms(16);double intercept=0;
  (int U,int I,double Y)[] rows=[(0,0,5),(0,1,4),(1,2,3),(1,3,4),(2,0,2),(2,4,5),(3,3,4),(3,4,4)];
  double Forward(int u,int i,out double[] x,out double[] z,out double[] h){var input=new double[]{users[u][0],users[u][1],items[i][0],items[i][1]};x=input;z=hidden.Select((w,j)=>Linear.Dot(w,input)+bias[j]).ToArray();h=z.Select(v=>Math.Max(0,v)).ToArray();return intercept+Linear.Dot(output,h);}
  double Mse()=>rows.Average(r=>Math.Pow(Forward(r.U,r.I,out _,out _,out _)-r.Y,2));
  var initial=Mse();var loss=new List<double>{initial};
  for(var epoch=0;epoch<500;epoch++)
  {
   foreach(var row in rows)
   {
    var prediction=Forward(row.U,row.I,out var x,out var z,out var h);var delta=2*(prediction-row.Y);var inputGrad=new double[4];var dh=new double[16];for(var j=0;j<16;j++){dh[j]=z[j]>0?delta*output[j]:0;for(var k=0;k<4;k++)inputGrad[k]+=dh[j]*hidden[j][k];}
    for(var j=0;j<16;j++){output[j]-=.01*delta*h[j];bias[j]-=.01*dh[j];for(var k=0;k<4;k++)hidden[j][k]-=.01*dh[j]*x[k];}
    intercept-=.01*delta;for(var k=0;k<2;k++){users[row.U][k]-=.01*inputGrad[k];items[row.I][k]-=.01*inputGrad[k+2];}
   }
   if((epoch+1)%50==0)loss.Add(Mse());
  }
  return new{initialMse=initial,finalMse=Mse(),losses=loss,examples=rows.Select(r=>new{user=r.U,item=r.I,actual=r.Y,prediction=Forward(r.U,r.I,out _,out _,out _)}),note="Concrete8-rating functionality demo, no generalisation claim; corrected two-input embedding/MLP, SGD instead of TensorFlow Adam."};
 }
}
