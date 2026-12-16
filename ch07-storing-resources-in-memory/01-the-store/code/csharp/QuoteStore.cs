using System.Collections.Concurrent;

namespace LoanCalculator.Ch01.ReferenceServer;

// One stored loan quote. The record can't be changed in place, so a change makes a new copy of it.
public sealed record Quote(string Id, decimal Amount, decimal AnnualRate, int TermMonths, decimal MonthlyPayment, string Status);

// The in-memory store for loan quotes. It lives as long as the server process does.
// Each operation is safe on its own, but two operations that depend on each other can still interleave.
public static class QuoteStore
{
    // The quote that is here when the server starts. The lessons use its Id, so each request has a quote to work on.
    public const string SeedId = "7c9e6679-7425-40de-944b-e07fc1f90ae7";
    private static readonly ConcurrentDictionary<string, Quote> quotes = new(new[]
    {
        new KeyValuePair<string, Quote>(SeedId, new Quote(SeedId, 10000m, 0.06m, 12, 860.66m, "Open")),
    });
    private static readonly ConcurrentDictionary<string, string> acceptances = new();

    public static IReadOnlyList<Quote> All() => quotes.Values.ToList();

    public static Quote? Find(string quoteId) => quotes.TryGetValue(quoteId, out var quote) ? quote : null;

    public static Quote Add(decimal amount, decimal annualRate, int termMonths, decimal payment)
    {
        var quote = new Quote(Guid.NewGuid().ToString(), amount, annualRate, termMonths, payment, "Open");
        quotes[quote.Id] = quote;
        return quote;
    }

    public static Quote? Replace(string quoteId, decimal amount, decimal annualRate, int termMonths, decimal payment)
    {
        if (!quotes.TryGetValue(quoteId, out var existing))
        {
            return null;
        }
        var updated = existing with { Amount = amount, AnnualRate = annualRate, TermMonths = termMonths, MonthlyPayment = payment };
        quotes[quoteId] = updated;
        return updated;
    }

    public static bool Remove(string quoteId)
    {
        acceptances.TryRemove(quoteId, out _);
        return quotes.TryRemove(quoteId, out _);
    }

    public static void Accept(string quoteId, string acceptedAt)
    {
        if (quotes.TryGetValue(quoteId, out var quote))
        {
            quotes[quoteId] = quote with { Status = "Accepted" };
        }
        acceptances[quoteId] = acceptedAt;
    }

    public static string? AcceptedAt(string quoteId) => acceptances.TryGetValue(quoteId, out var stamp) ? stamp : null;
}
