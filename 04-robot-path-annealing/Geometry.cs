namespace RobotPathAnnealing;

public static class Geometry
{
    public static bool Intersects(V3 a,V3 b,Obstacle box)
    {
        double lo=0,hi=1;
        for(int axis=0;axis<3;axis++)
        {
            double x=a.At(axis),d=b.At(axis)-x,min=box.Min.At(axis),max=box.Max.At(axis);
            if(Math.Abs(d)<1e-14){if(x<min||x>max)return false;continue;}
            double t1=(min-x)/d,t2=(max-x)/d;
            if(t1>t2)(t1,t2)=(t2,t1);
            lo=Math.Max(lo,t1);hi=Math.Min(hi,t2);if(lo>hi)return false;
        }
        return true; // Contact is a collision, including at segment endpoints.
    }
    // Squared distance to an AABB is piecewise quadratic along a segment.
    // The breakpoints are crossings of the six face planes, not sampled points.
    public static double SegmentDistance(V3 a,V3 b,Obstacle box)
    {
        Span<double> cuts=stackalloc double[8];int count=2;cuts[0]=0;cuts[1]=1;
        var d=b-a;
        for(int k=0;k<3;k++)
        {
            if(Math.Abs(d.At(k))<1e-14)continue;
            for(int side=0;side<2;side++)
            {double plane=side==0?box.Min.At(k):box.Max.At(k);double t=(plane-a.At(k))/d.At(k);if(t>0&&t<1)cuts[count++]=t;}
        }
        cuts[..count].Sort();double best=double.PositiveInfinity;
        double Squared(double t)
        {
            double total=0;for(int k=0;k<3;k++){double x=a.At(k)+d.At(k)*t,q=Math.Max(box.Min.At(k)-x,Math.Max(0,x-box.Max.At(k)));total+=q*q;}return total;
        }
        for(int i=0;i<count-1;i++)
        {
            double left=cuts[i],right=cuts[i+1],mid=(left+right)/2,A=0,B=0;
            for(int k=0;k<3;k++)
            {
                double x=a.At(k)+d.At(k)*mid,edge=x<box.Min.At(k)?box.Min.At(k):x>box.Max.At(k)?box.Max.At(k):double.NaN;
                if(double.IsNaN(edge))continue;double offset=a.At(k)-edge;A+=d.At(k)*d.At(k);B+=d.At(k)*offset;
            }
            double t=A>0?Math.Clamp(-B/A,left,right):left;
            best=Math.Min(best,Math.Min(Squared(left),Math.Min(Squared(right),Squared(t))));
        }
        return Math.Sqrt(best);
    }
    public static Fitness Evaluate(V3[] route,Options options)
    {
        double length=0,penalty=0,clearance=double.PositiveInfinity;int collisions=0;bool bounds=true;
        foreach(var p in route)for(int k=0;k<3;k++)if(!double.IsFinite(p.At(k))||p.At(k)<options.Radius||p.At(k)>World.Size.At(k)-options.Radius)bounds=false;
        var boxes=World.Obstacles.Select(o=>o.Inflate(options.Radius)).ToArray();
        for(int i=1;i<route.Length;i++)
        {
            double distance=(route[i]-route[i-1]).Norm;length+=distance;
            foreach(var box in boxes)
            {
                if(Intersects(route[i-1],route[i],box))collisions++;
                double gap=SegmentDistance(route[i-1],route[i],box);clearance=Math.Min(clearance,gap);
                double close=Math.Max(0,1-gap/options.Clearance);penalty+=distance*close*close;
            }
        }
        return new(length,penalty,length+options.ProximityWeight*penalty,collisions,clearance,bounds);
    }
    public static Reference GridReference(double radius)
    {
        // Exact Dijkstra on this finite 26-neighbour lattice, NOT an exact continuous optimum.
        const int nx=19,ny=13,nz=7,n=nx*ny*nz;
        int Id(int x,int y,int z)=>(x-1)*ny*nz+(y-1)*nz+(z-1);
        V3 Point(int id)=>new(id/(ny*nz)+1,id/nz%ny+1,id%nz+1);
        var boxes=World.Obstacles.Select(o=>o.Inflate(radius)).ToArray();
        var valid=Enumerable.Range(0,n).Select(i=>!boxes.Any(b=>Intersects(Point(i),Point(i),b))).ToArray();
        int start=Id(1,1,1),end=Id(19,13,7);double[] distances=Enumerable.Repeat(double.PositiveInfinity,n).ToArray();int[] parents=Enumerable.Repeat(-1,n).ToArray();
        var queue=new PriorityQueue<int,double>();distances[start]=0;queue.Enqueue(start,0);
        while(queue.TryDequeue(out int node,out double cost))
        {
            if(cost>distances[node]+1e-12)continue;if(node==end)break;var a=Point(node);
            for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++)for(int dz=-1;dz<=1;dz++)
            {
                if(dx==0&&dy==0&&dz==0)continue;int x=(int)a.X+dx,y=(int)a.Y+dy,z=(int)a.Z+dz;
                if(x<1||x>nx||y<1||y>ny||z<1||z>nz)continue;int next=Id(x,y,z);if(!valid[next])continue;
                var b=Point(next);if(boxes.Any(box=>Intersects(a,b,box)))continue;
                double value=cost+(b-a).Norm;if(value>=distances[next]-1e-12)continue;distances[next]=value;parents[next]=node;queue.Enqueue(next,value);
            }
        }
        if(!double.IsFinite(distances[end]))throw new ArgumentException("No safe path in the reference grid.");
        var path=new List<V3>();for(int node=end;node!=-1;node=parents[node])path.Add(Point(node));path.Reverse();
        return new(path.ToArray(),distances[end],valid.Count(v=>v),"Dijkstra, unit lattice, 26 neighbours; length only; exact on this graph, not the continuous domain or the penalized objective");
    }
}
