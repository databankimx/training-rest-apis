using Microsoft.Extensions.FileProviders;
using Microsoft.OpenApi;

// The reference server for the loan calculator on ASP.NET Core MVC, with controllers.
// Start it with `dotnet run` from the project folder. It listens on http://127.0.0.1:5000 unless PORT or HOST is set.
var builder = WebApplication.CreateBuilder(args);
// PORT and HOST come from the environment on a real server. Without them, the host uses 127.0.0.1 and port 5000.
string host = Environment.GetEnvironmentVariable("HOST") ?? "127.0.0.1";
string port = Environment.GetEnvironmentVariable("PORT") ?? "5000";
builder.WebHost.UseUrls($"http://{host}:{port}");

builder.Services.AddControllers().AddJsonOptions(options =>
{
    // Send property names exactly as they are written in C#.
    options.JsonSerializerOptions.PropertyNamingPolicy = null;
});

// Swagger writes the description from the routes and the ProducesResponseType attributes on them.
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
app.MapControllers();
// Serve the description as JSON at /openapi.json.
app.UseSwagger(options => options.RouteTemplate = "{documentName}.json");
// Swagger UI reads the description and shows it at /docs.
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi.json", "Loan Calculator");
    options.RoutePrefix = "docs";
});
app.Run();
