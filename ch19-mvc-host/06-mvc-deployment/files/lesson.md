# Complete Files for Deploying the ASP.NET Core MVC Host

~~~paths
@all
Copy the files below into your project. Each file is complete, so it replaces the copy you have from an earlier lesson.
### `ReferenceServer.Tests\QuoteTests.cs`

```csharp
// Automatic checks for this step. The server must already be running. BASE_URL sets its address.
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using NUnit.Framework;

namespace LoanCalculator.Ch15.Mvc.Tests;

[TestFixture]
public class DeploymentTests
{
    private static readonly HttpClient Client = new()
    {
        BaseAddress = new Uri(Environment.GetEnvironmentVariable("BASE_URL") ?? "http://127.0.0.1:5000"),
    };

    // Send one request. Returns the status, the body text, and the response headers.
    private static async Task<(int Status, string Text, HttpResponseHeaders Headers)> Send(HttpMethod method, string path, string? body = null, string contentType = "application/json")
    {
        var request = new HttpRequestMessage(method, path);
        if (body is not null)
        {
            request.Content = new StringContent(body, Encoding.UTF8, contentType);
        }
        var response = await Client.SendAsync(request);
        return ((int)response.StatusCode, await response.Content.ReadAsStringAsync(), response.Headers);
    }

    // The Errors list of an answer, as text.
    private static List<string> ErrorsOf(string text) =>
        JsonDocument.Parse(text).RootElement.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()!).ToList();

    private const string SeedId = "7c9e6679-7425-40de-944b-e07fc1f90ae7";

    [Test]
    public async Task PingSaysTheServerIsOnline()
    {
        var (status, text, _) = await Send(HttpMethod.Get, "/ping");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(text, Does.Contain("Loan Calculator is online"));
    }

    [Test]
    public async Task TestEchoesTheRequestId()
    {
        var (status, text, _) = await Send(HttpMethod.Post, "/test", "{\"RequestId\":\"step-1\"}");
        var answer = JsonDocument.Parse(text).RootElement;
        Assert.That(status, Is.EqualTo(200));
        Assert.That(answer.GetProperty("RequestId").GetString(), Is.EqualTo("step-1"));
        Assert.That(answer.GetProperty("Success").GetBoolean(), Is.True);
    }

    [Test]
    public async Task TestRefusesABodyThatIsNotJsonWith415()
    {
        var (status, _, _) = await Send(HttpMethod.Post, "/test", "RequestId=123", "text/plain");
        Assert.That(status, Is.EqualTo(415));
    }

    [Test]
    public async Task TestRefusesAMissingRequestIdWith400()
    {
        var (status, text, _) = await Send(HttpMethod.Post, "/test", "{}");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(ErrorsOf(text), Is.EqualTo(new[] { "RequestId is required." }));
    }

    [Test]
    public async Task TestByUrlEchoesTheRequestId()
    {
        var (status, text, _) = await Send(HttpMethod.Get, "/test/xyz789");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(JsonDocument.Parse(text).RootElement.GetProperty("RequestId").GetString(), Is.EqualTo("xyz789"));
    }

    [Test]
    public async Task ReadsTheSeedQuoteWithTotalPaid()
    {
        var (status, text, _) = await Send(HttpMethod.Get, $"/loan-quotes/{SeedId}");
        var quote = JsonDocument.Parse(text).RootElement;
        Assert.That(status, Is.EqualTo(200));
        Assert.That(quote.GetProperty("Amount").GetDecimal(), Is.EqualTo(10000m));
        Assert.That(quote.GetProperty("MonthlyPayment").GetDecimal(), Is.EqualTo(860.66m));
        Assert.That(quote.GetProperty("TotalPaid").GetDecimal(), Is.EqualTo(10327.92m));
        Assert.That(quote.GetProperty("Status").GetString(), Is.EqualTo("Open"));
    }

    [Test]
    public async Task EchoesARequestIdFromTheQueryString()
    {
        var (_, text, _) = await Send(HttpMethod.Get, $"/loan-quotes/{SeedId}?RequestId=abc");
        Assert.That(JsonDocument.Parse(text).RootElement.GetProperty("RequestId").GetString(), Is.EqualTo("abc"));
    }

    [Test]
    public async Task RefusesABlankRequestIdWith400()
    {
        var (status, text, _) = await Send(HttpMethod.Get, $"/loan-quotes/{SeedId}?RequestId=%20");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(ErrorsOf(text), Is.EqualTo(new[] { "RequestId must be text that isn't blank." }));
    }

    [Test]
    public async Task Answers404ForAnUnknownId()
    {
        var (status, text, _) = await Send(HttpMethod.Get, "/loan-quotes/no-such-id");
        Assert.That(status, Is.EqualTo(404));
        Assert.That(ErrorsOf(text), Is.EqualTo(new[] { "No quote has the Id no-such-id." }));
    }

    [Test]
    public async Task CreatesAQuoteWith201AndALocation()
    {
        var (status, text, headers) = await Send(HttpMethod.Post, "/loan-quotes", "{\"RequestId\":\"make-1\",\"Amount\":10000,\"AnnualRate\":0.06,\"TermMonths\":12}");
        var quote = JsonDocument.Parse(text).RootElement;
        Assert.That(status, Is.EqualTo(201));
        Assert.That(headers.Location?.ToString(), Does.StartWith("/loan-quotes/"));
        Assert.That(quote.GetProperty("RequestId").GetString(), Is.EqualTo("make-1"));
        Assert.That(quote.GetProperty("MonthlyPayment").GetDecimal(), Is.EqualTo(860.66m));
        Assert.That(quote.GetProperty("TotalPaid").GetDecimal(), Is.EqualTo(10327.92m));
    }

    [Test]
    public async Task TheQuoteFromPostCanBeReadBack()
    {
        var (_, text, headers) = await Send(HttpMethod.Post, "/loan-quotes", "{\"Amount\":5000,\"AnnualRate\":0.05,\"TermMonths\":24}");
        string location = headers.Location!.ToString();
        var (status, readText, _) = await Send(HttpMethod.Get, location);
        Assert.That(status, Is.EqualTo(200));
        Assert.That(JsonDocument.Parse(readText).RootElement.GetProperty("Amount").GetDecimal(), Is.EqualTo(5000m));
    }

    [Test]
    public async Task RefusesABodyThatIsNotJsonWith415()
    {
        var (status, _, _) = await Send(HttpMethod.Post, "/loan-quotes", "Amount=1", "text/plain");
        Assert.That(status, Is.EqualTo(415));
    }

    [Test]
    public async Task RefusesBrokenJsonWith400()
    {
        var (status, text, _) = await Send(HttpMethod.Post, "/loan-quotes", "{ broken");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(ErrorsOf(text), Is.EqualTo(new[] { "The body must be valid JSON." }));
    }

    [Test]
    public async Task RefusesAJsonArrayWith400()
    {
        var (status, text, _) = await Send(HttpMethod.Post, "/loan-quotes", "[1,2]");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(ErrorsOf(text), Is.EqualTo(new[] { "The body must be a JSON object." }));
    }

    [Test]
    public async Task ReportsAMissingTermWith400()
    {
        var (status, text, _) = await Send(HttpMethod.Post, "/loan-quotes", "{\"Amount\":1000,\"AnnualRate\":0.05}");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(ErrorsOf(text), Does.Contain("TermMonths is required."));
    }

    [Test]
    public async Task ReportsATermThatIsNotAWholeNumber()
    {
        var (status, text, _) = await Send(HttpMethod.Post, "/loan-quotes", "{\"Amount\":1000,\"AnnualRate\":0.05,\"TermMonths\":1.5}");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(ErrorsOf(text), Does.Contain("TermMonths must be a whole number."));
    }

    [Test]
    public async Task ReportsEveryRuleThatFails()
    {
        var (status, text, _) = await Send(HttpMethod.Post, "/loan-quotes", "{\"RequestId\":\"bad-1\",\"Amount\":0,\"AnnualRate\":2,\"TermMonths\":1000}");
        var answer = JsonDocument.Parse(text).RootElement;
        Assert.That(status, Is.EqualTo(400));
        Assert.That(answer.GetProperty("RequestId").GetString(), Is.EqualTo("bad-1"));
        var errors = ErrorsOf(text);
        Assert.That(errors, Does.Contain("Amount must be greater than 0."));
        Assert.That(errors, Does.Contain("AnnualRate must be between 0 and 1."));
        Assert.That(errors, Does.Contain("TermMonths must be between 1 and 600."));
    }

    [Test]
    public async Task RefusesABlankCreateRequestIdWith400()
    {
        var (status, text, _) = await Send(HttpMethod.Post, "/loan-quotes", "{\"RequestId\":\"  \",\"Amount\":1000,\"AnnualRate\":0.05,\"TermMonths\":12}");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(ErrorsOf(text), Is.EqualTo(new[] { "RequestId must be text that isn't blank." }));
    }

    [Test]
    public async Task OpenApiJsonDescribesTheFiveRoutes()
    {
        var (status, text, _) = await Send(HttpMethod.Get, "/openapi.json");
        var paths = JsonDocument.Parse(text).RootElement.GetProperty("paths");
        Assert.That(status, Is.EqualTo(200));
        foreach (string path in new[] { "/ping", "/test", "/test/{requestId}", "/loan-quotes", "/loan-quotes/{id}" })
        {
            Assert.That(paths.TryGetProperty(path, out _), Is.True, $"missing {path}");
        }
    }

    [Test]
    public async Task DocsServesTheSwaggerPageForThisApi()
    {
        var (status, text, _) = await Send(HttpMethod.Get, "/docs/index.html");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(text.ToLowerInvariant(), Does.Contain("swagger"));
        Assert.That(text.ToLowerInvariant(), Does.Not.Contain("petstore"));
    }

    [Test]
    public async Task TheDeployedHostStillAnswersPing()
    {
        var (status, text, _) = await Send(HttpMethod.Get, "/ping");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(text, Does.Contain("Loan Calculator is online"));
    }
}
```

