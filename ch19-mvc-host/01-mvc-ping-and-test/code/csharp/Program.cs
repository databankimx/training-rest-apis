// The reference server for the loan calculator on ASP.NET Core MVC, with controllers.
// Start it with `dotnet run` from the project folder. It listens on http://127.0.0.1:5000.
var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://127.0.0.1:5000");

builder.Services.AddControllers().AddJsonOptions(options =>
{
    // Send property names exactly as they are written in C#.
    options.JsonSerializerOptions.PropertyNamingPolicy = null;
});

var app = builder.Build();
app.MapControllers();
app.Run();
