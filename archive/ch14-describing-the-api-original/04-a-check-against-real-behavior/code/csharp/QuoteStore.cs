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
    // Twenty-four more quotes, generated from fixed terms, so a list has enough quotes to page through.
    private static readonly ConcurrentDictionary<string, Quote> quotes = new(new[]
    {
        new KeyValuePair<string, Quote>("7c9e6679-7425-40de-944b-e07fc1f90ae7", new Quote("7c9e6679-7425-40de-944b-e07fc1f90ae7", 10000m, 0.06m, 12, 860.66m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000001", new Quote("00000000-0000-4000-8000-000000000001", 5000m, 0.03m, 12, 423.47m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000002", new Quote("00000000-0000-4000-8000-000000000002", 7500m, 0.035m, 24, 324.02m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000003", new Quote("00000000-0000-4000-8000-000000000003", 10000m, 0.04m, 36, 295.24m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000004", new Quote("00000000-0000-4000-8000-000000000004", 12500m, 0.045m, 48, 285.04m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000005", new Quote("00000000-0000-4000-8000-000000000005", 15000m, 0.05m, 60, 283.07m, "Accepted")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000006", new Quote("00000000-0000-4000-8000-000000000006", 17500m, 0.055m, 12, 1502.14m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000007", new Quote("00000000-0000-4000-8000-000000000007", 20000m, 0.06m, 24, 886.41m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000008", new Quote("00000000-0000-4000-8000-000000000008", 22500m, 0.065m, 36, 689.6m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000009", new Quote("00000000-0000-4000-8000-000000000009", 25000m, 0.03m, 48, 553.36m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000010", new Quote("00000000-0000-4000-8000-000000000010", 27500m, 0.035m, 60, 500.27m, "Accepted")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000011", new Quote("00000000-0000-4000-8000-000000000011", 30000m, 0.04m, 12, 2554.5m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000012", new Quote("00000000-0000-4000-8000-000000000012", 32500m, 0.045m, 24, 1418.55m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000013", new Quote("00000000-0000-4000-8000-000000000013", 35000m, 0.05m, 36, 1048.98m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000014", new Quote("00000000-0000-4000-8000-000000000014", 37500m, 0.055m, 48, 872.12m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000015", new Quote("00000000-0000-4000-8000-000000000015", 40000m, 0.06m, 60, 773.31m, "Accepted")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000016", new Quote("00000000-0000-4000-8000-000000000016", 42500m, 0.065m, 12, 3667.6m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000017", new Quote("00000000-0000-4000-8000-000000000017", 45000m, 0.03m, 24, 1934.15m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000018", new Quote("00000000-0000-4000-8000-000000000018", 47500m, 0.035m, 36, 1391.85m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000019", new Quote("00000000-0000-4000-8000-000000000019", 50000m, 0.04m, 48, 1128.95m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000020", new Quote("00000000-0000-4000-8000-000000000020", 52500m, 0.045m, 60, 978.76m, "Accepted")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000021", new Quote("00000000-0000-4000-8000-000000000021", 55000m, 0.05m, 12, 4708.41m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000022", new Quote("00000000-0000-4000-8000-000000000022", 57500m, 0.055m, 24, 2535.5m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000023", new Quote("00000000-0000-4000-8000-000000000023", 60000m, 0.06m, 36, 1825.32m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000024", new Quote("00000000-0000-4000-8000-000000000024", 62500m, 0.065m, 48, 1482.18m, "Open")),
    });
    private static readonly ConcurrentDictionary<string, string> acceptances = new(new[]
    {
        new KeyValuePair<string, string>("00000000-0000-4000-8000-000000000005", "2026-11-30T15:00:00Z"),
        new KeyValuePair<string, string>("00000000-0000-4000-8000-000000000010", "2026-11-30T15:00:00Z"),
        new KeyValuePair<string, string>("00000000-0000-4000-8000-000000000015", "2026-11-30T15:00:00Z"),
        new KeyValuePair<string, string>("00000000-0000-4000-8000-000000000020", "2026-11-30T15:00:00Z"),
    });

    // Sorted by Id, so every request sees the same order. A dictionary doesn't keep an order of its own.
    public static IReadOnlyList<Quote> All() => quotes.Values.OrderBy(quote => quote.Id, StringComparer.Ordinal).ToList();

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
