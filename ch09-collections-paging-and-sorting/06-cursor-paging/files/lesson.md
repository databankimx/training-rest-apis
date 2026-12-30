# Complete Files for Cursor Paging

~~~paths
@all
Copy the files below into your project. Each file is complete, so it replaces the copy you have from an earlier lesson.

@csharp
### `ReferenceServer.Tests\QuoteTests.cs`

```csharp
using System.Globalization;
using System.Text;
using System.Text.Json;
using NUnit.Framework;

namespace LoanCalculator.Ch07.Tests;

[TestFixture]
public class QuoteTests
{
    private static readonly HttpClient Client = new() { BaseAddress = new Uri("http://localhost:5000") };

    private const string SortMessage = "sort must be Id, Amount, AnnualRate, TermMonths, or MonthlyPayment, with an optional leading -.";
    private const string PageMessage = "page must be a whole number of 1 or more.";
    private const string PageSizeMessage = "pageSize must be a whole number from 1 to 100.";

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

    private static async Task<string> CreateQuote(string amount = "10000")
    {
        var (status, _, body) = await Send(HttpMethod.Post, "/loan-quotes", $$"""{"RequestId":"123ABC","Amount":{{amount}},"AnnualRate":0.06,"TermMonths":12}""");
        Assert.That(status, Is.EqualTo(201));
        return body.GetProperty("Id").GetString()!;
    }

    private static async Task EnsureQuotes(int minimum)
    {
        var (_, _, body) = await Send(HttpMethod.Get, "/loan-quotes");
        while (body.GetProperty("TotalCount").GetInt32() < minimum)
        {
            await CreateQuote();
            (_, _, body) = await Send(HttpMethod.Get, "/loan-quotes");
        }
    }

    private static List<string> IdsOf(JsonElement body) =>
        body.GetProperty("Quotes").EnumerateArray().Select(q => q.GetProperty("Id").GetString()!).ToList();

    [Test]
    public async Task The_list_answers_with_an_array_of_quotes()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(body.GetProperty("Quotes").ValueKind, Is.EqualTo(JsonValueKind.Array));
    }

    [Test]
    public async Task The_default_page_holds_ten_quotes()
    {
        await EnsureQuotes(10);
        var (_, _, body) = await Send(HttpMethod.Get, "/loan-quotes");
        Assert.That(body.GetProperty("Page").GetInt32(), Is.EqualTo(1));
        Assert.That(body.GetProperty("PageSize").GetInt32(), Is.EqualTo(10));
        Assert.That(IdsOf(body), Has.Count.EqualTo(10));
    }

    [Test]
    public async Task Creating_a_quote_raises_the_total_count_by_one()
    {
        var (_, _, before) = await Send(HttpMethod.Get, "/loan-quotes");
        await CreateQuote();
        var (_, _, after) = await Send(HttpMethod.Get, "/loan-quotes");
        Assert.That(after.GetProperty("TotalCount").GetInt32(), Is.EqualTo(before.GetProperty("TotalCount").GetInt32() + 1));
    }

    [Test]
    public async Task The_second_page_holds_the_next_quotes()
    {
        await EnsureQuotes(20);
        var (_, _, first) = await Send(HttpMethod.Get, "/loan-quotes?page=1&pageSize=10");
        var (_, _, second) = await Send(HttpMethod.Get, "/loan-quotes?page=2&pageSize=10");
        Assert.That(second.GetProperty("Page").GetInt32(), Is.EqualTo(2));
        Assert.That(IdsOf(second), Has.Count.EqualTo(10));
        Assert.That(IdsOf(second).Intersect(IdsOf(first)), Is.Empty);
    }

    [Test]
    public async Task A_page_past_the_end_is_empty()
    {
        var (_, _, first) = await Send(HttpMethod.Get, "/loan-quotes");
        int total = first.GetProperty("TotalCount").GetInt32();
        var (status, _, later) = await Send(HttpMethod.Get, $"/loan-quotes?page={total / 10 + 2}");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(IdsOf(later), Is.Empty);
        Assert.That(later.GetProperty("TotalCount").GetInt32(), Is.EqualTo(total));
    }

    [Test]
    public async Task A_page_below_one_answers_400()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes?page=0");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(body.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Is.EqualTo(new[] { PageMessage }));
    }

    [Test]
    public async Task A_page_size_below_one_answers_400()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes?pageSize=0");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(body.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Is.EqualTo(new[] { PageSizeMessage }));
    }

    [Test]
    public async Task A_page_size_of_one_hundred_is_the_largest_allowed()
    {
        await EnsureQuotes(101);
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes?pageSize=100");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(body.GetProperty("PageSize").GetInt32(), Is.EqualTo(100));
        Assert.That(IdsOf(body), Has.Count.EqualTo(100));
    }

    [Test]
    public async Task A_page_size_above_one_hundred_answers_400()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes?pageSize=101");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(body.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Is.EqualTo(new[] { PageSizeMessage }));
    }

    [Test]
    public async Task A_page_with_more_after_it_has_a_next_link()
    {
        await EnsureQuotes(11);
        var (_, _, body) = await Send(HttpMethod.Get, "/loan-quotes?page=1&pageSize=10");
        Assert.That(body.GetProperty("Next").GetString(), Is.EqualTo("/loan-quotes?page=2&pageSize=10"));
    }

    [Test]
    public async Task Following_the_next_link_reaches_the_next_page()
    {
        await EnsureQuotes(11);
        var (_, _, first) = await Send(HttpMethod.Get, "/loan-quotes?pageSize=10");
        var (status, _, second) = await Send(HttpMethod.Get, first.GetProperty("Next").GetString()!);
        Assert.That(status, Is.EqualTo(200));
        Assert.That(second.GetProperty("Page").GetInt32(), Is.EqualTo(2));
    }

    [Test]
    public async Task The_next_link_keeps_the_sort()
    {
        await EnsureQuotes(11);
        var (_, _, body) = await Send(HttpMethod.Get, "/loan-quotes?sort=Amount&pageSize=10");
        Assert.That(body.GetProperty("Next").GetString(), Is.EqualTo("/loan-quotes?sort=Amount&page=2&pageSize=10"));
    }

    [Test]
    public async Task The_last_page_has_no_next_link()
    {
        var (_, _, first) = await Send(HttpMethod.Get, "/loan-quotes?pageSize=10");
        int total = first.GetProperty("TotalCount").GetInt32();
        var (_, _, body) = await Send(HttpMethod.Get, $"/loan-quotes?page={(total + 9) / 10}&pageSize=10");
        Assert.That(body.GetProperty("Next").ValueKind, Is.EqualTo(JsonValueKind.Null));
    }

    private const string CursorStart = "00000000-0000-0000-0000-000000000000";
    private const string AfterBlankMessage = "after must be the Id of a quote, not blank.";
    private const string AfterPageMessage = "after can't be used with page. Send only the Next address to move through the list.";
    private const string AfterSortMessage = "after works only in Id order. Leave out sort, or use sort=Id.";

    [Test]
    public async Task A_cursor_returns_quotes_after_the_given_id_in_id_order()
    {
        var (_, _, body) = await Send(HttpMethod.Get, $"/loan-quotes?after={CursorStart}&pageSize=5");
        var ids = IdsOf(body);
        Assert.That(ids, Has.Count.EqualTo(5));
        Assert.That(ids, Is.EqualTo(ids.OrderBy(x => x, StringComparer.Ordinal).ToList()));
        Assert.That(body.GetProperty("Page").ValueKind, Is.EqualTo(JsonValueKind.Null));
    }

    [Test]
    public async Task The_cursor_next_link_continues_without_repeats()
    {
        await EnsureQuotes(12);
        var (_, _, first) = await Send(HttpMethod.Get, $"/loan-quotes?after={CursorStart}&pageSize=5");
        var (_, _, second) = await Send(HttpMethod.Get, first.GetProperty("Next").GetString()!);
        var firstIds = IdsOf(first);
        var secondIds = IdsOf(second);
        Assert.That(secondIds, Has.Count.EqualTo(5));
        Assert.That(string.CompareOrdinal(secondIds[0], firstIds[^1]) > 0, Is.True);
    }

    [Test]
    public async Task Walking_with_next_visits_every_quote_once()
    {
        await EnsureQuotes(30);
        var (_, _, body) = await Send(HttpMethod.Get, $"/loan-quotes?after={CursorStart}&pageSize=7");
        int total = body.GetProperty("TotalCount").GetInt32();
        var seen = new List<string>();
        while (true)
        {
            seen.AddRange(IdsOf(body));
            if (body.GetProperty("Next").ValueKind == JsonValueKind.Null)
            {
                break;
            }
            (_, _, body) = await Send(HttpMethod.Get, body.GetProperty("Next").GetString()!);
        }
        Assert.That(seen, Has.Count.EqualTo(total));
        Assert.That(seen.Distinct().Count(), Is.EqualTo(total));
    }

    [Test]
    public async Task After_with_page_answers_400()
    {
        var (status, _, body) = await Send(HttpMethod.Get, $"/loan-quotes?after={CursorStart}&page=2");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(body.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Is.EqualTo(new[] { AfterPageMessage }));
    }

    [Test]
    public async Task After_with_a_sort_answers_400()
    {
        var (status, _, body) = await Send(HttpMethod.Get, $"/loan-quotes?after={CursorStart}&sort=Amount");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(body.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Is.EqualTo(new[] { AfterSortMessage }));
    }

    [Test]
    public async Task A_blank_after_answers_400()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes?after=");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(body.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Is.EqualTo(new[] { AfterBlankMessage }));
    }

    [Test]
    public async Task Sort_by_amount_puts_the_smallest_first()
    {
        var (_, _, body) = await Send(HttpMethod.Get, "/loan-quotes?sort=Amount");
        var amounts = body.GetProperty("Quotes").EnumerateArray().Select(q => q.GetProperty("Amount").GetDecimal()).ToList();
        Assert.That(amounts, Is.EqualTo(amounts.OrderBy(x => x).ToList()));
    }

    [Test]
    public async Task Sort_by_negative_amount_puts_the_largest_first()
    {
        var (_, _, body) = await Send(HttpMethod.Get, "/loan-quotes?sort=-Amount");
        var amounts = body.GetProperty("Quotes").EnumerateArray().Select(q => q.GetProperty("Amount").GetDecimal()).ToList();
        Assert.That(amounts, Is.EqualTo(amounts.OrderByDescending(x => x).ToList()));
    }

    [Test]
    public async Task Ties_are_broken_by_id()
    {
        await CreateQuote("999999");
        await CreateQuote("999999");
        var (_, _, body) = await Send(HttpMethod.Get, "/loan-quotes?sort=-Amount&pageSize=100");
        var ids = body.GetProperty("Quotes").EnumerateArray()
            .Where(q => q.GetProperty("Amount").GetDecimal() == 999999m)
            .Select(q => q.GetProperty("Id").GetString()!)
            .ToList();
        Assert.That(ids.Count, Is.GreaterThanOrEqualTo(2));
        Assert.That(ids, Is.EqualTo(ids.OrderBy(x => x, StringComparer.Ordinal).ToList()));
    }

    [Test]
    public async Task An_unknown_sort_answers_400()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes?sort=Nope");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(body.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Is.EqualTo(new[] { SortMessage }));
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
using System.IO;
using System.Text.Json;

namespace LoanCalculator.Ch01.ReferenceServer;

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
    "Status": "Open"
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
    "Status": "Open"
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
    "Status": "Open"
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
    "Status": "Open"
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
    "Status": "Open"
  }
]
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

    // The fields a list can be sorted by. The names are the same as the quote's fields.
    private static readonly string[] SortFields = { "Id", "Amount", "AnnualRate", "TermMonths", "MonthlyPayment" };
    private const string SortMessage = "sort must be Id, Amount, AnnualRate, TermMonths, or MonthlyPayment, with an optional leading -.";
    private const string PageMessage = "page must be a whole number of 1 or more.";
    private const string PageSizeMessage = "pageSize must be a whole number from 1 to 100.";
    private const string AfterBlankMessage = "after must be the Id of a quote, not blank.";
    private const string AfterPageMessage = "after can't be used with page. Send only the Next address to move through the list.";
    private const string AfterSortMessage = "after works only in Id order. Leave out sort, or use sort=Id.";

    // GET /loan-quotes lists the quotes. sort orders them, and ties keep the Id order.
    [HttpGet("loan-quotes")]
    public IActionResult ListQuotes()
    {
        // A GET has no body, so RequestId comes from the query string. It's optional, with the same rule.
        string? requestId = null;
        if (Request.Query.TryGetValue("RequestId", out var values))
        {
            requestId = values.ToString();
            if (string.IsNullOrWhiteSpace(requestId))
            {
                return Rejected(400, null, new List<string> { "RequestId must be text that isn't blank." });
            }
        }
        // sort names the field to order by. A leading - sorts descending. The default is Id.
        string sortValue = Request.Query.TryGetValue("sort", out var sortValues) ? sortValues.ToString() : "Id";
        bool descending = sortValue.StartsWith('-');
        string field = descending ? sortValue[1..] : sortValue;
        if (!SortFields.Contains(field))
        {
            return Rejected(400, requestId, new List<string> { SortMessage });
        }
        // Order by Id first. OrderBy and OrderByDescending are stable, so ties keep the Id order.
        var byId = QuoteStore.All().OrderBy(q => q.Id, StringComparer.Ordinal);
        IEnumerable<Quote> ordered = field switch
        {
            "Amount" => descending ? byId.OrderByDescending(q => q.Amount) : byId.OrderBy(q => q.Amount),
            "AnnualRate" => descending ? byId.OrderByDescending(q => q.AnnualRate) : byId.OrderBy(q => q.AnnualRate),
            "TermMonths" => descending ? byId.OrderByDescending(q => q.TermMonths) : byId.OrderBy(q => q.TermMonths),
            "MonthlyPayment" => descending ? byId.OrderByDescending(q => q.MonthlyPayment) : byId.OrderBy(q => q.MonthlyPayment),
            _ => descending ? byId.OrderByDescending(q => q.Id, StringComparer.Ordinal) : byId,
        };
        // The answer leaves RequestId out when the request didn't send one.
        var answer = new Dictionary<string, object?>();
        if (requestId is not null)
        {
            answer["RequestId"] = requestId;
        }
        answer["Success"] = true;
        answer["Errors"] = new List<string>();
        // page picks which slice of the sorted list to answer, counting from 1. pageSize says how many quotes a slice holds.
        string pageValue = Request.Query.TryGetValue("page", out var pageValues) ? pageValues.ToString() : "1";
        string pageSizeValue = Request.Query.TryGetValue("pageSize", out var pageSizeValues) ? pageSizeValues.ToString() : "10";
        if (!int.TryParse(pageValue, NumberStyles.None, CultureInfo.InvariantCulture, out int page) || page < 1)
        {
            return Rejected(400, requestId, new List<string> { PageMessage });
        }
        if (!int.TryParse(pageSizeValue, NumberStyles.None, CultureInfo.InvariantCulture, out int pageSize) || pageSize < 1 || pageSize > 100)
        {
            return Rejected(400, requestId, new List<string> { PageSizeMessage });
        }
        // Skip the quotes on the earlier pages, then take one page's worth. A page past the end is empty.
        var all = ordered.ToList();
        // after is a cursor: the Id of the last quote the caller saw. It works only in Id order, and it replaces page.
        if (Request.Query.TryGetValue("after", out var afterValues))
        {
            string after = afterValues.ToString();
            if (string.IsNullOrWhiteSpace(after))
            {
                return Rejected(400, requestId, new List<string> { AfterBlankMessage });
            }
            if (Request.Query.ContainsKey("page"))
            {
                return Rejected(400, requestId, new List<string> { AfterPageMessage });
            }
            if (Request.Query.ContainsKey("sort") && sortValue != "Id")
            {
                return Rejected(400, requestId, new List<string> { AfterSortMessage });
            }
            // Ids are compared as text, which keeps the same order as the Id sort above.
            var remaining = all.Where(q => string.CompareOrdinal(q.Id, after) > 0).ToList();
            var cursorItems = remaining.Take(pageSize).ToList();
            string? cursorNext = null;
            if (remaining.Count > pageSize)
            {
                cursorNext = $"/loan-quotes?after={Uri.EscapeDataString(cursorItems[^1].Id)}&pageSize={pageSize}";
            }
            answer["Quotes"] = cursorItems;
            answer["Page"] = null;
            answer["PageSize"] = pageSize;
            answer["TotalCount"] = all.Count;
            answer["Next"] = cursorNext;
            return StatusCode(200, answer);
        }
        long skip = (long)(page - 1) * pageSize;
        var items = skip >= all.Count ? new List<Quote>() : all.Skip((int)skip).Take(pageSize).ToList();
        // Next is the address of the page after this one, or null on the last page. It keeps the sort and the page size.
        string? next = null;
        if (skip + pageSize < all.Count)
        {
            string sortPart = Request.Query.ContainsKey("sort") ? $"sort={Uri.EscapeDataString(sortValue)}&" : "";
            next = $"/loan-quotes?{sortPart}page={page + 1}&pageSize={pageSize}";
        }
        answer["Quotes"] = items;
        answer["Next"] = next;
        answer["Page"] = page;
        answer["PageSize"] = pageSize;
        answer["TotalCount"] = all.Count;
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
from urllib.parse import urlencode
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


SORT_FIELDS = ("Id", "Amount", "AnnualRate", "TermMonths", "MonthlyPayment")
SORT_MESSAGE = "sort must be Id, Amount, AnnualRate, TermMonths, or MonthlyPayment, with an optional leading -."
PAGE_MESSAGE = "page must be a whole number of 1 or more."
PAGE_SIZE_MESSAGE = "pageSize must be a whole number from 1 to 100."
AFTER_BLANK_MESSAGE = "after must be the Id of a quote, not blank."
AFTER_PAGE_MESSAGE = "after can't be used with page. Send only the Next address to move through the list."
AFTER_SORT_MESSAGE = "after works only in Id order. Leave out sort, or use sort=Id."


@app.get("/loan-quotes")
def list_quotes(request: Request):
    # The RequestId comes from the query string. It's optional.
    errors = []
    request_id = read_query_request_id(request, errors)
    if errors:
        return rejected(400, None, errors)
    # sort names the field to order by. A leading - sorts descending. The default is Id.
    sort_value = request.query_params.get("sort", "Id")
    descending = sort_value.startswith("-")
    field = sort_value[1:] if descending else sort_value
    if field not in SORT_FIELDS:
        return rejected(400, request_id, [SORT_MESSAGE])
    # Order by Id first, so ties keep the Id order. Python's sort is stable, so the second sort keeps that order.
    by_id = sorted(store.all_quotes(), key=lambda quote: quote["Id"])
    ordered = sorted(by_id, key=lambda quote: quote[field], reverse=descending)
    # page picks which slice of the sorted list to answer, counting from 1. pageSize says how many quotes a slice holds.
    page_text = request.query_params.get("page", "1")
    page_size_text = request.query_params.get("pageSize", "10")
    if not page_text.isdigit() or int(page_text) < 1:
        return rejected(400, request_id, [PAGE_MESSAGE])
    if not page_size_text.isdigit() or not 1 <= int(page_size_text) <= 100:
        return rejected(400, request_id, [PAGE_SIZE_MESSAGE])
    page = int(page_text)
    page_size = int(page_size_text)
    # after is a cursor: the Id of the last quote the caller saw. It works only in Id order, and it replaces page.
    if "after" in request.query_params:
        after = request.query_params.get("after", "")
        if after.strip() == "":
            return rejected(400, request_id, [AFTER_BLANK_MESSAGE])
        if "page" in request.query_params:
            return rejected(400, request_id, [AFTER_PAGE_MESSAGE])
        if "sort" in request.query_params and sort_value != "Id":
            return rejected(400, request_id, [AFTER_SORT_MESSAGE])
        # Ids are compared as text, which keeps the same order as the Id sort above.
        remaining = [quote for quote in by_id if quote["Id"] > after]
        items = remaining[:page_size]
        next_link = None
        if len(remaining) > page_size:
            next_link = "/loan-quotes?" + urlencode({"after": items[-1]["Id"], "pageSize": page_size})
        return JSONResponse(envelope(request_id, Quotes=items, Page=None, PageSize=page_size, TotalCount=len(ordered), Next=next_link))
    # Skip the quotes on the earlier pages, then take one page's worth. A page past the end is empty.
    start = (page - 1) * page_size
    items = ordered[start:start + page_size]
    # Next is the address of the page after this one, or null when this is the last page. It keeps the sort and the page size.
    next_link = None
    if start + page_size < len(ordered):
        params = {"page": page + 1, "pageSize": page_size}
        if "sort" in request.query_params:
            params = {"sort": sort_value, **params}
        next_link = "/loan-quotes?" + urlencode(params)
    return JSONResponse(envelope(request_id, Quotes=items, Page=page, PageSize=page_size, TotalCount=len(ordered), Next=next_link))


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
import json
import uuid
from pathlib import Path

# The quote that is here when the server starts. The lessons use its Id, so each request has a quote to work on.
SEED_ID = "7c9e6679-7425-40de-944b-e07fc1f90ae7"
# The quotes the store holds when the server starts. They come from seed-quotes.json, so every lesson starts from the same data.
SEED_FILE = Path(__file__).parent / "seed-quotes.json"
_quotes: dict[str, dict] = {quote["Id"]: quote for quote in json.loads(SEED_FILE.read_text(encoding="utf-8"))}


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

### `ch01_reference_server\seed-quotes.json`

```python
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
    "Status": "Open"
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
    "Status": "Open"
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
    "Status": "Open"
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
    "Status": "Open"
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
    "Status": "Open"
  }
]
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


