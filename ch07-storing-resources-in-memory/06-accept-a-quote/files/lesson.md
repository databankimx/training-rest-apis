# Complete Files for Accept a Quote

~~~paths
@all
Copy the files below into your project. Each file is complete, so it replaces the copy you have from an earlier lesson.

@csharp
### `ReferenceServer.Tests\QuoteTests.cs`

```csharp
using System.Text;
using System.Text.Json;
using NUnit.Framework;

namespace LoanCalculator.Ch07.Tests;

[TestFixture]
public class QuoteTests
{
    private static readonly HttpClient Client = new() { BaseAddress = new Uri("http://localhost:5000") };

    private static async Task<(int Status, string? Location, JsonElement Body)> Send(HttpMethod method, string path, string? json = null)
    {
        var request = new HttpRequestMessage(method, path);
        if (json is not null)
        {
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }
        var response = await Client.SendAsync(request);
        string text = await response.Content.ReadAsStringAsync();
        JsonElement body = text.Length == 0 ? default : JsonDocument.Parse(text).RootElement.Clone();
        return ((int)response.StatusCode, response.Headers.Location?.ToString(), body);
    }

    private static async Task<string> CreateQuote()
    {
        var (status, _, body) = await Send(HttpMethod.Post, "/loan-quotes", """{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":12}""");
        Assert.That(status, Is.EqualTo(201));
        return body.GetProperty("Id").GetString()!;
    }

    [Test]
    public async Task List_answers_with_the_quotes_it_holds()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(body.GetProperty("Quotes").ValueKind, Is.EqualTo(JsonValueKind.Array));
        Assert.That(body.TryGetProperty("RequestId", out _), Is.False);
    }

    [Test]
    public async Task List_repeats_the_request_id_when_one_is_sent()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes?RequestId=123ABC");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(body.GetProperty("RequestId").GetString(), Is.EqualTo("123ABC"));
    }

    [Test]
    public async Task Create_answers_201_with_a_location_and_the_quote()
    {
        var (status, location, body) = await Send(HttpMethod.Post, "/loan-quotes", """{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":12}""");
        Assert.That(status, Is.EqualTo(201));
        Assert.That(location, Is.EqualTo($"/loan-quotes/{body.GetProperty("Id").GetString()}"));
        Assert.That(body.GetProperty("RequestId").GetString(), Is.EqualTo("123ABC"));
        Assert.That(body.GetProperty("MonthlyPayment").GetDecimal(), Is.EqualTo(860.66m));
        Assert.That(body.GetProperty("Status").GetString(), Is.EqualTo("Open"));
    }

    [Test]
    public async Task Create_without_a_request_id_still_creates_the_quote()
    {
        var (status, _, body) = await Send(HttpMethod.Post, "/loan-quotes", """{"Amount":10000,"AnnualRate":0.06,"TermMonths":12}""");
        Assert.That(status, Is.EqualTo(201));
        Assert.That(body.TryGetProperty("RequestId", out _), Is.False);
    }

    [Test]
    public async Task Create_with_a_term_outside_its_limit_answers_400()
    {
        var (status, _, body) = await Send(HttpMethod.Post, "/loan-quotes", """{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":0}""");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(body.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Does.Contain("TermMonths must be between 1 and 600."));
    }

    [Test]
    public async Task Read_answers_the_quote_with_its_id()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(body.GetProperty("Id").GetString(), Is.EqualTo("7c9e6679-7425-40de-944b-e07fc1f90ae7"));
        Assert.That(body.GetProperty("Status").GetString(), Is.EqualTo("Open"));
        Assert.That(body.TryGetProperty("RequestId", out _), Is.False);
    }

    [Test]
    public async Task Read_repeats_the_request_id_when_one_is_sent()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7?RequestId=123ABC");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(body.GetProperty("RequestId").GetString(), Is.EqualTo("123ABC"));
    }

    [Test]
    public async Task Read_of_an_unknown_id_answers_404()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes/00000000-0000-0000-0000-000000000000");
        Assert.That(status, Is.EqualTo(404));
        Assert.That(body.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Does.Contain("No quote has the Id 00000000-0000-0000-0000-000000000000."));
    }

    [Test]
    public async Task Read_of_an_unknown_id_repeats_the_request_id()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes/00000000-0000-0000-0000-000000000000?RequestId=123ABC");
        Assert.That(status, Is.EqualTo(404));
        Assert.That(body.GetProperty("RequestId").GetString(), Is.EqualTo("123ABC"));
    }

    [Test]
    public async Task Put_changes_the_terms_and_recomputes_the_payment()
    {
        var id = await CreateQuote();
        var (status, _, body) = await Send(HttpMethod.Put, $"/loan-quotes/{id}", """{"Amount":10000,"AnnualRate":0.06,"TermMonths":24}""");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(body.GetProperty("TermMonths").GetInt32(), Is.EqualTo(24));
        Assert.That(body.GetProperty("MonthlyPayment").GetDecimal(), Is.EqualTo(443.21m));
        Assert.That(body.GetProperty("Status").GetString(), Is.EqualTo("Open"));
    }

    [Test]
    public async Task Put_repeats_the_request_id_when_one_is_sent()
    {
        var id = await CreateQuote();
        var (status, _, body) = await Send(HttpMethod.Put, $"/loan-quotes/{id}", """{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":24}""");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(body.GetProperty("RequestId").GetString(), Is.EqualTo("123ABC"));
    }

    [Test]
    public async Task Put_to_an_unknown_id_answers_404()
    {
        var (status, _, body) = await Send(HttpMethod.Put, "/loan-quotes/00000000-0000-0000-0000-000000000000", """{"Amount":10000,"AnnualRate":0.06,"TermMonths":24}""");
        Assert.That(status, Is.EqualTo(404));
        Assert.That(body.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Does.Contain("No quote has the Id 00000000-0000-0000-0000-000000000000."));
    }

    [Test]
    public async Task Put_with_a_bad_term_answers_400_and_keeps_the_quote()
    {
        var id = await CreateQuote();
        var (status, _, body) = await Send(HttpMethod.Put, $"/loan-quotes/{id}", """{"Amount":10000,"AnnualRate":0.06,"TermMonths":0}""");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(body.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Does.Contain("TermMonths must be between 1 and 600."));
        var (_, _, after) = await Send(HttpMethod.Get, $"/loan-quotes/{id}");
        Assert.That(after.GetProperty("TermMonths").GetInt32(), Is.EqualTo(12));
    }

    [Test]
    public async Task Delete_answers_204_and_the_quote_is_gone()
    {
        var id = await CreateQuote();
        var (status, _, _) = await Send(HttpMethod.Delete, $"/loan-quotes/{id}");
        Assert.That(status, Is.EqualTo(204));
        var (after, _, _) = await Send(HttpMethod.Get, $"/loan-quotes/{id}");
        Assert.That(after, Is.EqualTo(404));
    }

    [Test]
    public async Task Delete_repeats_the_request_id_in_a_header()
    {
        var id = await CreateQuote();
        var response = await Client.DeleteAsync($"/loan-quotes/{id}?RequestId=123ABC");
        Assert.That(response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.NoContent));
        Assert.That(response.Headers.GetValues("RequestId").First(), Is.EqualTo("123ABC"));
    }

    [Test]
    public async Task Delete_without_a_request_id_sends_no_header()
    {
        var id = await CreateQuote();
        var response = await Client.DeleteAsync($"/loan-quotes/{id}");
        Assert.That(response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.NoContent));
        Assert.That(response.Headers.Contains("RequestId"), Is.False);
    }

    [Test]
    public async Task Delete_of_an_unknown_id_answers_404()
    {
        var (status, _, body) = await Send(HttpMethod.Delete, "/loan-quotes/00000000-0000-0000-0000-000000000000?RequestId=123ABC");
        Assert.That(status, Is.EqualTo(404));
        Assert.That(body.GetProperty("RequestId").GetString(), Is.EqualTo("123ABC"));
    }

    [Test]
    public async Task Accept_answers_200_with_the_accepted_quote()
    {
        var id = await CreateQuote();
        var (status, _, body) = await Send(HttpMethod.Post, $"/loan-quotes/{id}/acceptance");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(body.GetProperty("Id").GetString(), Is.EqualTo(id));
        Assert.That(body.GetProperty("Status").GetString(), Is.EqualTo("Accepted"));
    }

    [Test]
    public async Task Accept_twice_answers_409()
    {
        var id = await CreateQuote();
        await Send(HttpMethod.Post, $"/loan-quotes/{id}/acceptance");
        var (status, _, body) = await Send(HttpMethod.Post, $"/loan-quotes/{id}/acceptance");
        Assert.That(status, Is.EqualTo(409));
        Assert.That(body.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Does.Contain("This quote has already been accepted."));
    }

    [Test]
    public async Task Put_after_accept_answers_409()
    {
        var id = await CreateQuote();
        await Send(HttpMethod.Post, $"/loan-quotes/{id}/acceptance");
        var (status, _, body) = await Send(HttpMethod.Put, $"/loan-quotes/{id}", """{"Amount":10000,"AnnualRate":0.06,"TermMonths":24}""");
        Assert.That(status, Is.EqualTo(409));
        Assert.That(body.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Does.Contain("An accepted quote can't be changed."));
    }

    [Test]
    public async Task Accept_repeats_the_request_id_from_the_body()
    {
        var id = await CreateQuote();
        var (status, _, body) = await Send(HttpMethod.Post, $"/loan-quotes/{id}/acceptance", """{"RequestId":"123ABC"}""");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(body.GetProperty("RequestId").GetString(), Is.EqualTo("123ABC"));
    }

    [Test]
    public async Task Accept_of_an_unknown_id_answers_404()
    {
        var (status, _, body) = await Send(HttpMethod.Post, "/loan-quotes/00000000-0000-0000-0000-000000000000/acceptance");
        Assert.That(status, Is.EqualTo(404));
        Assert.That(body.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Does.Contain("No quote has the Id 00000000-0000-0000-0000-000000000000."));
    }
}
```

