# Complete Files for Deploying the ASP.NET Core Minimal API Host

Copy the files below into your project. They are complete, so each one replaces the copy you have from an earlier step.

### `Program.cs`

```csharp
using System.Globalization;
using System.Text.Json;
using LoanCalculator;
using LoanCalculator.Ch15.Minimal;
using Microsoft.OpenApi;

// The Minimal API host. A real server sets PORT and HOST. Without them, it listens on http://localhost:5000, the address the lessons use.
var builder = WebApplication.CreateBuilder(args);
string port = Environment.GetEnvironmentVariable("PORT") ?? "5000";
string host = Environment.GetEnvironmentVariable("HOST") ?? "localhost";
builder.WebHost.UseUrls($"http://{host}:{port}");

// Send property names exactly as they are written in C#, the same as the MVC host does.
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.PropertyNamingPolicy = null);

// The description names the API. Swashbuckle builds it from the routes the app maps, and the routes marked
// ExcludeFromDescription stay off the page.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("openapi", new OpenApiInfo { Title = "Loan Calculator", Version = "1.0", Description = "Quotes for loans. Each quote has an Id, and you use that Id in its address." });
});

var app = builder.Build();

app.UseSwagger(options => options.RouteTemplate = "{documentName}.json");
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi.json", "Loan Quote API");
    options.RoutePrefix = "docs";
});

app.MapGet("/", () => Results.Text("Loan Calculator reference server. Try GET /ping.", "text/plain")).ExcludeFromDescription();

app.MapGet("/ping", () =>
{
    string stamp = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
    return Results.Text($"{stamp} - Loan Calculator is online", "text/plain");
}).ExcludeFromDescription();

app.MapPost("/test", async (HttpRequest request) =>
{
    if (!Requests.IsJson(request))
    {
        return Answers.UnsupportedType();
    }
    var errors = new List<string>();
    var body = await Requests.ReadBodyAsync(request, errors);
    if (body is null)
    {
        return Answers.Rejected(400, null, errors);
    }
    string? requestId = Requests.ReadRequestId(body.Value, errors);
    if (errors.Count > 0)
    {
        return Answers.Rejected(400, requestId, errors);
    }
    return Answers.Echo(requestId);
}).ExcludeFromDescription();

app.MapGet("/test/{requestId}", (string requestId) => Answers.Echo(requestId)).ExcludeFromDescription();

// GET /loan-quotes/{id} answers with the quote and its TotalPaid, or 404 when no quote has that Id.
app.MapGet("/loan-quotes/{id}", (string id) =>
{
    Quote? quote = QuoteStore.Find(id);
    if (quote is null)
    {
        return Answers.Rejected(404, null, new List<string> { "No quote has that Id." });
    }
    return Results.Json(Answers.ForQuote(null, quote));
});

// POST /loan-quotes creates a quote. A bad body gets 415 or 400, and terms that break a loan rule get 422.
app.MapPost("/loan-quotes", async (HttpRequest request) =>
{
    if (!Requests.IsJson(request))
    {
        return Answers.UnsupportedType();
    }
    var errors = new List<string>();
    var body = await Requests.ReadBodyAsync(request, errors);
    if (body is null)
    {
        return Answers.Rejected(400, null, errors);
    }
    string? requestId = Requests.ReadRequestId(body.Value, errors);
    if (errors.Count > 0)
    {
        return Answers.Rejected(400, null, errors);
    }
    errors.AddRange(Requests.CheckTerms(body.Value));
    if (errors.Count > 0)
    {
        return Answers.Rejected(400, requestId, errors);
    }
    CreateBody loan = body.Value.Deserialize<CreateBody>()!;
    errors.AddRange(Validation.ValidateTerms(loan.Amount, loan.AnnualRate, loan.TermMonths));
    if (errors.Count > 0)
    {
        return Answers.Rejected(422, requestId, errors);
    }
    decimal payment = Payment.MonthlyPaymentFor(loan.Amount, loan.AnnualRate, loan.TermMonths);
    Quote quote = QuoteStore.Add(loan.Amount, loan.AnnualRate, loan.TermMonths, payment);
    return Results.Created($"/loan-quotes/{quote.Id}", Answers.ForQuote(requestId, quote));
});

app.Run();
```