def create_quote(amount=10000):
    status, _, answer = call("POST", "/loan-quotes", {"RequestId": "123ABC", "Amount": amount, "AnnualRate": 0.06, "TermMonths": 12})
    assert status == 201
    return answer["Id"]


def ensure_quotes(minimum):
    _, _, answer = call("GET", "/loan-quotes")
    while answer["TotalCount"] < minimum:
        create_quote()
        _, _, answer = call("GET", "/loan-quotes")


SORT_MESSAGE = "sort must be Id, Amount, AnnualRate, TermMonths, or MonthlyPayment, with an optional leading -."
PAGE_MESSAGE = "page must be a whole number of 1 or more."
PAGE_SIZE_MESSAGE = "pageSize must be a whole number from 1 to 100."


def test_the_list_answers_with_an_array_of_quotes():
    status, _, answer = call("GET", "/loan-quotes")
    assert status == 200
    assert isinstance(answer["Quotes"], list)


def test_the_default_page_holds_ten_quotes():
    ensure_quotes(10)
    _, _, answer = call("GET", "/loan-quotes")
    assert answer["Page"] == 1
    assert answer["PageSize"] == 10
    assert len(answer["Quotes"]) == 10


def test_creating_a_quote_raises_the_total_count_by_one():
    _, _, before = call("GET", "/loan-quotes")
    create_quote()
    _, _, after = call("GET", "/loan-quotes")
    assert after["TotalCount"] == before["TotalCount"] + 1