### `ReferenceServer\Program.cs`

```csharp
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
app.MapControllers();
app.Run();
```

### `ReferenceServer\QuoteStore.cs`

```csharp
using System.Collections.Concurrent;

namespace LoanCalculator.Ch01.ReferenceServer;

// One stored loan quote. The record can't be changed in place, so a change makes a new copy of it.
public sealed record Quote(string Id, decimal Amount, decimal AnnualRate, int TermMonths, decimal MonthlyPayment, string Status);

// The in-memory store for loan quotes. It lives as long as the server process does.
// Each operation is safe on its own, but two operations that depend on each other can still interleave.
public static class QuoteStore
{
    // The quote that is here when the server starts. The lessons use its Id, so each request has a quote to work on.
    public const string SeedId = "7c9e6679-7425-40de-944b-e07fc1f90ae7";
    private static readonly ConcurrentDictionary<string, Quote> quotes = new(new[]
    {
        new KeyValuePair<string, Quote>(SeedId, new Quote(SeedId, 10000m, 0.06m, 12, 860.66m, "Open")),
    });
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

namespace LoanCalculator.Ch01.ReferenceServer;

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

namespace LoanCalculator.Ch01.ReferenceServer.Controllers;

// The shared responses for every controller. Each error answer is a response base with Success set to false.
public abstract class ApiControllerBase : ControllerBase
{
    protected IActionResult Rejected(int status, string? requestId, List<string> errors) =>
        StatusCode(status, new ResponseBase { RequestId = requestId, Success = false, Errors = errors });

    protected IActionResult RejectUnsupportedType() =>
        Rejected(415, null, new List<string> { "The Content-Type must be application/json." });
}
```

### `ReferenceServer\Controllers\CalculatorController.cs`

```csharp
using System.Text.Json;
using LoanCalculator;
using Microsoft.AspNetCore.Mvc;

namespace LoanCalculator.Ch01.ReferenceServer.Controllers;

// The calculation endpoints. They store nothing: each one takes the loan terms and returns the result.
public sealed class CalculatorController : ApiControllerBase
{
    // POST /calculate-payment checks the body and the loan terms, and then works out the monthly payment.
    [HttpPost("calculate-payment")]
    public async Task<IActionResult> CalculatePayment()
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
        string? requestId = Requests.ReadOptionalRequestId(body.Value, errors);
        if (errors.Count > 0)
        {
            return Rejected(400, null, errors);
        }
        errors.AddRange(CheckTermsPresent(body.Value));
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        LoanRequest loan = body.Value.Deserialize<LoanRequest>()!;
        errors.AddRange(Validation.ValidateTerms(loan.Amount, loan.AnnualRate, loan.TermMonths));
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        decimal payment = Payment.MonthlyPaymentFor(loan.Amount, loan.AnnualRate, loan.TermMonths);
        return Ok(new PaymentResponse { RequestId = requestId, MonthlyPayment = payment });
    }

    // Checks that each loan term is present and a number. A missing term, or one of the wrong type, adds its message.
    private static List<string> CheckTermsPresent(JsonElement body)
    {
        var errors = new List<string>();
        foreach (string name in new[] { "Amount", "AnnualRate", "TermMonths" })
        {
            if (!body.TryGetProperty(name, out var value))
            {
                errors.Add($"{name} is required.");
            }
            else if (value.ValueKind != JsonValueKind.Number)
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
}
```

### `ReferenceServer\Controllers\CoreController.cs`