### `ReferenceServer\Program.cs`

```csharp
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

var app = builder.Build();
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
```

### `ReferenceServer\QuoteStore.cs`

```csharp
using System.Collections.Concurrent;
using System.IO;
using System.Text.Json;

namespace LoanCalculator.Ch15.Mvc;

// One stored loan quote. The record can't be changed in place, so a change makes a new copy of it.
public sealed record Quote(string Id, decimal Amount, decimal AnnualRate, int TermMonths, decimal MonthlyPayment, string Status);

// The in-memory store for loan quotes. It lives as long as the server process does.
// Each operation is safe on its own, but two operations that depend on each other can still interleave.
public static class QuoteStore
{
    // The quote that is here when the server starts. The lessons use its Id, so each request has a quote to work on.
    public const string SeedId = "7c9e6679-7425-40de-944b-e07fc1f90ae7";
    private static readonly ConcurrentDictionary<string, Quote> quotes = new(
        LoadSeed().Select(quote => new KeyValuePair<string, Quote>(quote.Id, quote)));

    // The quotes the store holds when the program starts. They come from seed-quotes.json, which is copied next to the program.
    private static List<Quote> LoadSeed()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "seed-quotes.json");
        return JsonSerializer.Deserialize<List<Quote>>(File.ReadAllText(path))!;
    }
    // The time each accepted quote was accepted, in UTC, keyed by quote Id. The acceptance read answers with it.
    public static readonly ConcurrentDictionary<string, string> AcceptedAt = new();

    public static IReadOnlyList<Quote> All() => quotes.Values.ToList();

    public static Quote? Find(string id) => quotes.TryGetValue(id, out var quote) ? quote : null;

    public static Quote Replace(string id, decimal amount, decimal annualRate, int termMonths, decimal payment)
    {
        var existing = quotes[id];
        var quote = new Quote(id, amount, annualRate, termMonths, payment, existing.Status);
        quotes[id] = quote;
        return quote;
    }

    public static bool Remove(string id) => quotes.TryRemove(id, out _);

    public static Quote Accept(string id)
    {
        var accepted = quotes[id] with { Status = "Accepted" };
        quotes[id] = accepted;
        AcceptedAt[id] = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", System.Globalization.CultureInfo.InvariantCulture);
        return accepted;
    }

    public static Quote Add(decimal amount, decimal annualRate, int termMonths, decimal payment)
    {
        var quote = new Quote(Guid.NewGuid().ToString(), amount, annualRate, termMonths, payment, "Open");
        quotes[quote.Id] = quote;
        return quote;
    }
}
```