def test_the_second_page_holds_the_next_quotes():
    ensure_quotes(20)
    _, _, first = call("GET", "/loan-quotes?page=1&pageSize=10")
    _, _, second = call("GET", "/loan-quotes?page=2&pageSize=10")
    assert second["Page"] == 2
    assert len(second["Quotes"]) == 10
    first_ids = {quote["Id"] for quote in first["Quotes"]}
    assert first_ids.isdisjoint(quote["Id"] for quote in second["Quotes"])


def test_a_page_past_the_end_is_empty():
    _, _, answer = call("GET", "/loan-quotes")
    past_the_end = answer["TotalCount"] // 10 + 2
    status, _, later = call("GET", f"/loan-quotes?page={past_the_end}")
    assert status == 200
    assert later["Quotes"] == []
    assert later["TotalCount"] == answer["TotalCount"]


def test_a_page_below_one_answers_400():
    status, _, answer = call("GET", "/loan-quotes?page=0")
    assert status == 400
    assert answer["Errors"] == [PAGE_MESSAGE]


def test_a_page_size_below_one_answers_400():
    status, _, answer = call("GET", "/loan-quotes?pageSize=0")
    assert status == 400
    assert answer["Errors"] == [PAGE_SIZE_MESSAGE]


def test_a_page_size_of_one_hundred_is_the_largest_allowed():
    ensure_quotes(101)
    status, _, answer = call("GET", "/loan-quotes?pageSize=100")
    assert status == 200
    assert answer["PageSize"] == 100
    assert len(answer["Quotes"]) == 100