```csharp
using System.Globalization;
using LoanCalculator;
using Microsoft.AspNetCore.Mvc;

namespace LoanCalculator.Ch01.ReferenceServer.Controllers;

// Ping, and the two Test endpoints. Both Test endpoints give the same answer.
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

    // The one answer both Test endpoints give: the same RequestId, back as a successful response.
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
using System.Globalization;
using System.Text.Json;
using LoanCalculator;
using Microsoft.AspNetCore.Mvc;

namespace LoanCalculator.Ch01.ReferenceServer.Controllers;

// The loan quote endpoints. The quotes live in QuoteStore, so they last only as long as the server runs.
public sealed class QuotesController : ApiControllerBase
{
    // Reads the body and its optional RequestId. When the body isn't usable, the error answer comes back instead.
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

    // Checks each term that's present is a number. When allRequired is true, a missing term also adds its message.
    private static List<string> CheckTerms(JsonElement body, bool allRequired)
    {
        var errors = new List<string>();
        foreach (string name in new[] { "Amount", "AnnualRate", "TermMonths" })
        {
            if (!body.TryGetProperty(name, out var value))
            {
                if (allRequired)
                {
                    errors.Add($"{name} is required.");
                }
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

    // The answer for a quote: RequestId first, but only when the request sent one. Then the quote's own fields.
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
        return answer;
    }

    // POST /loan-quotes checks the body and the terms, works out the payment, and stores the quote.
        // POST /loan-quotes creates a quote and answers 201 Created.
    [HttpPost("loan-quotes")]
    public async Task<IActionResult> CreateQuote()
    {
        // Read the body and the optional RequestId. ReadRequest sends the error answer itself when something is wrong.
        var (body, requestId, error) = await ReadRequest();
        if (error is not null)
        {
            return error;
        }
        // Check that each term is present and is a number.
        var errors = CheckTerms(body!.Value, allRequired: true);
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        // Turn the body into a LoanRequest, then check the rules for the terms.
        LoanRequest loan = body.Value.Deserialize<LoanRequest>()!;
        errors.AddRange(Validation.ValidateTerms(loan.Amount, loan.AnnualRate, loan.TermMonths));
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        // Work out the payment, then store the new quote. Its status starts as Open.
        decimal payment = Payment.MonthlyPaymentFor(loan.Amount, loan.AnnualRate, loan.TermMonths);
        Quote quote = QuoteStore.Add(loan.Amount, loan.AnnualRate, loan.TermMonths, payment);
        // Point the Location header at the new quote, then answer 201 Created.
        Response.Headers.Location = $"/loan-quotes/{quote.Id}";
        return StatusCode(201, Answer(requestId, quote));
    }

    // A GET has no body, so RequestId comes from the query string. It's optional, with the same rule.
    [HttpGet("loan-quotes")]
    public IActionResult ListQuotes()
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
        // The answer leaves RequestId out when the request didn't send one.
        var answer = new Dictionary<string, object?>();
        if (requestId is not null)
        {
            answer["RequestId"] = requestId;
        }
        answer["Success"] = true;
        answer["Errors"] = new List<string>();
        answer["Quotes"] = QuoteStore.All();
        return StatusCode(200, answer);
    }

    // GET /loan-quotes/{id} answers with one quote. RequestId comes from the query string, as on the list route.
        // GET /loan-quotes/{id} answers with one quote, or 404 when the store doesn't hold it.
    [HttpGet("loan-quotes/{id}")]
    public IActionResult GetQuote(string id)
    {
        // A GET has no body, so the RequestId comes from the query string. It's optional.
        string? requestId = null;
        if (Request.Query.TryGetValue("RequestId", out var values))
        {
            requestId = values.ToString();
            // If the caller sent a RequestId, it must be text that isn't blank.
            if (string.IsNullOrWhiteSpace(requestId))
            {
                return Rejected(400, null, new List<string> { "RequestId must be text that isn't blank." });
            }
        }
        // Look up the quote by its Id. A null result means the store doesn't hold it.
        Quote? quote = QuoteStore.Find(id);
        if (quote is null)
        {
            return Rejected(404, requestId, new List<string> { $"No quote has the Id {id}." });
        }
        // Answer 200 OK with the quote.
        return StatusCode(200, Answer(requestId, quote));
    }

    // PUT /loan-quotes/{id} replaces the terms of an open quote. The payment is worked out again.
        // PUT /loan-quotes/{id} replaces the terms of an open quote. The payment is worked out again.
    [HttpPut("loan-quotes/{id}")]
    public async Task<IActionResult> ChangeQuote(string id)
    {
        // Read the body and the optional RequestId.
        var (body, requestId, error) = await ReadRequest();
        if (error is not null)
        {
            return error;
        }
        // The quote must exist before it can be changed.
        Quote? existing = QuoteStore.Find(id);
        if (existing is null)
        {
            return Rejected(404, requestId, new List<string> { $"No quote has the Id {id}." });
        }
        // An accepted quote can't be changed.
        if (existing.Status == "Accepted")
        {
            return Rejected(409, requestId, new List<string> { "An accepted quote can't be changed." });
        }
        // A PUT replaces all three terms, so each one must be present and a number.
        var errors = CheckTerms(body!.Value, allRequired: true);
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        // Check the rules for the new terms.
        LoanRequest loan = body.Value.Deserialize<LoanRequest>()!;
        errors.AddRange(Validation.ValidateTerms(loan.Amount, loan.AnnualRate, loan.TermMonths));
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        // Work out the payment for the new terms, and replace the quote. The status is kept.
        decimal payment = Payment.MonthlyPaymentFor(loan.Amount, loan.AnnualRate, loan.TermMonths);
        Quote changed = QuoteStore.Replace(id, loan.Amount, loan.AnnualRate, loan.TermMonths, payment);
        // Answer 200 OK with the changed quote.
        return StatusCode(200, Answer(requestId, changed));
    }

    // DELETE /loan-quotes/{id} removes a quote. A successful delete has no body, so RequestId comes back in a header.
        // DELETE /loan-quotes/{id} removes a quote. A successful delete has no body, so RequestId comes back in a header.
    [HttpDelete("loan-quotes/{id}")]
    public IActionResult DeleteQuote(string id)
    {
        // A DELETE has no body, so the RequestId comes from the query string. It's optional.
        string? requestId = null;
        if (Request.Query.TryGetValue("RequestId", out var values))
        {
            requestId = values.ToString();
            // If the caller sent a RequestId, it must be text that isn't blank.
            if (string.IsNullOrWhiteSpace(requestId))
            {
                return Rejected(400, null, new List<string> { "RequestId must be text that isn't blank." });
            }
        }
        // Remove the quote. Remove returns false when the store didn't hold it.
        if (!QuoteStore.Remove(id))
        {
            return Rejected(404, requestId, new List<string> { $"No quote has the Id {id}." });
        }
        // A 204 has no body, so the RequestId goes in a header, and only when the request sent one.
        if (requestId is not null)
        {
            Response.Headers["RequestId"] = requestId;
        }
        // Answer 204 No Content.
        return NoContent();
    }

    // POST /loan-quotes/{id}/acceptance accepts an open quote. The body is optional, and it can carry RequestId.
        // POST /loan-quotes/{id}/acceptance accepts an open quote. The body is optional, and it can carry RequestId.
    [HttpPost("loan-quotes/{id}/acceptance")]
    public async Task<IActionResult> AcceptQuote(string id)
    {
        // Read the body only when the request has one. An empty request has no RequestId.
        string? requestId = null;
        if (Request.ContentLength is > 0)
        {
            var (_, rid, error) = await ReadRequest();
            if (error is not null)
            {
                return error;
            }
            requestId = rid;
        }
        // The quote must exist.
        Quote? quote = QuoteStore.Find(id);
        if (quote is null)
        {
            return Rejected(404, requestId, new List<string> { $"No quote has the Id {id}." });
        }
        // A quote can only be accepted once.
        if (quote.Status == "Accepted")
        {
            return Rejected(409, requestId, new List<string> { "This quote has already been accepted." });
        }
        // Accept the quote, and answer 200 OK with the accepted quote.
        return StatusCode(200, Answer(requestId, QuoteStore.Accept(id)));
    }
}
```

@python
### `ch01_reference_server\__init__.py`

```python
"""The reference server for the loan calculator in Python. It grows one chapter at a time."""
```

### `ch01_reference_server\app.py`