### `ReferenceServer\Requests.cs`

```csharp
using System.Text.Json;
using Microsoft.AspNetCore.Http;

namespace LoanCalculator.Ch15.Mvc;

// Checks on the request body and RequestId. Each check adds its messages to the errors list,
// so one response reports every problem.
public static class Requests
{
    public static bool IsJson(HttpRequest request) =>
        request.ContentType is not null
        && request.ContentType.StartsWith("application/json", StringComparison.OrdinalIgnoreCase);

    // Reads the body and parses it. Returns null when the body isn't a JSON object, and adds the reason to the errors.
    public static async Task<JsonElement?> ReadBodyAsync(HttpRequest request, List<string> errors)
    {
        using var reader = new StreamReader(request.Body, leaveOpen: true);
        string text = await reader.ReadToEndAsync();
        try
        {
            using var document = JsonDocument.Parse(text);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                errors.Add("The body must be a JSON object.");
                return null;
            }
            return document.RootElement.Clone();
        }
        catch (JsonException)
        {
            errors.Add("The body must be valid JSON.");
            return null;
        }
    }

    // RequestId is optional in a body. When the body has one, it must be a string that isn't empty or only spaces.
    // Returns null when there is none, or when it fails, and adds the message in the second case.
    public static string? ReadOptionalRequestId(JsonElement body, List<string> errors)
    {
        if (!body.TryGetProperty("RequestId", out var element))
        {
            return null;
        }
        if (element.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(element.GetString()))
        {
            return element.GetString();
        }
        errors.Add("RequestId must be text that isn't blank.");
        return null;
    }

    // The Test endpoints require RequestId: it must be a string that isn't empty or only spaces.
    public static string? ReadRequestId(JsonElement body, List<string> errors)
    {
        if (body.TryGetProperty("RequestId", out var element)
            && element.ValueKind == JsonValueKind.String
            && !string.IsNullOrWhiteSpace(element.GetString()))
        {
            return element.GetString();
        }
        errors.Add("RequestId is required.");
        return null;
    }
}
```

