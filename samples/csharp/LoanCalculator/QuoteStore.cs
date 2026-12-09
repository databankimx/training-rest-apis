namespace LoanCalculator;

// The in-memory quote store for the resource design (Chapter 7). Quotes are lost when the program stops.
public sealed record Quote(string Id, decimal Amount, decimal AnnualRate, int TermMonths, decimal MonthlyPayment);

// Every method takes the lock, because ASP.NET Core can run requests at the same time (Chapter 7 explains why).
public sealed class QuoteStore
{
    private readonly Dictionary<string, Quote> _quotes = new();
    private readonly object _lock = new();

    public Quote Create(decimal amount, decimal annualRate, int termMonths)
    {
        var quote = new Quote(Guid.NewGuid().ToString(), amount, annualRate, termMonths,
            Payment.MonthlyPaymentFor(amount, annualRate, termMonths));
        lock (_lock)
        {
            _quotes[quote.Id] = quote;
        }
        return quote;
    }

    public Quote? Get(string id)
    {
        lock (_lock)
        {
            return _quotes.TryGetValue(id, out var quote) ? quote : null;
        }
    }

    public Quote? Update(string id, decimal amount, decimal annualRate, int termMonths)
    {
        lock (_lock)
        {
            if (!_quotes.ContainsKey(id))
            {
                return null;
            }
            var quote = new Quote(id, amount, annualRate, termMonths,
                Payment.MonthlyPaymentFor(amount, annualRate, termMonths));
            _quotes[id] = quote;
            return quote;
        }
    }

    public IReadOnlyList<Quote> ListAll()
    {
        lock (_lock)
        {
            return _quotes.Values.ToList();
        }
    }

    public bool Delete(string id)
    {
        lock (_lock)
        {
            return _quotes.Remove(id);
        }
    }

    public IReadOnlyList<PaymentRow>? Schedule(string id)
    {
        var quote = Get(id);
        if (quote is null)
        {
            return null;
        }
        return Payment.ScheduleFor(quote.Amount, quote.AnnualRate, quote.TermMonths);
    }
}