```python
"""The reference server for the loan calculator in Python, built on FastAPI.

Start it from your project folder with `python -m ch01_reference_server.app`.
It listens on http://localhost:5000.
"""
import json
from datetime import datetime, timezone

import uvicorn
from fastapi import FastAPI, Request
from fastapi import Response
from fastapi.responses import JSONResponse, PlainTextResponse
from loancalculator.payment import monthly_payment
from loancalculator.validation import validate_terms
from ch01_reference_server import store

# Without this setting, GET /test/ would redirect to /test. With it, a missing value gets a 404.
app = FastAPI(title="Loan Calculator", version="1.0", redirect_slashes=False)


def is_json(request: Request) -> bool:
    return request.headers.get("content-type", "").lower().startswith("application/json")


def rejected(status: int, request_id: str | None, errors: list) -> JSONResponse:
    body = {}
    if request_id is not None:
        body["RequestId"] = request_id
    body["Success"] = False
    body["Errors"] = errors
    return JSONResponse(body, status_code=status)


def unsupported_type() -> JSONResponse:
    return rejected(415, None, ["The Content-Type must be application/json."])


@app.get("/")
def index():
    return PlainTextResponse("Loan Calculator reference server. Try GET /ping.")


@app.get("/ping")
def ping():
    stamp = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    return PlainTextResponse(f"{stamp} - Loan Calculator is online")


def test_answer(request_id) -> JSONResponse:
    """The one answer both Test endpoints give: the same RequestId, back as a successful response."""
    if not (isinstance(request_id, str) and request_id.strip()):
        return rejected(400, None, ["RequestId is required."])
    return JSONResponse({"RequestId": request_id, "Success": True, "Errors": []})


@app.post("/test")
async def test(request: Request):
    if not is_json(request):
        return unsupported_type()
    try:
        body = json.loads(await request.body())
    except ValueError:
        return rejected(400, None, ["The body must be valid JSON."])
    if not isinstance(body, dict):
        return rejected(400, None, ["The body must be a JSON object."])
    return test_answer(body.get("RequestId"))


@app.get("/test/{request_id}")
def test_by_url(request_id: str):
    return test_answer(request_id)


def check_terms_present(body: dict) -> list:
    """Checks that each loan term is present and a number. A missing term, or one of the wrong type, adds its message."""
    errors = []
    for name in ("Amount", "AnnualRate", "TermMonths"):
        if name not in body:
            errors.append(f"{name} is required.")
        elif isinstance(body[name], bool) or not isinstance(body[name], (int, float)):
            errors.append(f"{name} must be a number.")
        elif name == "TermMonths" and not isinstance(body[name], int):
            errors.append("TermMonths must be a whole number.")
    return errors


@app.post("/calculate-payment")
async def calculate_payment(request: Request):
    if not is_json(request):
        return unsupported_type()
    try:
        body = json.loads(await request.body())
    except ValueError:
        return rejected(400, None, ["The body must be valid JSON."])
    if not isinstance(body, dict):
        return rejected(400, None, ["The body must be a JSON object."])
    errors = []
    request_id = read_request_id(body, errors)
    if errors:
        return rejected(400, None, errors)
    errors = check_terms_present(body)
    if not errors:
        errors = validate_terms(body["Amount"], body["AnnualRate"], body["TermMonths"])
    if errors:
        return rejected(400, request_id, errors)
    payment = monthly_payment(body["Amount"], body["AnnualRate"], body["TermMonths"])
    return JSONResponse({**envelope(request_id), "MonthlyPayment": float(payment)})


# The loan quote endpoints. The quotes live in the store, so they last only as long as the server runs.

def envelope(request_id, **data) -> dict:
    """The response base comes first, then the answer's own data. RequestId appears only when the request sent one."""
    answer = {} if request_id is None else {"RequestId": request_id}
    answer.update({"Success": True, "Errors": [], **data})
    return answer


def read_request_id(body: dict, errors: list) -> str | None:
    """RequestId is optional in a body. When the body has one, it must be text that isn't blank."""
    if "RequestId" not in body:
        return None
    value = body["RequestId"]
    if isinstance(value, str) and value.strip():
        return value
    errors.append("RequestId must be text that isn't blank.")
    return None


def read_query_request_id(request: Request, errors: list) -> str | None:
    """A GET has no body, so RequestId comes from the query string. It's optional, with the same rule."""
    if "RequestId" not in request.query_params:
        return None
    value = request.query_params["RequestId"]
    if value.strip():
        return value
    errors.append("RequestId must be text that isn't blank.")
    return None


def check_terms(body: dict, required: bool) -> list:
    """Checks each term that's present is a number. When required is True, a missing term also adds its message."""
    errors = []
    for name in ("Amount", "AnnualRate", "TermMonths"):
        if name not in body:
            if required:
                errors.append(f"{name} is required.")
            continue
        value = body[name]
        if isinstance(value, bool) or not isinstance(value, (int, float)):
            errors.append(f"{name} must be a number.")
        elif name == "TermMonths" and not isinstance(value, int):
            errors.append("TermMonths must be a whole number.")
    return errors


async def read_body(request: Request):
    """Reads a JSON object. Returns (body, None), or (None, the error answer)."""
    if not is_json(request):
        return None, unsupported_type()
    try:
        body = json.loads(await request.body())
    except ValueError:
        return None, rejected(400, None, ["The body must be valid JSON."])
    if not isinstance(body, dict):
        return None, rejected(400, None, ["The body must be a JSON object."])
    return body, None


@app.post("/loan-quotes")
async def create_quote(request: Request):
    # Read the body. This returns an error answer when the content type or the JSON is wrong.
    body, error = await read_body(request)
    if error is not None:
        return error
    # Check the optional RequestId. If it's present, it must be text that isn't blank.
    errors = []
    request_id = read_request_id(body, errors)
    if errors:
        return rejected(400, None, errors)
    # Check that each term is present and is a number.
    errors = check_terms(body, required=True)
    # Check the rules for the terms. Skip them when a term is missing or isn't a number.
    if not errors:
        errors = validate_terms(body["Amount"], body["AnnualRate"], body["TermMonths"])
    if errors:
        return rejected(400, request_id, errors)
    # Work out the payment, then store the new quote. Its status starts as Open.
    payment = monthly_payment(body["Amount"], body["AnnualRate"], body["TermMonths"])
    quote = store.add(body["Amount"], body["AnnualRate"], body["TermMonths"], float(payment))
    # Answer 201 Created, and point the Location header at the new quote.
    return JSONResponse(envelope(request_id, **quote), status_code=201, headers={"Location": f"/loan-quotes/{quote['Id']}"})


@app.get("/loan-quotes")
def list_quotes(request: Request):
    errors = []
    request_id = read_query_request_id(request, errors)
    if errors:
        return rejected(400, None, errors)
    return JSONResponse(envelope(request_id, Quotes=store.all_quotes()))


@app.get("/loan-quotes/{quote_id}")
def get_quote(quote_id: str, request: Request):
    # A GET has no body, so the RequestId comes from the query string. It's optional.
    errors = []
    request_id = read_query_request_id(request, errors)
    if errors:
        return rejected(400, None, errors)
    # Look up the quote by its Id. None means the store doesn't hold it.
    quote = store.find(quote_id)
    if quote is None:
        return rejected(404, request_id, [f"No quote has the Id {quote_id}."])
    # Answer 200 OK with the quote.
    return JSONResponse(envelope(request_id, **quote))


@app.put("/loan-quotes/{quote_id}")
async def change_quote(quote_id: str, request: Request):
    # Read the body, as the create route does.
    body, error = await read_body(request)
    if error is not None:
        return error
    # Check the optional RequestId.
    errors = []
    request_id = read_request_id(body, errors)
    if errors:
        return rejected(400, None, errors)
    # The quote must exist before it can be changed.
    quote = store.find(quote_id)
    if quote is None:
        return rejected(404, request_id, [f"No quote has the Id {quote_id}."])
    # An accepted quote can't be changed.
    if quote["Status"] == "Accepted":
        return rejected(409, request_id, ["An accepted quote can't be changed."])
    # A PUT replaces all three terms, so each one must be present and a number.
    errors = check_terms(body, required=True)
    if not errors:
        errors = validate_terms(body["Amount"], body["AnnualRate"], body["TermMonths"])
    if errors:
        return rejected(400, request_id, errors)
    # Work out the payment for the new terms, and replace the quote. The status is kept.
    payment = monthly_payment(body["Amount"], body["AnnualRate"], body["TermMonths"])
    changed = store.replace(quote_id, body["Amount"], body["AnnualRate"], body["TermMonths"], float(payment))
    # Answer 200 OK with the changed quote.
    return JSONResponse(envelope(request_id, **changed))


@app.delete("/loan-quotes/{quote_id}")
def delete_quote(quote_id: str, request: Request):
    # A DELETE has no body, so the RequestId comes from the query string. It's optional.
    errors = []
    request_id = read_query_request_id(request, errors)
    if errors:
        return rejected(400, None, errors)
    # Remove the quote. remove returns False when the store didn't hold it.
    if not store.remove(quote_id):
        return rejected(404, request_id, [f"No quote has the Id {quote_id}."])
    # A 204 has no body, so the RequestId goes in a header, and only when the request sent one.
    headers = {} if request_id is None else {"RequestId": request_id}
    # Answer 204 No Content.
    return Response(status_code=204, headers=headers)


@app.post("/loan-quotes/{quote_id}/acceptance")
async def accept_quote(quote_id: str, request: Request):
    # The body is optional. Read it only when the request sent one.
    body = {}
    if (await request.body()).strip():
        body, error = await read_body(request)
        if error is not None:
            return error
    # Check the optional RequestId.
    errors = []
    request_id = read_request_id(body, errors)
    if errors:
        return rejected(400, None, errors)
    # The quote must exist.
    quote = store.find(quote_id)
    if quote is None:
        return rejected(404, request_id, [f"No quote has the Id {quote_id}."])
    # A quote can only be accepted once.
    if quote["Status"] == "Accepted":
        return rejected(409, request_id, ["This quote has already been accepted."])
    # Accept the quote, and answer 200 OK with the accepted quote.
    accepted = store.accept(quote_id)
    return JSONResponse(envelope(request_id, **accepted))


if __name__ == "__main__":
    uvicorn.run(app, host="localhost", port=5000)
```