### `ReferenceServer\seed-quotes.json`

```csharp
[
  {
    "Id": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
    "Amount": 10000,
    "AnnualRate": 0.06,
    "TermMonths": 12,
    "MonthlyPayment": 860.66,
    "Status": "Open"
  },
  {
    "Id": "1a373aef-31f4-51b6-bf79-3b0a6e2971cd",
    "Amount": 5000,
    "AnnualRate": 0.045,
    "TermMonths": 24,
    "MonthlyPayment": 218.24,
    "Status": "Open"
  },
  {
    "Id": "b28b368a-c083-566a-acdb-387a7813eeb2",
    "Amount": 7500,
    "AnnualRate": 0.0525,
    "TermMonths": 36,
    "MonthlyPayment": 225.62,
    "Status": "Open"
  },
  {
    "Id": "5a9d82d6-6c4a-5b81-b670-12de3dcb2bf1",
    "Amount": 12000,
    "AnnualRate": 0.06,
    "TermMonths": 48,
    "MonthlyPayment": 281.82,
    "Status": "Open"
  },
  {
    "Id": "d4f21497-bd34-5490-b4cc-80d912da75ba",
    "Amount": 15000,
    "AnnualRate": 0.0725,
    "TermMonths": 60,
    "MonthlyPayment": 298.79,
    "Status": "Accepted"
  },
  {
    "Id": "39f8327d-ea4d-5393-ae17-797929c5fd28",
    "Amount": 18500,
    "AnnualRate": 0.035,
    "TermMonths": 72,
    "MonthlyPayment": 285.24,
    "Status": "Open"
  },
  {
    "Id": "b3bc8e82-1814-515a-bd8d-f79d2a8922c4",
    "Amount": 20000,
    "AnnualRate": 0.045,
    "TermMonths": 84,
    "MonthlyPayment": 278.0,
    "Status": "Open"
  },
  {
    "Id": "4222bbe7-759c-525d-8081-329434dbd275",
    "Amount": 22500,
    "AnnualRate": 0.0525,
    "TermMonths": 96,
    "MonthlyPayment": 287.53,
    "Status": "Open"
  },
  {
    "Id": "0ed6b2c2-c13e-5aef-b039-2620217d20d5",
    "Amount": 27500,
    "AnnualRate": 0.06,
    "TermMonths": 120,
    "MonthlyPayment": 305.31,
    "Status": "Open"
  },
  {
    "Id": "6c01aa4c-2532-5f00-b554-198c73394410",
    "Amount": 30000,
    "AnnualRate": 0.0725,
    "TermMonths": 144,
    "MonthlyPayment": 312.53,
    "Status": "Accepted"
  },
  {
    "Id": "7d1f144a-0101-597c-a8cd-21d78bf380d6",
    "Amount": 35000,
    "AnnualRate": 0.035,
    "TermMonths": 180,
    "MonthlyPayment": 250.21,
    "Status": "Open"
  },
  {
    "Id": "a564ef2e-68da-5b96-957c-5b2c8df9cd25",
    "Amount": 40000,
    "AnnualRate": 0.045,
    "TermMonths": 240,
    "MonthlyPayment": 253.06,
    "Status": "Open"
  },
  {
    "Id": "5a358646-7d6f-598c-84d6-7666846230e5",
    "Amount": 42500,
    "AnnualRate": 0.0525,
    "TermMonths": 300,
    "MonthlyPayment": 254.68,
    "Status": "Open"
  },
  {
    "Id": "6333058d-cc73-5fb4-a00c-320155e3962d",
    "Amount": 50000,
    "AnnualRate": 0.06,
    "TermMonths": 360,
    "MonthlyPayment": 299.78,
    "Status": "Open"
  },
  {
    "Id": "d10bd2e5-fc86-562a-a3e2-73f7a766fc11",
    "Amount": 62000,
    "AnnualRate": 0.0725,
    "TermMonths": 12,
    "MonthlyPayment": 5371.81,
    "Status": "Accepted"
  },
  {
    "Id": "4f04ca31-67d9-5149-be26-05658a533ab3",
    "Amount": 75000,
    "AnnualRate": 0.035,
    "TermMonths": 24,
    "MonthlyPayment": 3240.2,
    "Status": "Open"
  },
  {
    "Id": "a9689856-63d4-5fa8-9e49-333c0ea5e007",
    "Amount": 88000,
    "AnnualRate": 0.045,
    "TermMonths": 36,
    "MonthlyPayment": 2617.73,
    "Status": "Open"
  },
  {
    "Id": "d4f9922f-6f11-5514-9aa1-c995b16d6c8a",
    "Amount": 95000,
    "AnnualRate": 0.0525,
    "TermMonths": 48,
    "MonthlyPayment": 2198.56,
    "Status": "Open"
  },
  {
    "Id": "ca1a651c-7e78-5e98-a7e7-a8e4155faf82",
    "Amount": 120000,
    "AnnualRate": 0.06,
    "TermMonths": 60,
    "MonthlyPayment": 2319.94,
    "Status": "Open"
  },
  {
    "Id": "9daf2324-ce00-5c3f-8de4-f316ce7d36db",
    "Amount": 150000,
    "AnnualRate": 0.0725,
    "TermMonths": 72,
    "MonthlyPayment": 2575.4,
    "Status": "Accepted"
  },
  {
    "Id": "e7a7d0ed-5367-571d-b71a-d1061da3d204",
    "Amount": 180000,
    "AnnualRate": 0.035,
    "TermMonths": 84,
    "MonthlyPayment": 2419.17,
    "Status": "Open"
  },
  {
    "Id": "0f67d7b9-5de8-5f75-a92c-28a97f517dc1",
    "Amount": 200000,
    "AnnualRate": 0.045,
    "TermMonths": 96,
    "MonthlyPayment": 2484.65,
    "Status": "Open"
  },
  {
    "Id": "f1d23553-ddf6-5ded-b5ee-43862ba191b0",
    "Amount": 225000,
    "AnnualRate": 0.0525,
    "TermMonths": 120,
    "MonthlyPayment": 2414.06,
    "Status": "Open"
  },
  {
    "Id": "20d64562-5601-52b7-b67b-2ff2afe4aaa4",
    "Amount": 250000,
    "AnnualRate": 0.06,
    "TermMonths": 144,
    "MonthlyPayment": 2439.63,
    "Status": "Open"
  },
  {
    "Id": "33731d78-6e03-5abf-abdb-c19b98005a59",
    "Amount": 300000,
    "AnnualRate": 0.0725,
    "TermMonths": 180,
    "MonthlyPayment": 2738.59,
    "Status": "Accepted"
  }
]
```