### `CreateBody.cs`

```csharp
namespace LoanCalculator.Ch15.Minimal;

// The terms and the RequestId a create body carries. The constructor's parameter names match the names in the JSON.
public sealed record CreateBody(string RequestId, decimal Amount, decimal AnnualRate, int TermMonths);
```

### `Requests.cs`

```csharp
using System.Text.Json;
using Microsoft.AspNetCore.Http;

namespace LoanCalculator.Ch15.Minimal;

// Checks on the request body and RequestId. Each check adds its messages to the errors list,
// so one response reports every problem.
public static class Requests
{
    // Checks that each loan term is present and a number. A missing term, or one of the wrong type, adds its message.
    public static List<string> CheckTerms(JsonElement body)
    {
        var errors = new List<string>();
        foreach (string name in new[] { "Amount", "AnnualRate", "TermMonths" })
        {
            if (!body.TryGetProperty(name, out var value))
            {
                errors.Add($"{name} is required.");
            }
            else if (value.ValueKind != JsonValueKind.Number)
            {
                errors.Add($"{name} must be a number.");
            }
            else if (name == "TermMonths" && !value.TryGetInt32(out _))
            {
                errors.Add("TermMonths must be a whole number.");
            }
        }
        return errors;
    }

    public static bool IsJson(HttpRequest request) =>
        request.ContentType is not null
        && request.ContentType.StartsWith("application/json", StringComparison.OrdinalIgnoreCase);

    // Reads the body and parses it. Returns null when the body isn't a JSON object, and adds the reason to the errors.
    public static async Task<JsonElement?> ReadBodyAsync(HttpRequest request, List<string> errors)
    {
        using var reader = new StreamReader(request.Body, leaveOpen: true);
        string text = await reader.ReadToEndAsync();
        try
        {
            using var document = JsonDocument.Parse(text);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                errors.Add("The body must be a JSON object.");
                return null;
            }
            return document.RootElement.Clone();
        }
        catch (JsonException)
        {
            errors.Add("The body must be valid JSON.");
            return null;
        }
    }

    // RequestId must be a string that isn't empty or only spaces.
    public static string? ReadRequestId(JsonElement body, List<string> errors)
    {
        if (body.TryGetProperty("RequestId", out var element)
            && element.ValueKind == JsonValueKind.String
            && !string.IsNullOrWhiteSpace(element.GetString()))
        {
            return element.GetString();
        }
        errors.Add("RequestId is required.");
        return null;
    }
}
```

### `Answers.cs`

```csharp
using LoanCalculator;

namespace LoanCalculator.Ch15.Minimal;

// The answers every route shares. Each error answer is a response base with Success set to false.
public static class Answers
{
    public static IResult Rejected(int status, string? requestId, List<string> errors) =>
        Results.Json(new ResponseBase { RequestId = requestId, Success = false, Errors = errors }, statusCode: status);

    public static IResult UnsupportedType() =>
        Rejected(415, null, new List<string> { "The Content-Type must be application/json." });

    // The answer for a quote: the response base first, then the quote's own fields, with TotalPaid.
    public static object ForQuote(string? requestId, Quote quote)
    {
        decimal totalPaid = Math.Round(quote.MonthlyPayment * quote.TermMonths, 2);
        return new
        {
            RequestId = requestId,
            Success = true,
            Errors = new List<string>(),
            quote.Id,
            quote.Amount,
            quote.AnnualRate,
            quote.TermMonths,
            quote.MonthlyPayment,
            quote.Status,
            TotalPaid = totalPaid,
        };
    }

    // The one answer both Test routes give: the same RequestId, back as a successful response.
    public static IResult Echo(string? requestId)
    {
        if (string.IsNullOrWhiteSpace(requestId))
        {
            return Rejected(400, null, new List<string> { "RequestId is required." });
        }
        return Results.Json(new ResponseBase { RequestId = requestId, Success = true });
    }
}
```

### `QuoteStore.cs`

```csharp
using System.Collections.Concurrent;

namespace LoanCalculator.Ch15.Minimal;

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
```