### `ch01_reference_server\store.py`

```python
"""The in-memory store for loan quotes. It lives as long as the server process does."""
import uuid

# The quote that is here when the server starts. The lessons use its Id, so each request has a quote to work on.
SEED_ID = "7c9e6679-7425-40de-944b-e07fc1f90ae7"
_quotes: dict[str, dict] = {
    SEED_ID: {"Id": SEED_ID, "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12, "MonthlyPayment": 860.66, "Status": "Open"},
}


def all_quotes() -> list[dict]:
    return list(_quotes.values())


def find(quote_id: str) -> dict | None:
    return _quotes.get(quote_id)


def replace(quote_id: str, amount, annual_rate, term_months, payment: float) -> dict:
    quote = {
        "Id": quote_id,
        "Amount": amount,
        "AnnualRate": annual_rate,
        "TermMonths": term_months,
        "MonthlyPayment": payment,
        "Status": _quotes[quote_id]["Status"],
    }
    _quotes[quote_id] = quote
    return quote


def remove(quote_id: str) -> bool:
    return _quotes.pop(quote_id, None) is not None


def accept(quote_id: str) -> dict:
    quote = {**_quotes[quote_id], "Status": "Accepted"}
    _quotes[quote_id] = quote
    return quote


def add(amount, annual_rate, term_months, payment: float) -> dict:
    quote_id = str(uuid.uuid4())
    quote = {
        "Id": quote_id,
        "Amount": amount,
        "AnnualRate": annual_rate,
        "TermMonths": term_months,
        "MonthlyPayment": payment,
        "Status": "Open",
    }
    _quotes[quote_id] = quote
    return quote
```

### `tests\test.py`

```python
# Automatic checks for the loan quote stage. The server must already be running on port 5000.
import json
import urllib.error
import urllib.request

BASE = "http://localhost:5000"


def call(method, path, body=None):
    data = None if body is None else json.dumps(body).encode("utf-8")
    request = urllib.request.Request(f"{BASE}{path}", data=data, headers={"Content-Type": "application/json"}, method=method)
    try:
        with urllib.request.urlopen(request, timeout=5) as response:
            status, headers, text = response.status, response.headers, response.read().decode("utf-8")
    except urllib.error.HTTPError as error:
        status, headers, text = error.code, error.headers, error.read().decode("utf-8")
    return status, headers, (json.loads(text) if text else None)


def create_quote():
    status, _, answer = call("POST", "/loan-quotes", {"RequestId": "123ABC", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12})
    assert status == 201
    return answer["Id"]


def test_list_answers_with_the_quotes_it_holds():
    status, _, answer = call("GET", "/loan-quotes")
    assert status == 200
    assert answer["Success"] is True
    assert isinstance(answer["Quotes"], list)
    assert "RequestId" not in answer


def test_list_repeats_the_request_id_when_one_is_sent():
    status, _, answer = call("GET", "/loan-quotes?RequestId=123ABC")
    assert status == 200
    assert answer["RequestId"] == "123ABC"


def test_create_answers_201_with_a_location_and_the_quote():
    status, headers, answer = call("POST", "/loan-quotes", {"RequestId": "123ABC", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12})
    assert status == 201
    assert headers["Location"] == f"/loan-quotes/{answer['Id']}"
    assert answer["RequestId"] == "123ABC"
    assert abs(answer["MonthlyPayment"] - 860.66) < 0.005
    assert answer["Status"] == "Open"


def test_create_without_a_request_id_still_creates_the_quote():
    status, _, answer = call("POST", "/loan-quotes", {"Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12})
    assert status == 201
    assert "RequestId" not in answer


def test_create_with_a_term_outside_its_limit_answers_400():
    status, _, answer = call("POST", "/loan-quotes", {"RequestId": "123ABC", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 0})
    assert status == 400
    assert "TermMonths must be between 1 and 600." in answer["Errors"]


READ_SEED_ID = "7c9e6679-7425-40de-944b-e07fc1f90ae7"


def test_read_answers_the_quote_with_its_id():
    status, _, answer = call("GET", f"/loan-quotes/{READ_SEED_ID}")
    assert status == 200
    assert answer["Id"] == READ_SEED_ID
    assert answer["Status"] == "Open"
    assert "RequestId" not in answer


def test_read_repeats_the_request_id_when_one_is_sent():
    status, _, answer = call("GET", f"/loan-quotes/{READ_SEED_ID}?RequestId=123ABC")
    assert status == 200
    assert answer["RequestId"] == "123ABC"


def test_read_of_an_unknown_id_answers_404():
    status, _, answer = call("GET", "/loan-quotes/00000000-0000-0000-0000-000000000000")
    assert status == 404
    assert answer["Errors"] == ["No quote has the Id 00000000-0000-0000-0000-000000000000."]
    assert "RequestId" not in answer


def test_read_of_an_unknown_id_repeats_the_request_id():
    status, _, answer = call("GET", "/loan-quotes/00000000-0000-0000-0000-000000000000?RequestId=123ABC")
    assert status == 404
    assert answer["RequestId"] == "123ABC"


def test_put_changes_the_terms_and_recomputes_the_payment():
    quote_id = create_quote()
    status, _, answer = call("PUT", f"/loan-quotes/{quote_id}", {"Amount": 10000, "AnnualRate": 0.06, "TermMonths": 24})
    assert status == 200
    assert answer["Id"] == quote_id
    assert answer["TermMonths"] == 24
    assert abs(answer["MonthlyPayment"] - 443.21) < 0.005
    assert answer["Status"] == "Open"


def test_put_repeats_the_request_id_when_one_is_sent():
    quote_id = create_quote()
    status, _, answer = call("PUT", f"/loan-quotes/{quote_id}", {"RequestId": "123ABC", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 24})
    assert status == 200
    assert answer["RequestId"] == "123ABC"


def test_put_to_an_unknown_id_answers_404():
    status, _, answer = call("PUT", "/loan-quotes/00000000-0000-0000-0000-000000000000", {"Amount": 10000, "AnnualRate": 0.06, "TermMonths": 24})
    assert status == 404
    assert answer["Errors"] == ["No quote has the Id 00000000-0000-0000-0000-000000000000."]


def test_put_with_a_bad_term_answers_400_and_keeps_the_quote():
    quote_id = create_quote()
    status, _, answer = call("PUT", f"/loan-quotes/{quote_id}", {"Amount": 10000, "AnnualRate": 0.06, "TermMonths": 0})
    assert status == 400
    assert "TermMonths must be between 1 and 600." in answer["Errors"]
    _, _, after = call("GET", f"/loan-quotes/{quote_id}")
    assert after["TermMonths"] == 12


def test_delete_answers_204_and_the_quote_is_gone():
    quote_id = create_quote()
    status, _, answer = call("DELETE", f"/loan-quotes/{quote_id}")
    assert status == 204
    assert answer is None
    status, _, _ = call("GET", f"/loan-quotes/{quote_id}")
    assert status == 404


def test_delete_repeats_the_request_id_in_a_header():
    quote_id = create_quote()
    status, headers, _ = call("DELETE", f"/loan-quotes/{quote_id}?RequestId=123ABC")
    assert status == 204
    assert headers["RequestId"] == "123ABC"


def test_delete_without_a_request_id_sends_no_header():
    quote_id = create_quote()
    _, headers, _ = call("DELETE", f"/loan-quotes/{quote_id}")
    assert headers.get("RequestId") is None


def test_delete_of_an_unknown_id_answers_404():
    status, _, answer = call("DELETE", "/loan-quotes/00000000-0000-0000-0000-000000000000?RequestId=123ABC")
    assert status == 404
    assert answer["Errors"] == ["No quote has the Id 00000000-0000-0000-0000-000000000000."]
    assert answer["RequestId"] == "123ABC"


def test_accept_answers_200_with_the_accepted_quote():
    quote_id = create_quote()
    status, _, answer = call("POST", f"/loan-quotes/{quote_id}/acceptance")
    assert status == 200
    assert answer["Id"] == quote_id
    assert answer["Status"] == "Accepted"


def test_accept_twice_answers_409():
    quote_id = create_quote()
    call("POST", f"/loan-quotes/{quote_id}/acceptance")
    status, _, answer = call("POST", f"/loan-quotes/{quote_id}/acceptance")
    assert status == 409
    assert answer["Errors"] == ["This quote has already been accepted."]


def test_put_after_accept_answers_409():
    quote_id = create_quote()
    call("POST", f"/loan-quotes/{quote_id}/acceptance")
    status, _, answer = call("PUT", f"/loan-quotes/{quote_id}", {"Amount": 10000, "AnnualRate": 0.06, "TermMonths": 24})
    assert status == 409
    assert answer["Errors"] == ["An accepted quote can't be changed."]


def test_accept_repeats_the_request_id_from_the_body():
    quote_id = create_quote()
    status, _, answer = call("POST", f"/loan-quotes/{quote_id}/acceptance", {"RequestId": "123ABC"})
    assert status == 200
    assert answer["RequestId"] == "123ABC"


def test_accept_of_an_unknown_id_answers_404():
    status, _, answer = call("POST", "/loan-quotes/00000000-0000-0000-0000-000000000000/acceptance")
    assert status == 404
    assert answer["Errors"] == ["No quote has the Id 00000000-0000-0000-0000-000000000000."]
```

