using LoanCalculator;

// The reference server for the loan calculator. It listens on http://localhost:5000, the address the lessons use.
var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://localhost:5000");

builder.Services.AddControllers().AddJsonOptions(options =>
{
    // Keep PascalCase property names on the wire, as the specification says.
    options.JsonSerializerOptions.PropertyNamingPolicy = null;
});

// One store for the whole process. Quotes are lost when the server stops (Chapter 7).
builder.Services.AddSingleton<QuoteStore>();

var app = builder.Build();
app.MapControllers();
app.Run();
