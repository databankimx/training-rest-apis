using System.Globalization;
using LoanCalculator;
using LoanCalculator.Ch15.Minimal;

// The Minimal API host. Each route is one call to Map, with its code written beside it.
// It listens on http://127.0.0.1:5000, the address the tests call.
var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://127.0.0.1:5000");

// Send property names exactly as they are written in C#, the same as the MVC host does.
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.PropertyNamingPolicy = null);

var app = builder.Build();

app.MapGet("/", () => Results.Text("Loan Calculator reference server. Try GET /ping.", "text/plain"));

app.MapGet("/ping", () =>
{
    string stamp = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
    return Results.Text($"{stamp} - Loan Calculator is online", "text/plain");
});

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
});

app.MapGet("/test/{requestId}", (string requestId) => Answers.Echo(requestId));

app.MapGet("/loan-quotes/{id}", (string id, HttpRequest request) =>
{
    string? requestId = null;
    if (request.Query.TryGetValue("RequestId", out var values))
    {
        requestId = values.ToString();
        if (string.IsNullOrWhiteSpace(requestId))
        {
            return Answers.Rejected(400, null, new List<string> { "RequestId must be text that isn't blank." });
        }
    }
    Quote? quote = QuoteStore.Find(id);
    if (quote is null)
    {
        return Answers.Rejected(404, requestId, new List<string> { $"No quote has the Id {id}." });
    }
    return Results.Ok(Answers.QuoteBody(requestId, quote));
});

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
    string? requestId = Requests.ReadOptionalRequestId(body.Value, errors);
    if (errors.Count > 0)
    {
        return Answers.Rejected(400, null, errors);
    }
    // Check that each term is present and is a number. Then check the rules, but only when the shapes are right.
    errors = Checks.CheckTerms(body.Value);
    if (errors.Count > 0)
    {
        return Answers.Rejected(400, requestId, errors);
    }
    System.Text.Json.JsonElement terms = body.Value;
    decimal amount = terms.GetProperty("Amount").GetDecimal();
    decimal annualRate = terms.GetProperty("AnnualRate").GetDecimal();
    int termMonths = terms.GetProperty("TermMonths").GetInt32();
    errors = Validation.ValidateTerms(amount, annualRate, termMonths);
    if (errors.Count > 0)
    {
        return Answers.Rejected(400, requestId, errors);
    }
    decimal payment = Payment.MonthlyPaymentFor(amount, annualRate, termMonths);
    Quote quote = QuoteStore.Add(amount, annualRate, termMonths, payment);
    return Results.Created($"/loan-quotes/{quote.Id}", Answers.QuoteBody(requestId, quote));
});

app.Run();