@javascript
### `server.js`

```javascript
// The reference server for the loan calculator in JavaScript, built on Express.
// Start it from your project folder with `node server.js`.
// It listens on http://localhost:5000.
import express from "express";
import { monthlyPayment } from "./loancalculator/payment.js";
import { validateTerms } from "./loancalculator/validation.js";
import { acceptQuote, addQuote, allQuotes, findQuote, removeQuote, replaceQuote } from "./store.js";

const app = express();
app.disable("x-powered-by");

// Read every body as text, so the checks can run before any parsing.
app.use(express.text({ type: () => true, limit: "1mb" }));

function isJson(req) {
  return (req.headers["content-type"] ?? "").toLowerCase().startsWith("application/json");
}

function rejected(res, status, requestId, errors) {
  const body = {};
  if (requestId !== null) body.RequestId = requestId;
  body.Success = false;
  body.Errors = errors;
  res.status(status).json(body);
}

app.get("/", (req, res) => {
  res.type("text/plain").send("Loan Calculator reference server. Try GET /ping.");
});

app.get("/ping", (req, res) => {
  const stamp = new Date().toISOString().replace(/\.\d{3}Z$/, "Z");
  res.type("text/plain").send(`${stamp} - Loan Calculator is online`);
});

// The one answer both Test endpoints give: the same RequestId, back as a successful response.
function testAnswer(res, requestId) {
  if (typeof requestId !== "string" || requestId.trim() === "") {
    return rejected(res, 400, null, ["RequestId is required."]);
  }
  res.json({ RequestId: requestId, Success: true, Errors: [] });
}

app.post("/test", (req, res) => {
  if (!isJson(req)) {
    return rejected(res, 415, null, ["The Content-Type must be application/json."]);
  }
  let body;
  try {
    body = JSON.parse(req.body ?? "");
  } catch {
    return rejected(res, 400, null, ["The body must be valid JSON."]);
  }
  if (body === null || typeof body !== "object" || Array.isArray(body)) {
    return rejected(res, 400, null, ["The body must be a JSON object."]);
  }
  return testAnswer(res, body.RequestId);
});

app.get("/test/:requestId", (req, res) => testAnswer(res, req.params.requestId));

// Checks that each loan term is present and a number. A missing term, or one of the wrong type, adds its message.
function checkTermsPresent(body) {
  const errors = [];
  for (const name of ["Amount", "AnnualRate", "TermMonths"]) {
    const value = body[name];
    if (!(name in body)) errors.push(`${name} is required.`);
    else if (typeof value !== "number") errors.push(`${name} must be a number.`);
    else if (name === "TermMonths" && !Number.isInteger(value)) errors.push("TermMonths must be a whole number.");
  }
  return errors;
}

// POST /calculate-payment checks the body and the loan terms, and then works out the monthly payment.
app.post("/calculate-payment", (req, res) => {
  if (!isJson(req)) {
    return rejected(res, 415, null, ["The Content-Type must be application/json."]);
  }
  let body;
  try {
    body = JSON.parse(req.body ?? "");
  } catch {
    return rejected(res, 400, null, ["The body must be valid JSON."]);
  }
  if (body === null || typeof body !== "object" || Array.isArray(body)) {
    return rejected(res, 400, null, ["The body must be a JSON object."]);
  }
  const requestErrors = [];
  const requestId = readRequestId(body, requestErrors);
  if (requestErrors.length > 0) return rejected(res, 400, null, requestErrors);
  let errors = checkTermsPresent(body);
  if (errors.length === 0) errors = validateTerms(body.Amount, body.AnnualRate, body.TermMonths);
  if (errors.length > 0) return rejected(res, 400, requestId, errors);
  const payment = monthlyPayment(body.Amount, body.AnnualRate, body.TermMonths);
  res.json({ ...answer(requestId, {}), MonthlyPayment: Number(payment.toString()) });
});

// The loan quote endpoints. The quotes live in the store, so they last only as long as the server runs.
// The response base comes first, then the answer's own data. RequestId appears only when the request sent one.
function answer(requestId, data) {
  const base = requestId === null ? {} : { RequestId: requestId };
  return { ...base, Success: true, Errors: [], ...data };
}

// RequestId is optional in a body. When the body has one, it must be text that isn't blank.
function readRequestId(body, errors) {
  if (!("RequestId" in body)) return null;
  const value = body.RequestId;
  if (typeof value === "string" && value.trim() !== "") return value;
  errors.push("RequestId must be text that isn't blank.");
  return null;
}

// A GET has no body, so RequestId comes from the query string. It's optional, with the same rule.
function readQueryRequestId(req, errors) {
  if (!("RequestId" in req.query)) return null;
  const value = req.query.RequestId;
  if (typeof value === "string" && value.trim() !== "") return value;
  errors.push("RequestId must be text that isn't blank.");
  return null;
}

// Checks each term that's present is a number. When required is true, a missing term also adds its message.
function checkTerms(body, required) {
  const errors = [];
  for (const name of ["Amount", "AnnualRate", "TermMonths"]) {
    if (!(name in body)) {
      if (required) errors.push(`${name} is required.`);
      continue;
    }
    const value = body[name];
    if (typeof value !== "number") errors.push(`${name} must be a number.`);
    else if (name === "TermMonths" && !Number.isInteger(value)) errors.push("TermMonths must be a whole number.");
  }
  return errors;
}

// Reads a JSON object. Returns the object, or null after it has written the error answer.
function readBody(req, res) {
  if (!isJson(req)) {
    rejected(res, 415, null, ["The Content-Type must be application/json."]);
    return null;
  }
  let body;
  try {
    body = JSON.parse(req.body ?? "");
  } catch {
    rejected(res, 400, null, ["The body must be valid JSON."]);
    return null;
  }
  if (body === null || typeof body !== "object" || Array.isArray(body)) {
    rejected(res, 400, null, ["The body must be a JSON object."]);
    return null;
  }
  return body;
}

app.post("/loan-quotes", (req, res) => {
  // Read the body. readBody sends the error answer itself when the content type or the JSON is wrong.
  const body = readBody(req, res);
  if (body === null) return;
  // Check the optional RequestId. If it's present, it must be text that isn't blank.
  const errors = [];
  const requestId = readRequestId(body, errors);
  if (errors.length > 0) return rejected(res, 400, null, errors);
  // Check that each term is present and is a number. Then check the rules, but only when the shapes are right.
  let problems = checkTerms(body, true);
  if (problems.length === 0) problems = validateTerms(body.Amount, body.AnnualRate, body.TermMonths);
  if (problems.length > 0) return rejected(res, 400, requestId, problems);
  // Work out the payment, then store the new quote. Its status starts as Open.
  const payment = monthlyPayment(body.Amount, body.AnnualRate, body.TermMonths);
  const quote = addQuote(body.Amount, body.AnnualRate, body.TermMonths, Number(payment.toString()));
  // Answer 201 Created, and point the Location header at the new quote.
  res.status(201).set("Location", `/loan-quotes/${quote.Id}`).json(answer(requestId, quote));
});

app.get("/loan-quotes", (req, res) => {
  const errors = [];
  const requestId = readQueryRequestId(req, errors);
  if (errors.length > 0) return rejected(res, 400, null, errors);
  res.json(answer(requestId, { Quotes: allQuotes() }));
});

app.get("/loan-quotes/:id", (req, res) => {
  // A GET has no body, so the RequestId comes from the query string. It's optional.
  const errors = [];
  const requestId = readQueryRequestId(req, errors);
  if (errors.length > 0) return rejected(res, 400, null, errors);
  // Look up the quote by its Id. An undefined result means the store doesn't hold it.
  const quote = findQuote(req.params.id);
  if (!quote) return rejected(res, 404, requestId, [`No quote has the Id ${req.params.id}.`]);
  // Answer 200 OK with the quote.
  res.json(answer(requestId, quote));
});

app.put("/loan-quotes/:id", (req, res) => {
  // Read the body, as the create route does.
  const body = readBody(req, res);
  if (body === null) return;
  // Check the optional RequestId.
  const errors = [];
  const requestId = readRequestId(body, errors);
  if (errors.length > 0) return rejected(res, 400, null, errors);
  // The quote must exist before it can be changed.
  const quote = findQuote(req.params.id);
  if (!quote) return rejected(res, 404, requestId, [`No quote has the Id ${req.params.id}.`]);
  // An accepted quote can't be changed.
  if (quote.Status === "Accepted") return rejected(res, 409, requestId, ["An accepted quote can't be changed."]);
  // A PUT replaces all three terms, so check each one, then check the rules.
  let problems = checkTerms(body, true);
  if (problems.length === 0) problems = validateTerms(body.Amount, body.AnnualRate, body.TermMonths);
  if (problems.length > 0) return rejected(res, 400, requestId, problems);
  // Work out the payment for the new terms, and replace the quote. The status is kept.
  const payment = monthlyPayment(body.Amount, body.AnnualRate, body.TermMonths);
  const changed = replaceQuote(req.params.id, body.Amount, body.AnnualRate, body.TermMonths, Number(payment.toString()));
  // Answer 200 OK with the changed quote.
  res.json(answer(requestId, changed));
});

app.delete("/loan-quotes/:id", (req, res) => {
  // A DELETE has no body, so the RequestId comes from the query string. It's optional.
  const errors = [];
  const requestId = readQueryRequestId(req, errors);
  if (errors.length > 0) return rejected(res, 400, null, errors);
  // Remove the quote. removeQuote returns false when the store didn't hold it.
  if (!removeQuote(req.params.id)) return rejected(res, 404, requestId, [`No quote has the Id ${req.params.id}.`]);
  // A 204 has no body, so the RequestId goes in a header, and only when the request sent one.
  if (requestId !== null) res.set("RequestId", requestId);
  // Answer 204 No Content.
  res.status(204).end();
});

app.post("/loan-quotes/:id/acceptance", (req, res) => {
  // The body is optional. Read it only when the request sent one.
  let body = {};
  if (typeof req.body === "string" && req.body.trim() !== "") {
    body = readBody(req, res);
    if (body === null) return;
  }
  // Check the optional RequestId.
  const errors = [];
  const requestId = readRequestId(body, errors);
  if (errors.length > 0) return rejected(res, 400, null, errors);
  // The quote must exist.
  const quote = findQuote(req.params.id);
  if (!quote) return rejected(res, 404, requestId, [`No quote has the Id ${req.params.id}.`]);
  // A quote can only be accepted once.
  if (quote.Status === "Accepted") return rejected(res, 409, requestId, ["This quote has already been accepted."]);
  // Accept the quote, and answer 200 OK with the accepted quote.
  res.json(answer(requestId, acceptQuote(req.params.id)));
});

app.listen(5000, "localhost", () => {
  console.log("Now listening on http://localhost:5000");
});
```

