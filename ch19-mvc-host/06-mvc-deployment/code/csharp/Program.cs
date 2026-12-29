using LoanCalculator;
using LoanCalculator.Ch15.Mvc;
using Microsoft.OpenApi;

// The MVC host with its description. A real server sets PORT and HOST. Without them, it listens on http://localhost:5000, the address the lessons use.
var builder = WebApplication.CreateBuilder(args);
string port = Environment.GetEnvironmentVariable("PORT") ?? "5000";
string host = Environment.GetEnvironmentVariable("HOST") ?? "localhost";
builder.WebHost.UseUrls($"http://{host}:{port}");

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("openapi", new OpenApiInfo { Title = "Loan Calculator", Version = "1.0", Description = "Quotes for loans. Each quote has an Id, and you use that Id in its address." });
    options.OperationFilter<ExamplesFilter>();
    // This step covers the read-one and create routes. The other routes join the page in a later lesson.
    options.DocInclusionPredicate((name, api) => (api.HttpMethod == "GET" && api.RelativePath == "loan-quotes/{id}") || (api.HttpMethod == "POST" && api.RelativePath == "loan-quotes"));
});

builder.Services.AddControllers().AddJsonOptions(options =>
{
    // Send property names exactly as they are written in C#.
    options.JsonSerializerOptions.PropertyNamingPolicy = null;
});

var app = builder.Build();
app.UseSwagger(options => options.RouteTemplate = "{documentName}.json");
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi.json", "Loan Quote API");
    options.RoutePrefix = "docs";
});
app.MapControllers();
app.Run();
