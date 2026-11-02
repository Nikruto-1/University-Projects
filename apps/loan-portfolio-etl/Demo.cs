namespace LoanPortfolioEtl;
public static class Demo
{
    public static Dictionary<string,string> Generate(int count = 120, int seed = 9)
    {
        if (count < 10 || count > 300) throw new ArgumentException("Demo clients must be between 10 and 300.");
        var random = new Random(seed);
        Region[] regions = [new(1,"Odesa"),new(2,"Kyiv"),new(3,"Lviv"),new(4,"Dnipro")];
        var clients = new List<Client>(); var loans = new List<Loan>(); var payments = new List<Payment>(); var history = new List<History>();
        for (int i = 1; i <= count; i++)
        {
            clients.Add(new(i, 1+(i-1)%4, i%9==0 ? null : random.Next(12,61)*1000, i%13==0 ? null : random.Next(0,7)*1000));
            history.Add(new(i,i,new(2026,1,1),24,i%7));
            for (int j = 0; j < 2; j++)
            {
                int id = loans.Count+1, term = new[]{12,18,24,36}[random.Next(4)];
                decimal principal = random.Next(20,151)*1000, monthly = decimal.Round(principal/term*1.12m,2);
                var issued = new DateOnly(2026,1,1).AddMonths(random.Next(0,4));
                loans.Add(new(id,i,principal,term,monthly,issued));
                for (int k = 1; k <= Math.Min(term,12); k++)
                {
                    var due = issued.AddMonths(k); decimal paid = 0; DateOnly? when = null;
                    if (due < new DateOnly(2026,10,31))
                    {
                        int outcome = random.Next(100);
                        if (outcome<76) { paid=monthly; when=due.AddDays(random.Next(-3,4)); }
                        else if(outcome<87) { paid=decimal.Round(monthly*.5m,2); when=due.AddDays(8); }
                    }
                    payments.Add(new(payments.Count+1,id,due,monthly,paid,when));
                }
            }
        }
        // Deliberate quality defects for a reproducible cleansing demonstration.
        clients.Add(clients[0]); clients.Add(new(count+1,999,25000,1000));
        loans.Add(new(loans.Count+1,99999,10000,12,1000,new(2026,1,1)));
        payments.Add(new(payments.Count+1,99999,new(2026,9,1),1000,0,null));
        history.Add(new(history.Count+1,1,new(2027,1,1),24,24));
        return new() { ["regions.json"]=Codec.Encode(regions), ["clients.json"]=Codec.Encode(clients), ["loans.json"]=Codec.Encode(loans), ["payments.json"]=Codec.Encode(payments), ["credit_history.json"]=Codec.Encode(history) };
    }
}