### `store.js`

```javascript
// The in-memory store for loan quotes. It lives as long as the server process does.
import { randomUUID } from "node:crypto";

// The quote that is here when the server starts. The lessons use its Id, so each request has a quote to work on.
const SEED_ID = "7c9e6679-7425-40de-944b-e07fc1f90ae7";
const quotes = new Map([
  [SEED_ID, { Id: SEED_ID, Amount: 10000, AnnualRate: 0.06, TermMonths: 12, MonthlyPayment: 860.66, Status: "Open" }],
]);

export function allQuotes() {
  return [...quotes.values()];
}

export function findQuote(id) {
  return quotes.get(id);
}

export function replaceQuote(id, amount, annualRate, termMonths, payment) {
  const quote = {
    Id: id,
    Amount: amount,
    AnnualRate: annualRate,
    TermMonths: termMonths,
    MonthlyPayment: payment,
    Status: quotes.get(id).Status,
  };
  quotes.set(id, quote);
  return quote;
}

export function removeQuote(id) {
  return quotes.delete(id);
}

export function acceptQuote(id) {
  const quote = { ...quotes.get(id), Status: "Accepted" };
  quotes.set(id, quote);
  return quote;
}

export function addQuote(amount, annualRate, termMonths, payment) {
  const quote = {
    Id: randomUUID(),
    Amount: amount,
    AnnualRate: annualRate,
    TermMonths: termMonths,
    MonthlyPayment: payment,
    Status: "Open",
  };
  quotes.set(quote.Id, quote);
  return quote;
}
```

### `tests\test.js`

