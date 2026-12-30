using LoanCalculator;

// Ping and Test. It listens on http://localhost:5000, the address the lessons use.
var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://localhost:5000");

builder.Services.AddControllers().AddJsonOptions(options =>
{
    // Send property names exactly as they are written in C#.
    options.JsonSerializerOptions.PropertyNamingPolicy = null;
});

var app = builder.Build();
// The version middleware runs before routing. It takes the version out of the URL, such as /v1/loan-quotes, and keeps it for the controllers.
app.Use(async (context, next) =>
{
    var match = System.Text.RegularExpressions.Regex.Match(context.Request.Path.Value ?? "", @"^/v(\d+)(?=/|$)");
    if (match.Success)
    {
        string rest = context.Request.Path.Value![match.Length..];
        context.Request.Path = rest.Length == 0 ? "/" : rest;
        context.Items["ApiVersion"] = match.Groups[1].Value;
    }
    else
    {
        context.Items["ApiVersion"] = "1";
    }
    await next();
});
app.UseRouting();
app.MapControllers();
app.Run();