def test_a_page_size_above_one_hundred_answers_400():
    status, _, answer = call("GET", "/loan-quotes?pageSize=101")
    assert status == 400
    assert answer["Errors"] == [PAGE_SIZE_MESSAGE]


def test_a_page_with_more_after_it_has_a_next_link():
    ensure_quotes(11)
    _, _, answer = call("GET", "/loan-quotes?page=1&pageSize=10")
    assert answer["Next"] == "/loan-quotes?page=2&pageSize=10"


def test_following_the_next_link_reaches_the_next_page():
    ensure_quotes(11)
    _, _, first = call("GET", "/loan-quotes?pageSize=10")
    status, _, second = call("GET", first["Next"])
    assert status == 200
    assert second["Page"] == 2


def test_the_next_link_keeps_the_sort():
    ensure_quotes(11)
    _, _, answer = call("GET", "/loan-quotes?sort=Amount&pageSize=10")
    assert answer["Next"] == "/loan-quotes?sort=Amount&page=2&pageSize=10"


def test_the_last_page_has_no_next_link():
    _, _, first = call("GET", "/loan-quotes?pageSize=10")
    last = (first["TotalCount"] + 9) // 10
    _, _, answer = call("GET", f"/loan-quotes?page={last}&pageSize=10")
    assert answer["Next"] is None


