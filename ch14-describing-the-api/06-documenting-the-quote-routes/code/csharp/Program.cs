using LoanCalculator;
using LoanCalculator.Ch01.ReferenceServer;
using Microsoft.OpenApi;

// Ping and Test. It listens on http://localhost:5000, the address the lessons use.
var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://localhost:5000");

builder.Services.AddControllers().AddJsonOptions(options =>
{
    // Send property names exactly as they are written in C#.
    options.JsonSerializerOptions.PropertyNamingPolicy = null;
});

// Swagger writes the OpenAPI description. This lesson describes the core routes and the quote routes, so the predicate keeps just those.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("openapi", new OpenApiInfo { Title = "Loan Calculator", Version = "1.0" });
    // The core routes, as "METHOD path". The root has an empty path.
    var core = new HashSet<string>
    {
        "GET ", "GET ping", "POST test", "GET test/{requestId}", "POST calculate-payment",
    };
    options.DocInclusionPredicate((documentName, description) =>
    {
        string path = description.RelativePath ?? "";
        // The quote routes are described under /v1 and /v2. The unversioned quote routes stay out of the description.
        return core.Contains($"{description.HttpMethod} {path}") || path.StartsWith("v1/loan-quotes") || path.StartsWith("v2/loan-quotes");
    });
    // The filter adds the examples the description shows.
    options.OperationFilter<ExamplesFilter>();
    // The filter adds the headers the quote routes read and send.
    options.OperationFilter<HeadersFilter>();
});

// Error answers from the middleware use the same property names as the controllers: no camelCase conversion.
var errorJson = new System.Text.Json.JsonSerializerOptions { PropertyNamingPolicy = null };

var app = builder.Build();
// The version middleware runs before routing. It takes the version out of the URL, such as /v1/loan-quotes, and keeps it for the controllers.
app.Use(async (context, next) =>
{
    var match = System.Text.RegularExpressions.Regex.Match(context.Request.Path.Value ?? "", @"^/v(\d+)(?=/|$)");
    if (match.Success)
    {
        string version = match.Groups[1].Value;
        // A version the server doesn't have is refused. The answer names the versions that exist.
        if (version is not ("1" or "2"))
        {
            context.Response.StatusCode = 404;
            await context.Response.WriteAsJsonAsync(new { Success = false, Errors = new[] { $"There is no version v{version}. The supported versions are v1 and v2." } }, errorJson);
            return;
        }
        string rest = context.Request.Path.Value![match.Length..];
        context.Request.Path = rest.Length == 0 ? "/" : rest;
        context.Items["ApiVersion"] = version;
    }
    else
    {
        // With no version in the address, the API-Version header picks one. A header with any other value is refused.
        var header = context.Request.Headers["API-Version"].ToString();
        if (header.Length > 0 && header is not ("1" or "2"))
        {
            context.Response.StatusCode = 400;
            await context.Response.WriteAsJsonAsync(new { Success = false, Errors = new[] { "API-Version must be 1 or 2." } }, errorJson);
            return;
        }
        context.Items["ApiVersion"] = header is "1" or "2" ? header : "1";
    }
    // Vary tells a cache that the answer depends on the API-Version header.
    context.Response.Headers["Vary"] = "API-Version";
    await next();
});
app.UseRouting();
// Serve the description as JSON at /openapi.json.
app.UseSwagger(options => options.RouteTemplate = "{documentName}.json");
// Swagger UI is the page that reads the description. The RoutePrefix sets its address to /docs.
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi.json", "Loan Calculator");
    options.RoutePrefix = "docs";
});
app.MapControllers();
app.Run();