### `ReferenceServer\Controllers\ApiControllerBase.cs`

```csharp
using LoanCalculator;
using Microsoft.AspNetCore.Mvc;

namespace LoanCalculator.Ch15.Mvc.Controllers;

// The shared answers for every controller. Each error answer is a response base with Success set to false.
public abstract class ApiControllerBase : ControllerBase
{
    protected IActionResult Rejected(int status, string? requestId, List<string> errors) =>
        StatusCode(status, new ResponseBase { RequestId = requestId, Success = false, Errors = errors });

    protected IActionResult RejectUnsupportedType() =>
        Rejected(415, null, new List<string> { "The Content-Type must be application/json." });
}
```

### `ReferenceServer\Controllers\CoreController.cs`

```csharp
using System.Globalization;
using LoanCalculator;
using Microsoft.AspNetCore.Mvc;

namespace LoanCalculator.Ch15.Mvc.Controllers;

// Ping, and the two Test routes. Both Test routes give the same answer.
public sealed class CoreController : ApiControllerBase
{
    [HttpGet("")]
    [ProducesResponseType(200)]
    public ContentResult Index() =>
        Content("Loan Calculator reference server. Try GET /ping.", "text/plain");

    [HttpGet("ping")]
    [ProducesResponseType(200)]
    public ContentResult Ping()
    {
        string stamp = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        return Content($"{stamp} - Loan Calculator is online", "text/plain");
    }

    [HttpPost("test")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(415)]
    public async Task<IActionResult> Test()
    {
        if (!Requests.IsJson(Request))
        {
            return RejectUnsupportedType();
        }
        var errors = new List<string>();
        var body = await Requests.ReadBodyAsync(Request, errors);
        if (body is null)
        {
            return Rejected(400, null, errors);
        }
        string? requestId = Requests.ReadRequestId(body.Value, errors);
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        return Answer(requestId);
    }

    [HttpGet("test/{requestId}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    public IActionResult TestByUrl(string requestId) => Answer(requestId);

    // The one answer both Test routes give: the same RequestId, back as a successful response.
    private IActionResult Answer(string? requestId)
    {
        if (string.IsNullOrWhiteSpace(requestId))
        {
            return Rejected(400, null, new List<string> { "RequestId is required." });
        }
        return Ok(new ResponseBase { RequestId = requestId, Success = true });
    }
}
```