CURSOR_START = "00000000-0000-0000-0000-000000000000"
AFTER_BLANK_MESSAGE = "after must be the Id of a quote, not blank."
AFTER_PAGE_MESSAGE = "after can't be used with page. Send only the Next address to move through the list."
AFTER_SORT_MESSAGE = "after works only in Id order. Leave out sort, or use sort=Id."


def test_a_cursor_returns_quotes_after_the_given_id_in_id_order():
    _, _, answer = call("GET", f"/loan-quotes?after={CURSOR_START}&pageSize=5")
    ids = [quote["Id"] for quote in answer["Quotes"]]
    assert len(ids) == 5
    assert ids == sorted(ids)
    assert answer["Page"] is None


def test_the_cursor_next_link_continues_without_repeats():
    ensure_quotes(12)
    _, _, first = call("GET", f"/loan-quotes?after={CURSOR_START}&pageSize=5")
    _, _, second = call("GET", first["Next"])
    first_ids = [quote["Id"] for quote in first["Quotes"]]
    second_ids = [quote["Id"] for quote in second["Quotes"]]
    assert len(second_ids) == 5
    assert second_ids[0] > first_ids[-1]


def test_walking_with_next_visits_every_quote_once():
    ensure_quotes(30)
    _, _, answer = call("GET", f"/loan-quotes?after={CURSOR_START}&pageSize=7")
    total = answer["TotalCount"]
    seen = []
    while True:
        seen += [quote["Id"] for quote in answer["Quotes"]]
        if answer["Next"] is None:
            break
        _, _, answer = call("GET", answer["Next"])
    assert len(seen) == total
    assert len(set(seen)) == total


