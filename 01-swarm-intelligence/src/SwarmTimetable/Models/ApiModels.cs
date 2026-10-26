namespace SwarmTimetable.Web;

public class RunRequest
{
    public string Algorithm { get; set; } = "cuckoo";
    public int Agents { get; set; } = 50;
    public int Iterations { get; set; } = 80;
    public int Seed { get; set; } = 0;
    public double W { get; set; } = 0.7;
    public double C1 { get; set; } = 1.4;
    public double C2 { get; set; } = 1.4;
    public int Limit { get; set; } = 20;
    public double Pa { get; set; } = 0.35;
    public double Lambda { get; set; } = 1.5;
}

public class CompareRequest : RunRequest
{
    public int Repeats { get; set; } = 5;
}
