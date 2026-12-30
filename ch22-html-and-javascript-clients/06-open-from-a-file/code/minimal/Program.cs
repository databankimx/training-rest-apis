using Microsoft.Extensions.FileProviders;
using System.Globalization;
using Microsoft.OpenApi;
using LoanCalculator;
using LoanCalculator.Ch15.Minimal;

// The Minimal API host, with its description. It listens on http://127.0.0.1:5000 unless PORT or HOST is set.
var builder = WebApplication.CreateBuilder(args);
// PORT and HOST come from the environment on a real server. Without them, the host uses 127.0.0.1 and port 5000.
string host = Environment.GetEnvironmentVariable("HOST") ?? "127.0.0.1";
string port = Environment.GetEnvironmentVariable("PORT") ?? "5000";
builder.WebHost.UseUrls($"http://{host}:{port}");

builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.PropertyNamingPolicy = null);

// Swashbuckle reads each route's metadata to build the description and the Swagger page.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("openapi", new OpenApiInfo
    {
        Title = "Loan Calculator",
        Version = "1.0",
        Description = "Quotes for loans. Each quote has an Id, and you use that Id in its address.",
    });
});

builder.Services.AddCors();

var app = builder.Build();

// A page opened from a file calls this host from another origin, so the host allows any origin, method and header.
app.UseCors(policy => policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());

// The page in the static folder: index.html at / and its scripts under /static.
string staticFolder = Path.Combine(app.Environment.ContentRootPath, "static");
app.UseStaticFiles(new StaticFileOptions { FileProvider = new PhysicalFileProvider(staticFolder), RequestPath = "/static" });
app.MapGet("/", () => Results.File(Path.Combine(staticFolder, "index.html"), "text/html"));

app.MapGet("/ping", () =>
{
    string stamp = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
    return Results.Text($"{stamp} - Loan Calculator is online", "text/plain");
})
    .WithSummary("Check that the calculator is online")
    .Produces(200);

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
})
    .WithSummary("Send a RequestId in a JSON body and get it back")
    .Produces(200)
    .Produces(400)
    .Produces(415);

app.MapGet("/test/{requestId}", (string requestId) => Answers.Echo(requestId))
    .WithSummary("Send a RequestId in the address and get it back")
    .Produces(200)
    .Produces(400);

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
})
    .WithSummary("Read one loan quote by its Id")
    .Produces(200)
    .Produces(400)
    .Produces(404);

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
})
    .WithSummary("Create a loan quote from its terms")
    .Produces(201)
    .Produces(400)
    .Produces(415);

app.UseSwagger(options => options.RouteTemplate = "{documentName}.json");
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi.json", "Loan Calculator");
    options.RoutePrefix = "docs";
});
app.Run();