```javascript
// Automatic checks for the loan quote stage. The server must already be running on port 5000.
import { test } from "node:test";
import assert from "node:assert/strict";

const BASE = "http://localhost:5000";

async function call(method, path, body) {
  const response = await fetch(`${BASE}${path}`, {
    method,
    headers: { "Content-Type": "application/json" },
    body: body === undefined ? undefined : JSON.stringify(body),
  });
  const text = await response.text();
  return { status: response.status, location: response.headers.get("Location"), answer: text ? JSON.parse(text) : null };
}

async function createQuote() {
  const { status, answer } = await call("POST", "/loan-quotes", { RequestId: "123ABC", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 });
  assert.equal(status, 201);
  return answer.Id;
}

test("list answers with the quotes it holds", async () => {
  const { status, answer } = await call("GET", "/loan-quotes");
  assert.equal(status, 200);
  assert.equal(answer.Success, true);
  assert.ok(Array.isArray(answer.Quotes));
});

test("list repeats the request id when one is sent", async () => {
  const { status, answer } = await call("GET", "/loan-quotes?RequestId=123ABC");
  assert.equal(status, 200);
  assert.equal(answer.RequestId, "123ABC");
});

test("create answers 201 with a location and the quote", async () => {
  const { status, location, answer } = await call("POST", "/loan-quotes", { RequestId: "123ABC", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 });
  assert.equal(status, 201);
  assert.equal(location, `/loan-quotes/${answer.Id}`);
  assert.equal(answer.RequestId, "123ABC");
  assert.equal(answer.MonthlyPayment, 860.66);
  assert.equal(answer.Status, "Open");
});

test("create without a request id still creates the quote", async () => {
  const { status, answer } = await call("POST", "/loan-quotes", { Amount: 10000, AnnualRate: 0.06, TermMonths: 12 });
  assert.equal(status, 201);
  assert.equal("RequestId" in answer, false);
});

test("create with a term outside its limit answers 400", async () => {
  const { status, answer } = await call("POST", "/loan-quotes", { RequestId: "123ABC", Amount: 10000, AnnualRate: 0.06, TermMonths: 0 });
  assert.equal(status, 400);
  assert.ok(answer.Errors.includes("TermMonths must be between 1 and 600."));
});

const READ_SEED_ID = "7c9e6679-7425-40de-944b-e07fc1f90ae7";

test("read answers the quote with its id", async () => {
  const { status, answer } = await call("GET", `/loan-quotes/${READ_SEED_ID}`);
  assert.equal(status, 200);
  assert.equal(answer.Id, READ_SEED_ID);
  assert.equal(answer.Status, "Open");
  assert.equal("RequestId" in answer, false);
});

test("read repeats the request id when one is sent", async () => {
  const { status, answer } = await call("GET", `/loan-quotes/${READ_SEED_ID}?RequestId=123ABC`);
  assert.equal(status, 200);
  assert.equal(answer.RequestId, "123ABC");
});

test("read of an unknown id answers 404", async () => {
  const { status, answer } = await call("GET", "/loan-quotes/00000000-0000-0000-0000-000000000000");
  assert.equal(status, 404);
  assert.deepEqual(answer.Errors, ["No quote has the Id 00000000-0000-0000-0000-000000000000."]);
  assert.equal("RequestId" in answer, false);
});

test("read of an unknown id repeats the request id", async () => {
  const { status, answer } = await call("GET", "/loan-quotes/00000000-0000-0000-0000-000000000000?RequestId=123ABC");
  assert.equal(status, 404);
  assert.equal(answer.RequestId, "123ABC");
});

test("put changes the terms and recomputes the payment", async () => {
  const id = await createQuote();
  const { status, answer } = await call("PUT", `/loan-quotes/${id}`, { Amount: 10000, AnnualRate: 0.06, TermMonths: 24 });
  assert.equal(status, 200);
  assert.equal(answer.Id, id);
  assert.equal(answer.TermMonths, 24);
  assert.equal(answer.MonthlyPayment, 443.21);
  assert.equal(answer.Status, "Open");
});

test("put repeats the request id when one is sent", async () => {
  const id = await createQuote();
  const { status, answer } = await call("PUT", `/loan-quotes/${id}`, { RequestId: "123ABC", Amount: 10000, AnnualRate: 0.06, TermMonths: 24 });
  assert.equal(status, 200);
  assert.equal(answer.RequestId, "123ABC");
});

test("put to an unknown id answers 404", async () => {
  const { status, answer } = await call("PUT", "/loan-quotes/00000000-0000-0000-0000-000000000000", { Amount: 10000, AnnualRate: 0.06, TermMonths: 24 });
  assert.equal(status, 404);
  assert.deepEqual(answer.Errors, ["No quote has the Id 00000000-0000-0000-0000-000000000000."]);
});

test("put with a bad term answers 400 and keeps the quote", async () => {
  const id = await createQuote();
  const { status, answer } = await call("PUT", `/loan-quotes/${id}`, { Amount: 10000, AnnualRate: 0.06, TermMonths: 0 });
  assert.equal(status, 400);
  assert.ok(answer.Errors.includes("TermMonths must be between 1 and 600."));
  const after = await call("GET", `/loan-quotes/${id}`);
  assert.equal(after.answer.TermMonths, 12);
});

test("delete answers 204 and the quote is gone", async () => {
  const id = await createQuote();
  const { status, answer } = await call("DELETE", `/loan-quotes/${id}`);
  assert.equal(status, 204);
  assert.equal(answer, null);
  const after = await call("GET", `/loan-quotes/${id}`);
  assert.equal(after.status, 404);
});

test("delete repeats the request id in a header", async () => {
  const id = await createQuote();
  const response = await fetch(`${BASE}/loan-quotes/${id}?RequestId=123ABC`, { method: "DELETE" });
  assert.equal(response.status, 204);
  assert.equal(response.headers.get("RequestId"), "123ABC");
});

test("delete without a request id sends no header", async () => {
  const id = await createQuote();
  const response = await fetch(`${BASE}/loan-quotes/${id}`, { method: "DELETE" });
  assert.equal(response.status, 204);
  assert.equal(response.headers.get("RequestId"), null);
});

test("delete of an unknown id answers 404", async () => {
  const { status, answer } = await call("DELETE", "/loan-quotes/00000000-0000-0000-0000-000000000000?RequestId=123ABC");
  assert.equal(status, 404);
  assert.deepEqual(answer.Errors, ["No quote has the Id 00000000-0000-0000-0000-000000000000."]);
  assert.equal(answer.RequestId, "123ABC");
});

test("accept answers 200 with the accepted quote", async () => {
  const id = await createQuote();
  const { status, answer } = await call("POST", `/loan-quotes/${id}/acceptance`);
  assert.equal(status, 200);
  assert.equal(answer.Id, id);
  assert.equal(answer.Status, "Accepted");
});

test("accept twice answers 409", async () => {
  const id = await createQuote();
  await call("POST", `/loan-quotes/${id}/acceptance`);
  const { status, answer } = await call("POST", `/loan-quotes/${id}/acceptance`);
  assert.equal(status, 409);
  assert.deepEqual(answer.Errors, ["This quote has already been accepted."]);
});

test("put after accept answers 409", async () => {
  const id = await createQuote();
  await call("POST", `/loan-quotes/${id}/acceptance`);
  const { status, answer } = await call("PUT", `/loan-quotes/${id}`, { Amount: 10000, AnnualRate: 0.06, TermMonths: 24 });
  assert.equal(status, 409);
  assert.deepEqual(answer.Errors, ["An accepted quote can't be changed."]);
});

test("accept repeats the request id from the body", async () => {
  const id = await createQuote();
  const { status, answer } = await call("POST", `/loan-quotes/${id}/acceptance`, { RequestId: "123ABC" });
  assert.equal(status, 200);
  assert.equal(answer.RequestId, "123ABC");
});

test("accept of an unknown id answers 404", async () => {
  const { status, answer } = await call("POST", "/loan-quotes/00000000-0000-0000-0000-000000000000/acceptance");
  assert.equal(status, 404);
  assert.deepEqual(answer.Errors, ["No quote has the Id 00000000-0000-0000-0000-000000000000."]);
});
```

~~~