### `ReferenceServer\Controllers\QuotesController.cs`

```csharp
using System.Text.Json;
using LoanCalculator;
using Microsoft.AspNetCore.Mvc;

namespace LoanCalculator.Ch15.Mvc.Controllers;

// The loan quote routes. The quotes live in the store, so they last only as long as the server runs.
public sealed class QuotesController : ApiControllerBase
{
    // The answer every quote route sends: the RequestId when there is one, then Success and Errors, then the quote's fields.
    private static Dictionary<string, object?> Answer(string? requestId, Quote quote)
    {
        var answer = new Dictionary<string, object?>();
        if (requestId is not null)
        {
            answer["RequestId"] = requestId;
        }
        answer["Success"] = true;
        answer["Errors"] = new List<string>();
        answer["Id"] = quote.Id;
        answer["Amount"] = quote.Amount;
        answer["AnnualRate"] = quote.AnnualRate;
        answer["TermMonths"] = quote.TermMonths;
        answer["MonthlyPayment"] = quote.MonthlyPayment;
        answer["Status"] = quote.Status;
        // TotalPaid is the monthly payment times the number of months, rounded to the cent.
        answer["TotalPaid"] = Math.Round(quote.MonthlyPayment * quote.TermMonths, 2);
        return answer;
    }

    [HttpGet("loan-quotes/{id}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public IActionResult GetQuote(string id)
    {
        string? requestId = null;
        if (Request.Query.TryGetValue("RequestId", out var values))
        {
            requestId = values.ToString();
            if (string.IsNullOrWhiteSpace(requestId))
            {
                return Rejected(400, null, new List<string> { "RequestId must be text that isn't blank." });
            }
        }
        Quote? quote = QuoteStore.Find(id);
        if (quote is null)
        {
            return Rejected(404, requestId, new List<string> { $"No quote has the Id {id}." });
        }
        return StatusCode(200, Answer(requestId, quote));
    }

    // Checks that each term is present and is a number. A missing term, or one of the wrong type, adds its message.
    private static List<string> CheckTerms(JsonElement body)
    {
        var errors = new List<string>();
        foreach (string name in new[] { "Amount", "AnnualRate", "TermMonths" })
        {
            if (!body.TryGetProperty(name, out var value))
            {
                errors.Add($"{name} is required.");
                continue;
            }
            if (value.ValueKind != JsonValueKind.Number)
            {
                errors.Add($"{name} must be a number.");
            }
            else if (name == "TermMonths" && !value.TryGetInt32(out _))
            {
                errors.Add("TermMonths must be a whole number.");
            }
        }
        return errors;
    }

    // Reads the body and the optional RequestId. Returns the error answer itself when something is wrong.
    private async Task<(JsonElement? Body, string? RequestId, IActionResult? Error)> ReadRequest()
    {
        if (!Requests.IsJson(Request))
        {
            return (null, null, RejectUnsupportedType());
        }
        var errors = new List<string>();
        var body = await Requests.ReadBodyAsync(Request, errors);
        if (body is null)
        {
            return (null, null, Rejected(400, null, errors));
        }
        string? requestId = Requests.ReadOptionalRequestId(body.Value, errors);
        if (errors.Count > 0)
        {
            return (null, null, Rejected(400, null, errors));
        }
        return (body, requestId, null);
    }

    [HttpPost("loan-quotes")]
    [ProducesResponseType(201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(415)]
    public async Task<IActionResult> CreateQuote()
    {
        var (body, requestId, error) = await ReadRequest();
        if (error is not null)
        {
            return error;
        }
        // Check that each term is present and is a number. Then check the rules, but only when the shapes are right.
        var errors = CheckTerms(body!.Value);
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        JsonElement terms = body.Value;
        decimal amount = terms.GetProperty("Amount").GetDecimal();
        decimal annualRate = terms.GetProperty("AnnualRate").GetDecimal();
        int termMonths = terms.GetProperty("TermMonths").GetInt32();
        errors = Validation.ValidateTerms(amount, annualRate, termMonths);
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        decimal payment = Payment.MonthlyPaymentFor(amount, annualRate, termMonths);
        Quote quote = QuoteStore.Add(amount, annualRate, termMonths, payment);
        Response.Headers.Location = $"/loan-quotes/{quote.Id}";
        return StatusCode(201, Answer(requestId, quote));
    }
}
```

~~~