def test_after_with_page_answers_400():
    status, _, answer = call("GET", f"/loan-quotes?after={CURSOR_START}&page=2")
    assert status == 400
    assert answer["Errors"] == [AFTER_PAGE_MESSAGE]


def test_after_with_a_sort_answers_400():
    status, _, answer = call("GET", f"/loan-quotes?after={CURSOR_START}&sort=Amount")
    assert status == 400
    assert answer["Errors"] == [AFTER_SORT_MESSAGE]


def test_a_blank_after_answers_400():
    status, _, answer = call("GET", "/loan-quotes?after=")
    assert status == 400
    assert answer["Errors"] == [AFTER_BLANK_MESSAGE]


def test_sort_by_amount_puts_the_smallest_first():
    _, _, answer = call("GET", "/loan-quotes?sort=Amount")
    amounts = [quote["Amount"] for quote in answer["Quotes"]]
    assert amounts == sorted(amounts)


def test_sort_by_negative_amount_puts_the_largest_first():
    _, _, answer = call("GET", "/loan-quotes?sort=-Amount")
    amounts = [quote["Amount"] for quote in answer["Quotes"]]
    assert amounts == sorted(amounts, reverse=True)


def test_ties_are_broken_by_id():
    create_quote(999999)
    create_quote(999999)
    _, _, answer = call("GET", "/loan-quotes?sort=-Amount&pageSize=100")
    ids = [quote["Id"] for quote in answer["Quotes"] if quote["Amount"] == 999999]
    assert len(ids) >= 2
    assert ids == sorted(ids)


def test_an_unknown_sort_answers_400():
    status, _, answer = call("GET", "/loan-quotes?sort=Nope")
    assert status == 400
    assert answer["Errors"] == [SORT_MESSAGE]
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

const SORT_FIELDS = ["Id", "Amount", "AnnualRate", "TermMonths", "MonthlyPayment"];
const SORT_MESSAGE = "sort must be Id, Amount, AnnualRate, TermMonths, or MonthlyPayment, with an optional leading -.";
const PAGE_MESSAGE = "page must be a whole number of 1 or more.";
const PAGE_SIZE_MESSAGE = "pageSize must be a whole number from 1 to 100.";
const AFTER_BLANK_MESSAGE = "after must be the Id of a quote, not blank.";
const AFTER_PAGE_MESSAGE = "after can't be used with page. Send only the Next address to move through the list.";
const AFTER_SORT_MESSAGE = "after works only in Id order. Leave out sort, or use sort=Id.";

function compareValues(a, b) {
  return a < b ? -1 : a > b ? 1 : 0;
}

