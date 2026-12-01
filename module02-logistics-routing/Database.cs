using DuckDB.NET.Data;
using System.Globalization;
namespace LogisticsRouting;

public static class Database
{
    public static readonly string[] Queries=["SELECT id,name,x,y,capacity,shift_end FROM warehouses ORDER BY id DESC", "SELECT id,name,x,y,demand,ready,due,service,priority FROM deliveries ORDER BY id", "SELECT from_id,to_id,km,minutes FROM distances ORDER BY from_id,to_id"];
    public static void Prepare(string sql,string path)
    {
        if(File.Exists(path)) throw new ArgumentException("Database already exists. Use another output path to preserve it.");
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        using var c=new DuckDBConnection("DataSource="+path);c.Open();using var cmd=c.CreateCommand();cmd.CommandText=File.ReadAllText(sql);cmd.ExecuteNonQuery();
    }
    public static Scenario Load(string sql,Options options,string? database=null)
    {
        options.Validate();using var c=new DuckDBConnection(database is null?"DataSource=:memory:":"DataSource="+database);c.Open();
        if(database is null){using var setup=c.CreateCommand();setup.CommandText=File.ReadAllText(sql);setup.ExecuteNonQuery();}
        double D(object v)=>Convert.ToDouble(v,CultureInfo.InvariantCulture);int I(object v)=>Convert.ToInt32(v,CultureInfo.InvariantCulture);
        var depots=new List<Depot>();var deliveries=new List<Delivery>();var edges=new List<Edge>();
        using(var cmd=c.CreateCommand()){cmd.CommandText=Queries[0];using var r=cmd.ExecuteReader();while(r.Read())depots.Add(new(I(r[0]),(string)r[1],D(r[2]),D(r[3]),options.Capacity,D(r[5])));}
        using(var cmd=c.CreateCommand()){cmd.CommandText=Queries[1];using var r=cmd.ExecuteReader();while(r.Read())if(deliveries.Count<options.Deliveries)deliveries.Add(new(I(r[0]),(string)r[1],D(r[2]),D(r[3]),D(r[4]),D(r[5]),D(r[5])+(D(r[6])-D(r[5]))*options.WindowScale,D(r[7]),I(r[8])));}
        using(var cmd=c.CreateCommand()){cmd.CommandText=Queries[2];using var r=cmd.ExecuteReader();while(r.Read())edges.Add(new(I(r[0]),I(r[1]),D(r[2]),D(r[3])*options.Traffic));}
        var s=new Scenario(depots.ToArray(),deliveries.ToArray(),edges.Where(e=>(e.From<0||deliveries.Any(d=>d.Id==e.From))&&(e.To<0||deliveries.Any(d=>d.Id==e.To))).ToArray());Validate(s);return s;
    }
    public static void Validate(Scenario s)
    {
        if(s.Depots.Length!=2||s.Deliveries.Length is <4 or >9)throw new ArgumentException("Exactly two warehouses and 4–9 deliveries are supported.");
        var ids=s.Depots.Select(x=>x.Id).Concat(s.Deliveries.Select(x=>x.Id)).ToArray();if(ids.Distinct().Count()!=ids.Length)throw new ArgumentException("Duplicate location IDs.");
        if(s.Depots.Any(d=>!double.IsFinite(d.X)||!double.IsFinite(d.Y))||s.Deliveries.Any(d=>!double.IsFinite(d.X)||!double.IsFinite(d.Y))||s.Distances.Length!=ids.Length*ids.Length)throw new ArgumentException("Invalid coordinates or matrix dimensions.");
        if(s.Depots.Any(d=>d.Id>=0||!double.IsFinite(d.Capacity)||d.Capacity<=0||!double.IsFinite(d.ShiftEnd)||d.ShiftEnd<=0)||s.Deliveries.Any(d=>d.Id<=0||!double.IsFinite(d.Demand)||d.Demand<=0||!double.IsFinite(d.Ready)||!double.IsFinite(d.Due)||d.Ready<0||d.Due<d.Ready||!double.IsFinite(d.Service)||d.Service<0||d.Priority is <1 or >3))throw new ArgumentException("Invalid warehouse or delivery.");
        foreach(var id in ids)foreach(var other in ids){var e=s.Distances.Where(e=>e.From==id&&e.To==other).ToArray();if(e.Length!=1||!double.IsFinite(e[0].Km)||!double.IsFinite(e[0].Minutes)||e[0].Km<0||e[0].Minutes<0||(id==other&&(e[0].Km!=0||e[0].Minutes!=0)))throw new ArgumentException("Distance matrix must be complete, unique, finite and nonnegative, with a zero diagonal.");}
    }
}
