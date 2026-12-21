using System.Globalization;
using System.Text.Json;
using LoanCalculator;
using LoanCalculator.Ch15.Minimal;
using Microsoft.Extensions.FileProviders;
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

// A page opened from a file calls this host from another origin, so the host allows any origin, method and header.
builder.Services.AddCors();

var app = builder.Build();

app.UseCors(policy => policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());

// The page in the static folder: index.html at / and its scripts under /static.
string staticFolder = Path.Combine(app.Environment.ContentRootPath, "static");
app.UseStaticFiles(new StaticFileOptions { FileProvider = new PhysicalFileProvider(staticFolder), RequestPath = "/static" });
app.MapGet("/", () => Results.File(Path.Combine(staticFolder, "index.html"), "text/html"));

app.UseSwagger(options => options.RouteTemplate = "{documentName}.json");
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi.json", "Loan Quote API");
    options.RoutePrefix = "docs";
});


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