app.get("/loan-quotes", (req, res) => {
  // The RequestId comes from the query string. It's optional.
  const errors = [];
  const requestId = readQueryRequestId(req, errors);
  if (errors.length > 0) return rejected(res, 400, null, errors);
  // sort names the field to order by. A leading - sorts descending. The default is Id.
  const sortValue = req.query.sort ?? "Id";
  const descending = typeof sortValue === "string" && sortValue.startsWith("-");
  const field = descending ? sortValue.slice(1) : sortValue;
  if (typeof sortValue !== "string" || !SORT_FIELDS.includes(field)) return rejected(res, 400, requestId, [SORT_MESSAGE]);
  // Order by Id first, so ties keep the Id order. Array.sort is stable, so the second sort keeps that order.
  const byId = [...allQuotes()].sort((a, b) => compareValues(a.Id, b.Id));
  const direction = descending ? -1 : 1;
  const ordered = byId.sort((a, b) => direction * compareValues(a[field], b[field]));
  // page picks which slice of the sorted list to answer, counting from 1. pageSize says how many quotes a slice holds.
  const pageText = String(req.query.page ?? "1");
  const pageSizeText = String(req.query.pageSize ?? "10");
  if (!/^\d+$/.test(pageText) || Number(pageText) < 1) return rejected(res, 400, requestId, [PAGE_MESSAGE]);
  if (!/^\d+$/.test(pageSizeText) || Number(pageSizeText) < 1 || Number(pageSizeText) > 100) return rejected(res, 400, requestId, [PAGE_SIZE_MESSAGE]);
  const page = Number(pageText);
  const pageSize = Number(pageSizeText);
  // after is a cursor: the Id of the last quote the caller saw. It works only in Id order, and it replaces page.
  if (req.query.after !== undefined) {
    const after = String(req.query.after);
    if (after.trim() === "") return rejected(res, 400, requestId, [AFTER_BLANK_MESSAGE]);
    if (req.query.page !== undefined) return rejected(res, 400, requestId, [AFTER_PAGE_MESSAGE]);
    if (req.query.sort !== undefined && sortValue !== "Id") return rejected(res, 400, requestId, [AFTER_SORT_MESSAGE]);
    // Ids are compared as text, which keeps the same order as the Id sort above.
    const remaining = byId.filter((quote) => quote.Id > after);
    const items = remaining.slice(0, pageSize);
    const next = remaining.length > pageSize ? `/loan-quotes?${new URLSearchParams({ after: items[items.length - 1].Id, pageSize: String(pageSize) })}` : null;
    return res.json(answer(requestId, { Quotes: items, Page: null, PageSize: pageSize, TotalCount: ordered.length, Next: next }));
  }
  // Skip the quotes on the earlier pages, then take one page's worth. A page past the end is empty.
  const start = (page - 1) * pageSize;
  const items = ordered.slice(start, start + pageSize);
  // Next is the address of the page after this one, or null on the last page. It keeps the sort and the page size.
  let next = null;
  if (start + pageSize < ordered.length) {
    const nextParams = new URLSearchParams();
    if (req.query.sort !== undefined) nextParams.set("sort", String(req.query.sort));
    nextParams.set("page", String(page + 1));
    nextParams.set("pageSize", String(pageSize));
    next = `/loan-quotes?${nextParams}`;
  }
  res.json(answer(requestId, { Quotes: items, Page: page, PageSize: pageSize, TotalCount: ordered.length, Next: next }));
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
import { readFileSync } from "node:fs";

// The quote that is here when the server starts. The lessons use its Id, so each request has a quote to work on.
const SEED_ID = "7c9e6679-7425-40de-944b-e07fc1f90ae7";
// The quotes the store holds when the server starts. They come from seed-quotes.json, so every lesson starts from the same data.
const seed = JSON.parse(readFileSync(new URL("./seed-quotes.json", import.meta.url), "utf8"));
const quotes = new Map(seed.map((quote) => [quote.Id, quote]));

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

### `seed-quotes.json`

```javascript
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
    "Status": "Open"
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
    "Status": "Open"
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
    "Status": "Open"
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
    "Status": "Open"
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
    "Status": "Open"
  }
]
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

async function createQuote(amount = 10000) {
  const { status, answer } = await call("POST", "/loan-quotes", { RequestId: "123ABC", Amount: amount, AnnualRate: 0.06, TermMonths: 12 });
  assert.equal(status, 201);
  return answer.Id;
}

async function ensureQuotes(minimum) {
  let { answer } = await call("GET", "/loan-quotes");
  while (answer.TotalCount < minimum) {
    await createQuote();
    ({ answer } = await call("GET", "/loan-quotes"));
  }
}

const SORT_MESSAGE = "sort must be Id, Amount, AnnualRate, TermMonths, or MonthlyPayment, with an optional leading -.";
const PAGE_MESSAGE = "page must be a whole number of 1 or more.";
const PAGE_SIZE_MESSAGE = "pageSize must be a whole number from 1 to 100.";

test("list answers with an array of quotes", async () => {
  const { status, answer } = await call("GET", "/loan-quotes");
  assert.equal(status, 200);
  assert.ok(Array.isArray(answer.Quotes));
});

test("the default page holds ten quotes", async () => {
  await ensureQuotes(10);
  const { answer } = await call("GET", "/loan-quotes");
  assert.equal(answer.Page, 1);
  assert.equal(answer.PageSize, 10);
  assert.equal(answer.Quotes.length, 10);
});

test("creating a quote raises the total count by one", async () => {
  const { answer: before } = await call("GET", "/loan-quotes");
  await createQuote();
  const { answer: after } = await call("GET", "/loan-quotes");
  assert.equal(after.TotalCount, before.TotalCount + 1);
});

test("the second page holds the next quotes", async () => {
  await ensureQuotes(20);
  const { answer: first } = await call("GET", "/loan-quotes?page=1&pageSize=10");
  const { answer: second } = await call("GET", "/loan-quotes?page=2&pageSize=10");
  assert.equal(second.Page, 2);
  assert.equal(second.Quotes.length, 10);
  const firstIds = new Set(first.Quotes.map((quote) => quote.Id));
  assert.ok(second.Quotes.every((quote) => !firstIds.has(quote.Id)));
});

test("a page past the end is empty", async () => {
  const { answer } = await call("GET", "/loan-quotes");
  const { status, answer: later } = await call("GET", `/loan-quotes?page=${Math.floor(answer.TotalCount / 10) + 2}`);
  assert.equal(status, 200);
  assert.deepEqual(later.Quotes, []);
  assert.equal(later.TotalCount, answer.TotalCount);
});

test("a page below one answers 400", async () => {
  const { status, answer } = await call("GET", "/loan-quotes?page=0");
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, [PAGE_MESSAGE]);
});

test("a page size below one answers 400", async () => {
  const { status, answer } = await call("GET", "/loan-quotes?pageSize=0");
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, [PAGE_SIZE_MESSAGE]);
});

test("a page size of one hundred is the largest allowed", async () => {
  await ensureQuotes(101);
  const { status, answer } = await call("GET", "/loan-quotes?pageSize=100");
  assert.equal(status, 200);
  assert.equal(answer.PageSize, 100);
  assert.equal(answer.Quotes.length, 100);
});

test("a page size above one hundred answers 400", async () => {
  const { status, answer } = await call("GET", "/loan-quotes?pageSize=101");
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, [PAGE_SIZE_MESSAGE]);
});

test("a page with more after it has a next link", async () => {
  await ensureQuotes(11);
  const { answer } = await call("GET", "/loan-quotes?page=1&pageSize=10");
  assert.equal(answer.Next, "/loan-quotes?page=2&pageSize=10");
});

test("following the next link reaches the next page", async () => {
  await ensureQuotes(11);
  const { answer: first } = await call("GET", "/loan-quotes?pageSize=10");
  const { status, answer: second } = await call("GET", first.Next);
  assert.equal(status, 200);
  assert.equal(second.Page, 2);
});

test("the next link keeps the sort", async () => {
  await ensureQuotes(11);
  const { answer } = await call("GET", "/loan-quotes?sort=Amount&pageSize=10");
  assert.equal(answer.Next, "/loan-quotes?sort=Amount&page=2&pageSize=10");
});

test("the last page has no next link", async () => {
  const { answer: first } = await call("GET", "/loan-quotes?pageSize=10");
  const last = Math.floor((first.TotalCount + 9) / 10);
  const { answer } = await call("GET", `/loan-quotes?page=${last}&pageSize=10`);
  assert.equal(answer.Next, null);
});

const CURSOR_START = "00000000-0000-0000-0000-000000000000";
const AFTER_BLANK_MESSAGE = "after must be the Id of a quote, not blank.";
const AFTER_PAGE_MESSAGE = "after can't be used with page. Send only the Next address to move through the list.";
const AFTER_SORT_MESSAGE = "after works only in Id order. Leave out sort, or use sort=Id.";

test("a cursor returns quotes after the given id in id order", async () => {
  const { answer } = await call("GET", `/loan-quotes?after=${CURSOR_START}&pageSize=5`);
  const ids = answer.Quotes.map((quote) => quote.Id);
  assert.equal(ids.length, 5);
  assert.deepEqual(ids, [...ids].sort((a, b) => a.localeCompare(b)));
  assert.equal(answer.Page, null);
});

test("the cursor next link continues without repeats", async () => {
  await ensureQuotes(12);
  const { answer: first } = await call("GET", `/loan-quotes?after=${CURSOR_START}&pageSize=5`);
  const { answer: second } = await call("GET", first.Next);
  assert.equal(second.Quotes.length, 5);
  assert.ok(second.Quotes[0].Id > first.Quotes[first.Quotes.length - 1].Id);
});

test("walking with next visits every quote once", async () => {
  await ensureQuotes(30);
  let { answer } = await call("GET", `/loan-quotes?after=${CURSOR_START}&pageSize=7`);
  const total = answer.TotalCount;
  const seen = [];
  for (;;) {
    seen.push(...answer.Quotes.map((quote) => quote.Id));
    if (answer.Next === null) break;
    ({ answer } = await call("GET", answer.Next));
  }
  assert.equal(seen.length, total);
  assert.equal(new Set(seen).size, total);
});

test("after with page answers 400", async () => {
  const { status, answer } = await call("GET", `/loan-quotes?after=${CURSOR_START}&page=2`);
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, [AFTER_PAGE_MESSAGE]);
});

test("after with a sort answers 400", async () => {
  const { status, answer } = await call("GET", `/loan-quotes?after=${CURSOR_START}&sort=Amount`);
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, [AFTER_SORT_MESSAGE]);
});

test("a blank after answers 400", async () => {
  const { status, answer } = await call("GET", "/loan-quotes?after=");
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, [AFTER_BLANK_MESSAGE]);
});

test("sort by amount puts the smallest first", async () => {
  const { answer } = await call("GET", "/loan-quotes?sort=Amount");
  const amounts = answer.Quotes.map((quote) => quote.Amount);
  assert.deepEqual(amounts, [...amounts].sort((a, b) => a - b));
});

test("sort by negative amount puts the largest first", async () => {
  const { answer } = await call("GET", "/loan-quotes?sort=-Amount");
  const amounts = answer.Quotes.map((quote) => quote.Amount);
  assert.deepEqual(amounts, [...amounts].sort((a, b) => b - a));
});

test("ties are broken by id", async () => {
  await createQuote(999999);
  await createQuote(999999);
  const { answer } = await call("GET", "/loan-quotes?sort=-Amount&pageSize=100");
  const ids = answer.Quotes.filter((quote) => quote.Amount === 999999).map((quote) => quote.Id);
  assert.ok(ids.length >= 2);
  assert.deepEqual(ids, [...ids].sort((a, b) => a.localeCompare(b)));
});

test("an unknown sort answers 400", async () => {
  const { status, answer } = await call("GET", "/loan-quotes?sort=Nope");
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, [SORT_MESSAGE]);
});
```

~~~
