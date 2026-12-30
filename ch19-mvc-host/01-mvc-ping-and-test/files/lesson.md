# Complete Files for Ping and Test in ASP.NET Core MVC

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
public class PingAndTestTests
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
}
```

### `ReferenceServer\Program.cs`

```csharp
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
    public ContentResult Index() =>
        Content("Loan Calculator reference server. Try GET /ping.", "text/plain");

    [HttpGet("ping")]
    public ContentResult Ping()
    {
        string stamp = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        return Content($"{stamp} - Loan Calculator is online", "text/plain");
    }

    [HttpPost("test")]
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

~~~
