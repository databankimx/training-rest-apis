using System.Globalization;
using System.Text.Json;
using LoanCalculator;
using LoanCalculator.Ch15.Minimal;

// The Minimal API host for Ping and Test. It listens on http://localhost:5000, the address the lessons use.
var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://localhost:5000");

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

// POST /loan-quotes creates a quote from the terms in the body, and answers 201 with the address of the new quote.
// This step trusts the body. The next step checks it.
app.MapPost("/loan-quotes", async (HttpRequest request) =>
{
    CreateBody body = (await JsonSerializer.DeserializeAsync<CreateBody>(request.Body))!;
    decimal payment = Payment.MonthlyPaymentFor(body.Amount, body.AnnualRate, body.TermMonths);
    Quote quote = QuoteStore.Add(body.Amount, body.AnnualRate, body.TermMonths, payment);
    return Results.Created($"/loan-quotes/{quote.Id}", Answers.ForQuote(body.RequestId, quote));
});

app.Run();
