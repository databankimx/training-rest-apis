using System.Collections.Concurrent;
using System.IO;
using System.Text.Json;

namespace LoanCalculator.Ch01.ReferenceServer;

// One stored loan quote. The record can't be changed in place, so a change makes a new copy of it.
public sealed record Quote(string Id, decimal Amount, decimal AnnualRate, int TermMonths, decimal MonthlyPayment, string Status);

// The in-memory store for loan quotes. It lives as long as the server process does.
// Each operation is safe on its own, but two operations that depend on each other can still interleave.
public static class QuoteStore
{
    // The quote that is here when the server starts. The lessons use its Id, so each request has a quote to work on.
    public const string SeedId = "7c9e6679-7425-40de-944b-e07fc1f90ae7";
    private static readonly ConcurrentDictionary<string, Quote> quotes = new(
        LoadSeed().Select(quote => new KeyValuePair<string, Quote>(quote.Id, quote)));

    // The quotes the store holds when the program starts. They come from seed-quotes.json, which is copied next to the program.
    private static List<Quote> LoadSeed()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "seed-quotes.json");
        return JsonSerializer.Deserialize<List<Quote>>(File.ReadAllText(path))!;
    }
    // The time each accepted quote was accepted, in UTC, keyed by quote Id. The acceptance read answers with it.
    public static readonly ConcurrentDictionary<string, string> AcceptedAt = new();

    public static IReadOnlyList<Quote> All() => quotes.Values.ToList();

    public static Quote? Find(string id) => quotes.TryGetValue(id, out var quote) ? quote : null;

    public static Quote Replace(string id, decimal amount, decimal annualRate, int termMonths, decimal payment)
    {
        var existing = quotes[id];
        var quote = new Quote(id, amount, annualRate, termMonths, payment, existing.Status);
        quotes[id] = quote;
        return quote;
    }

    public static bool Remove(string id) => quotes.TryRemove(id, out _);

    public static Quote Accept(string id)
    {
        var accepted = quotes[id] with { Status = "Accepted" };
        quotes[id] = accepted;
        AcceptedAt[id] = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", System.Globalization.CultureInfo.InvariantCulture);
        return accepted;
    }

    public static Quote Add(decimal amount, decimal annualRate, int termMonths, decimal payment)
    {
        var quote = new Quote(Guid.NewGuid().ToString(), amount, annualRate, termMonths, payment, "Open");
        quotes[quote.Id] = quote;
        return quote;
    }
}
