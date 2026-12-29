# Complete Files for A Changelog

~~~paths
@all
Copy the files below into your project. Each file is complete, so it replaces the copy you have from an earlier step. The diagram under each language shows where each file goes.

@csharp
Where the files go (paths are relative to your project folder):

```text
├── Controllers/
│   ├── ApiControllerBase.cs   <- copy this file
│   ├── CalculatorController.cs   <- copy this file
│   ├── CoreController.cs   <- copy this file
│   └── QuotesController.cs   <- copy this file
├── CHANGELOG.md   <- copy this file
├── ExamplesFilter.cs   <- copy this file
├── Program.cs   <- copy this file
├── QuoteStore.cs   <- copy this file
└── Requests.cs   <- copy this file
```

### `CHANGELOG.md`

```csharp
# Changelog

All changes to the loan quote API. Each entry says whether a caller must change anything.

## Unreleased

### Added

* `TotalPaid` on every quote answer: the monthly payment times the number of months. Callers that don't read it need no change.
* The `Api-Version` header. It accepts `1` or `2`.
* Version 2 of the quote routes, under `/v2/`, or with `Api-Version: 2`. Its quote answers call `MonthlyPayment` `Payment`.

### Notes for callers

* Version 1 keeps working, and its answers are unchanged apart from `TotalPaid`.
* To move to version 2, rename `MonthlyPayment` to `Payment` in your code.
* A request that names a version the server doesn't have gets `400 Bad Request`.
* A URL version and an `Api-Version` header that disagree get `400 Bad Request`.

## 1.0

### Added

* The quote routes: list, create, read one, change, delete, and accept.
```

### `Controllers\ApiControllerBase.cs`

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

### `Controllers\CalculatorController.cs`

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
        string? requestId = Requests.ReadRequestId(body.Value, errors);
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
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

### `Controllers\CoreController.cs`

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

### `Controllers\QuotesController.cs`

```csharp
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using LoanCalculator;
using Microsoft.AspNetCore.Mvc;

namespace LoanCalculator.Ch01.ReferenceServer.Controllers;

// The loan quote endpoints. The quotes live in QuoteStore, so they last only as long as the server runs.
public sealed class QuotesController : ApiControllerBase
{
    // Answers already given for an Idempotency-Key. A retried request gets the saved answer, not a second quote.
    private static readonly Dictionary<string, (int Status, object Answer, string Location, string Fingerprint)> Idempotency = new();

    // Creates are limited to 20 in any 60-second window. Retried requests with a saved answer don't count.
    private const int CreateLimit = 20;
    private static readonly TimeSpan CreateWindow = TimeSpan.FromSeconds(60);
    private static readonly List<DateTime> CreateTimes = new();
    private static readonly object CreateGate = new();
    // The version a request asks for: the version in the URL, else the Api-Version header, else 1.
    private string VersionOf()
    {
        if (Request.Path.StartsWithSegments("/v2"))
        {
            return "2";
        }
        string header = Request.Headers["Api-Version"].ToString();
        return header == "" ? "1" : header;
    }

    // The name a field has in the version asked for. Version 2 calls MonthlyPayment Payment.
    private static string OutputName(string name, string version) => version == "2" && name == "MonthlyPayment" ? "Payment" : name;

    // The answer for a quote in the version asked for: the response base first, then the quote's own fields.
    private static object Answer(string? requestId, Quote quote, string version)
    {
        decimal totalPaid = Math.Round(quote.MonthlyPayment * quote.TermMonths, 2);
        if (version == "2")
        {
            return new
            {
                RequestId = requestId,
                Success = true,
                Errors = new List<string>(),
                quote.Id,
                quote.Amount,
                quote.AnnualRate,
                quote.TermMonths,
                Payment = quote.MonthlyPayment,
                quote.Status,
                TotalPaid = totalPaid,
            };
        }
        return new
        {
            RequestId = requestId,
            Success = true,
            Errors = new List<string>(),
            quote.Id,
            quote.Amount,
            quote.AnnualRate,
            quote.TermMonths,
            quote.MonthlyPayment,
            quote.Status,
            TotalPaid = totalPaid,
        };
    }

    // Reads the body and its RequestId. When the body isn't usable, the error answer comes back instead.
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
        string? requestId = Requests.ReadRequestId(body.Value, errors);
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

    private static readonly string[] Sortable = { "Id", "Amount", "AnnualRate", "TermMonths", "MonthlyPayment" };
    private const string SortMessage = "sort must be Id, Amount, AnnualRate, TermMonths or MonthlyPayment, with a - in front to reverse the order.";
    private const int DefaultPageSize = 10;
    private const int MaxPageSize = 100;

    // Reads a query value as text, or null when the caller didn't send it.
    private string? Param(string name) => Request.Query.TryGetValue(name, out var value) ? value.ToString() : null;

    // Reads a positive whole number. An empty value means the default.
    private static (int Value, List<string> Errors) ParsePositive(string? text, string name, int fallback, int maximum = int.MaxValue)
    {
        if (string.IsNullOrEmpty(text))
        {
            return (fallback, new List<string>());
        }
        if (!int.TryParse(text, out var value) || value < 1)
        {
            return (0, new List<string> { $"{name} must be a whole number of 1 or more." });
        }
        if (value > maximum)
        {
            return (0, new List<string> { $"{name} must be {maximum} or less." });
        }
        return (value, new List<string>());
    }

    // Returns the quotes in the order asked for, or null when the field isn't one we can sort by.
    // Sorting by Id first means quotes with the same value keep their Id order.
    private static List<Quote>? SortQuotes(IReadOnlyList<Quote> quotes, string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return quotes.ToList();
        }
        bool descending = text.StartsWith('-');
        string field = descending ? text[1..] : text;
        if (!Sortable.Contains(field))
        {
            return null;
        }
        var byId = quotes.OrderBy(quote => quote.Id, StringComparer.Ordinal);
        Func<Quote, IComparable> key = field switch
        {
            "Amount" => quote => quote.Amount,
            "AnnualRate" => quote => quote.AnnualRate,
            "TermMonths" => quote => quote.TermMonths,
            "MonthlyPayment" => quote => quote.MonthlyPayment,
            _ => quote => quote.Id,
        };
        return (descending ? byId.OrderByDescending(key) : byId.OrderBy(key)).ToList();
    }

    private static readonly string[] AllowedQuery = { "page", "pageSize", "sort", "after", "fields", "Status", "TermMonths", "minAmount", "maxAmount", "minMonthlyPayment", "maxMonthlyPayment" };

    // Keeps the quotes that match each filter. A filter with a value that breaks its rule adds an error.
    private List<Quote> FilterQuotes(IReadOnlyList<Quote> quotes, List<string> errors)
    {
        var result = quotes.ToList();
        var status = Param("Status");
        if (status is not null)
        {
            result = result.Where(quote => quote.Status == status).ToList();
        }
        var term = Param("TermMonths");
        if (term is not null)
        {
            if (int.TryParse(term, out var months))
            {
                result = result.Where(quote => quote.TermMonths == months).ToList();
            }
            else
            {
                errors.Add("TermMonths must be a whole number.");
            }
        }
        result = RangeFilter(result, quote => quote.Amount, Param("minAmount"), Param("maxAmount"), "minAmount", "maxAmount", errors);
        result = RangeFilter(result, quote => quote.MonthlyPayment, Param("minMonthlyPayment"), Param("maxMonthlyPayment"), "minMonthlyPayment", "maxMonthlyPayment", errors);
        return result;
    }

    private static List<Quote> RangeFilter(List<Quote> quotes, Func<Quote, decimal> value, string? lowText, string? highText, string lowName, string highName, List<string> errors)
    {
        decimal? low = ParseNumber(lowText, lowName, errors);
        decimal? high = ParseNumber(highText, highName, errors);
        if (low is not null && high is not null && low > high)
        {
            errors.Add($"{lowName} can't be more than {highName}.");
        }
        if (low is not null)
        {
            quotes = quotes.Where(quote => value(quote) >= low.Value).ToList();
        }
        if (high is not null)
        {
            quotes = quotes.Where(quote => value(quote) <= high.Value).ToList();
        }
        return quotes;
    }

    private static decimal? ParseNumber(string? text, string name, List<string> errors)
    {
        if (text is null)
        {
            return null;
        }
        if (decimal.TryParse(text, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var number))
        {
            return number;
        }
        errors.Add($"{name} must be a number.");
        return null;
    }

    // The next page's address keeps every other query value the caller sent, and sets page last.
    private string NextPageLink(int page)
    {
        var parts = Request.Query.Where(pair => pair.Key != "page").Select(pair => $"{pair.Key}={Uri.EscapeDataString(pair.Value.ToString())}").ToList();
        parts.Add($"page={page}");
        return "/loan-quotes?" + string.Join("&", parts);
    }

    private static readonly string[] Fields = { "Id", "Amount", "AnnualRate", "TermMonths", "MonthlyPayment", "Status" };

    // Each quote with only the requested fields, under the names of the version asked for. Id is always included.
    private static List<object> ShapeQuotes(IEnumerable<Quote> quotes, List<string> requested, string version)
    {
        var names = new List<string> { "Id" };
        names.AddRange((requested.Count == 0 ? Fields.ToList() : requested).Where(name => name != "Id"));
        return quotes.Select(quote => (object)names.ToDictionary(name => OutputName(name, version), name => FieldValue(quote, name))).ToList();
    }

    private static object FieldValue(Quote quote, string name) => name switch
    {
        "Id" => quote.Id,
        "Amount" => quote.Amount,
        "AnnualRate" => quote.AnnualRate,
        "TermMonths" => quote.TermMonths,
        "MonthlyPayment" => quote.MonthlyPayment,
        _ => quote.Status,
    };

    // The ETag is a fingerprint of the whole answer, so any change to the list changes it.
    private IActionResult CachedAnswer(object payload)
    {
        string body = JsonSerializer.Serialize(payload);
        string tag = "\"" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(body)))[..16].ToLowerInvariant() + "\"";
        Response.Headers["Cache-Control"] = "max-age=60";
        Response.Headers["ETag"] = tag;
        if (Request.Headers["If-None-Match"].ToString() == tag)
        {
            return StatusCode(304);
        }
        return StatusCode(200, payload);
    }

    // The versions this server answers. Version 1 is the only one so far.
    private static readonly string[] SupportedVersions = { "1", "2" };

    // Returns an error answer when the Api-Version header asks for a version this server doesn't have, or null when the request is fine.
    private IActionResult? VersionProblem()
    {
        string header = Request.Headers["Api-Version"].ToString();
        if (header != "" && !SupportedVersions.Contains(header))
        {
            return Rejected(400, null, new List<string> { "Api-Version must be 1 or 2." });
        }
        string urlVersion = Request.Path.StartsWithSegments("/v2") ? "2" : Request.Path.StartsWithSegments("/v1") ? "1" : "";
        if (urlVersion != "" && header != "" && header != urlVersion)
        {
            return Rejected(400, null, new List<string> { "The version in the URL and the Api-Version header must match." });
        }
        return null;
    }

    [HttpGet("v1/loan-quotes")]
    [HttpGet("loan-quotes")]
    public IActionResult ListQuotes()
    {
        IActionResult? problem = VersionProblem();
        if (problem is not null)
        {
            return problem;
        }
        Response.Headers["Cache-Control"] = "max-age=60";
        var unknown = Request.Query.Keys.Where(name => !AllowedQuery.Contains(name)).ToList();
        if (unknown.Count > 0)
        {
            return Rejected(400, null, unknown.Select(name => $"Unknown query parameter: {name}.").ToList());
        }
        var errors = new List<string>();
        var requested = (Param("fields") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries).ToList();
        errors.AddRange(requested.Where(name => !Fields.Contains(name)).Select(name => $"fields has an unknown name: {name}."));
        var (size, sizeErrors) = ParsePositive(Param("pageSize"), "pageSize", DefaultPageSize, MaxPageSize);
        errors.AddRange(sizeErrors);
        var filtered = FilterQuotes(QuoteStore.All(), errors);
        var sorted = SortQuotes(filtered, Param("sort"));
        if (sorted is null)
        {
            errors.Add(SortMessage);
        }
        if (errors.Count > 0)
        {
            return Rejected(400, null, errors);
        }
        var ordered = sorted!;
        if (Request.Query.ContainsKey("after"))
        {
            if (Request.Query.ContainsKey("page"))
            {
                return Rejected(400, null, new List<string> { "Send either page or after, not both." });
            }
            string after = Param("after") ?? "";
            int start = 0;
            if (after.Length > 0)
            {
                int index = ordered.Select(quote => quote.Id).ToList().IndexOf(after);
                if (index < 0)
                {
                    return Rejected(400, null, new List<string> { "after must be the Id of a quote on the list." });
                }
                start = index + 1;
            }
            var found = ordered.Skip(start).Take(size).ToList();
            string? nextCursor = start + size < ordered.Count && found.Count > 0 ? found[^1].Id : null;
            return CachedAnswer(new { RequestId = (string?)null, Success = true, Errors = new List<string>(), Quotes = ShapeQuotes(found, requested, VersionOf()), PageSize = size, TotalCount = ordered.Count, NextCursor = nextCursor });
        }
        var (pageNumber, pageErrors) = ParsePositive(Param("page"), "page", 1);
        if (pageErrors.Count > 0)
        {
            return Rejected(400, null, pageErrors);
        }
        int lastPage = Math.Max(1, (ordered.Count + size - 1) / size);
        string? next = pageNumber < lastPage ? NextPageLink(pageNumber + 1) : null;
        if (next is not null)
        {
            Response.Headers.Append("Link", $"<{next}>; rel=\"next\"");
        }
        var items = ordered.Skip((pageNumber - 1) * size).Take(size).ToList();
        return CachedAnswer(new { RequestId = (string?)null, Success = true, Errors = new List<string>(), Quotes = ShapeQuotes(items, requested, VersionOf()), Page = pageNumber, PageSize = size, TotalCount = ordered.Count, Next = next });
    }

    // The seconds to wait before another create is allowed, or 0 when one is allowed now.
    private static int SecondsUntilCreateAllowed()
    {
        lock (CreateGate)
        {
            DateTime now = DateTime.UtcNow;
            CreateTimes.RemoveAll(time => now - time >= CreateWindow);
            if (CreateTimes.Count < CreateLimit)
            {
                return 0;
            }
            return Math.Max(1, (int)Math.Ceiling((CreateWindow - (now - CreateTimes[0])).TotalSeconds));
        }
    }

    [HttpPost("v1/loan-quotes")]
    [HttpPost("loan-quotes")]
    [ProducesResponseType(201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(415)]
    [ProducesResponseType(422)]
    public async Task<IActionResult> CreateQuote()
    {
        IActionResult? problem = VersionProblem();
        if (problem is not null)
        {
            return problem;
        }
        var (body, requestId, error) = await ReadRequest();
        if (error is not null)
        {
            return error;
        }
        var errors = CheckTerms(body!.Value, allRequired: true);
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        LoanRequest loan = body.Value.Deserialize<LoanRequest>()!;
        errors = Validation.ValidateTerms(loan.Amount, loan.AnnualRate, loan.TermMonths);
        if (errors.Count > 0)
        {
            return Rejected(422, requestId, errors);
        }
        string key = Request.Headers["Idempotency-Key"].ToString();
        string fingerprint = string.Join("|", loan.Amount, loan.AnnualRate, loan.TermMonths);
        if (key != "" && Idempotency.TryGetValue(key, out var saved))
        {
            if (saved.Fingerprint != fingerprint)
            {
                return Rejected(422, requestId, new List<string> { "This Idempotency-Key was used with a different request." });
            }
            Response.Headers.Location = saved.Location;
            return StatusCode(saved.Status, saved.Answer);
        }
        int wait = SecondsUntilCreateAllowed();
        if (wait > 0)
        {
            Response.Headers["Retry-After"] = wait.ToString(CultureInfo.InvariantCulture);
            return Rejected(429, requestId, new List<string> { "Too many quotes were created recently. Wait for the Retry-After time, then try again." });
        }
        decimal payment = Payment.MonthlyPaymentFor(loan.Amount, loan.AnnualRate, loan.TermMonths);
        Quote quote = QuoteStore.Add(loan.Amount, loan.AnnualRate, loan.TermMonths, payment);
        lock (CreateGate)
        {
            CreateTimes.Add(DateTime.UtcNow);
        }
        string location = $"/loan-quotes/{quote.Id}";
        object answer = Answer(requestId, quote, VersionOf());
        if (key != "")
        {
            Idempotency[key] = (201, answer, location, fingerprint);
        }
        Response.Headers.Location = location;
        return StatusCode(201, answer);
    }

    // The ETag is a short fingerprint of the quote's fields, written the same way in every language.
    private static string QuoteEtag(Quote quote)
    {
        string text = string.Join("|", quote.Id, quote.Amount.ToString("F2", CultureInfo.InvariantCulture), quote.AnnualRate.ToString("F4", CultureInfo.InvariantCulture), quote.TermMonths.ToString(CultureInfo.InvariantCulture), quote.MonthlyPayment.ToString("F2", CultureInfo.InvariantCulture), quote.Status);
        return "\"" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..16].ToLowerInvariant() + "\"";
    }

    [HttpGet("v1/loan-quotes/{id}")]
    [HttpGet("loan-quotes/{id}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(404)]
    public IActionResult GetQuote(string id)
    {
        IActionResult? problem = VersionProblem();
        if (problem is not null)
        {
            return problem;
        }
        Quote? quote = QuoteStore.Find(id);
        if (quote is null)
        {
            return Rejected(404, null, new List<string> { "No quote has that Id." });
        }
        string tag = QuoteEtag(quote);
        Response.Headers["Cache-Control"] = "max-age=60";
        Response.Headers["Vary"] = "Api-Version";
        Response.Headers["ETag"] = tag;
        if (Request.Headers["If-None-Match"].ToString() == tag)
        {
            return StatusCode(304);
        }
        return StatusCode(200, Answer(null, quote, VersionOf()));
    }

    // Changes a quote's terms. A PUT must send all three terms, and a PATCH sends only the ones that change.
    private async Task<IActionResult> ChangeQuote(string id, bool replacing)
    {
        var (body, requestId, error) = await ReadRequest();
        if (error is not null)
        {
            return error;
        }
        Quote? quote = QuoteStore.Find(id);
        if (quote is null)
        {
            return Rejected(404, requestId, new List<string> { "No quote has that Id." });
        }
        if (quote.Status == "Accepted")
        {
            return Rejected(409, requestId, new List<string> { "The quote has been accepted, so its terms can't change." });
        }
        var errors = CheckTerms(body!.Value, replacing);
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        decimal amount = body.Value.TryGetProperty("Amount", out var amountValue) ? amountValue.GetDecimal() : quote.Amount;
        decimal annualRate = body.Value.TryGetProperty("AnnualRate", out var rateValue) ? rateValue.GetDecimal() : quote.AnnualRate;
        int termMonths = body.Value.TryGetProperty("TermMonths", out var termValue) ? termValue.GetInt32() : quote.TermMonths;
        errors = Validation.ValidateTerms(amount, annualRate, termMonths);
        if (errors.Count > 0)
        {
            return Rejected(422, requestId, errors);
        }
        decimal payment = Payment.MonthlyPaymentFor(amount, annualRate, termMonths);
        Quote updated = QuoteStore.Replace(id, amount, annualRate, termMonths, payment)!;
        return StatusCode(200, Answer(requestId, updated, VersionOf()));
    }

    [HttpPut("loan-quotes/{id}")]
    public Task<IActionResult> ReplaceQuote(string id) => ChangeQuote(id, replacing: true);

    [HttpPatch("loan-quotes/{id}")]
    public Task<IActionResult> ChangeQuoteFields(string id) => ChangeQuote(id, replacing: false);

    [HttpDelete("loan-quotes/{id}")]
    public IActionResult DeleteQuote(string id)
    {
        if (!QuoteStore.Remove(id))
        {
            return Rejected(404, null, new List<string> { "No quote has that Id." });
        }
        return StatusCode(204);
    }

    [HttpPost("loan-quotes/{id}/acceptance")]
    public async Task<IActionResult> AcceptQuote(string id)
    {
        var (_, requestId, error) = await ReadRequest();
        if (error is not null)
        {
            return error;
        }
        string key = Request.Headers["Idempotency-Key"].ToString();
        string fingerprint = "accept:" + id;
        if (key != "" && Idempotency.TryGetValue(key, out var saved))
        {
            if (saved.Fingerprint != fingerprint)
            {
                return Rejected(422, requestId, new List<string> { "This Idempotency-Key was used with a different request." });
            }
            Response.Headers.Location = saved.Location;
            return StatusCode(saved.Status, saved.Answer);
        }
        Quote? quote = QuoteStore.Find(id);
        if (quote is null)
        {
            return Rejected(404, requestId, new List<string> { "No quote has that Id." });
        }
        string ifMatch = Request.Headers["If-Match"].ToString();
        if (ifMatch != "" && ifMatch != QuoteEtag(quote))
        {
            return Rejected(412, requestId, new List<string> { "The quote has changed since you last read it." });
        }
        if (QuoteStore.AcceptedAt(id) is not null)
        {
            return Rejected(409, requestId, new List<string> { "The quote has already been accepted." });
        }
        string stamp = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        QuoteStore.Accept(id, stamp);
        object answer = new { RequestId = requestId, Success = true, Errors = new List<string>(), QuoteId = id, AcceptedAt = stamp };
        string location = $"/loan-quotes/{id}/acceptance";
        if (key != "")
        {
            Idempotency[key] = (201, answer, location, fingerprint);
        }
        Response.Headers.Location = location;
        return StatusCode(201, answer);
    }

    [HttpGet("loan-quotes/{id}/acceptance")]
    public IActionResult GetAcceptance(string id)
    {
        string? stamp = QuoteStore.AcceptedAt(id);
        if (stamp is null)
        {
            return Rejected(404, null, new List<string> { "No quote has been accepted with that Id." });
        }
        return StatusCode(200, new { RequestId = (string?)null, Success = true, Errors = new List<string>(), QuoteId = id, AcceptedAt = stamp });
    }
}
```

### `ExamplesFilter.cs`

```csharp
using System.Text.Json.Nodes;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace LoanCalculator.Ch01.ReferenceServer;

// Adds an example to the read-one route's 200 response, and a request body with an example to the create route.
public sealed class ExamplesFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (context.ApiDescription.HttpMethod == "POST" && context.ApiDescription.RelativePath == "loan-quotes")
        {
            AddCreateBody(operation);
            return;
        }
        if (context.ApiDescription.HttpMethod != "GET" || context.ApiDescription.RelativePath != "loan-quotes/{id}")
        {
            return;
        }
        if (operation.Responses is null || !operation.Responses.TryGetValue("200", out var answer) || answer.Content is null)
        {
            return;
        }
        // The example can be set only on the concrete media type class, not on the interface it is read through.
        if (!answer.Content.TryGetValue("application/json", out var media) || media is not OpenApiMediaType concrete)
        {
            return;
        }
        concrete.Example = new JsonObject
        {
            ["Id"] = "7c9e6679-7425-40de-944b-e07fc1f90ae7",
            ["Amount"] = 10000,
            ["AnnualRate"] = 0.06,
            ["TermMonths"] = 12,
            ["MonthlyPayment"] = 860.66,
            ["TotalPaid"] = 10327.92,
            ["Status"] = "Open",
        };
    }

    // The create route reads its body by hand, so the page needs this to show a body to send.
    private static void AddCreateBody(OpenApiOperation operation)
    {
        // Content starts out null, so the dictionary is created with the body.
        var body = new OpenApiRequestBody
        {
            Required = true,
            Content = new Dictionary<string, IOpenApiMediaType>
            {
                ["application/json"] = new OpenApiMediaType
                {
                    Example = new JsonObject
                    {
                        ["RequestId"] = "lesson-1",
                        ["Amount"] = 10000,
                        ["AnnualRate"] = 0.06,
                        ["TermMonths"] = 12,
                    },
                },
            },
        };
        operation.RequestBody = body;
    }
}
```

### `Program.cs`

```csharp
using LoanCalculator;
using LoanCalculator.Ch01.ReferenceServer;
using Microsoft.OpenApi;

// Ping and Test. It listens on http://localhost:5000, the address the lessons use.
var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://localhost:5000");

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
```

### `QuoteStore.cs`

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
    // Twenty-four more quotes, generated from fixed terms, so a list has enough quotes to page through.
    private static readonly ConcurrentDictionary<string, Quote> quotes = new(new[]
    {
        new KeyValuePair<string, Quote>("7c9e6679-7425-40de-944b-e07fc1f90ae7", new Quote("7c9e6679-7425-40de-944b-e07fc1f90ae7", 10000m, 0.06m, 12, 860.66m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000001", new Quote("00000000-0000-4000-8000-000000000001", 5000m, 0.03m, 12, 423.47m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000002", new Quote("00000000-0000-4000-8000-000000000002", 7500m, 0.035m, 24, 324.02m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000003", new Quote("00000000-0000-4000-8000-000000000003", 10000m, 0.04m, 36, 295.24m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000004", new Quote("00000000-0000-4000-8000-000000000004", 12500m, 0.045m, 48, 285.04m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000005", new Quote("00000000-0000-4000-8000-000000000005", 15000m, 0.05m, 60, 283.07m, "Accepted")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000006", new Quote("00000000-0000-4000-8000-000000000006", 17500m, 0.055m, 12, 1502.14m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000007", new Quote("00000000-0000-4000-8000-000000000007", 20000m, 0.06m, 24, 886.41m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000008", new Quote("00000000-0000-4000-8000-000000000008", 22500m, 0.065m, 36, 689.6m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000009", new Quote("00000000-0000-4000-8000-000000000009", 25000m, 0.03m, 48, 553.36m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000010", new Quote("00000000-0000-4000-8000-000000000010", 27500m, 0.035m, 60, 500.27m, "Accepted")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000011", new Quote("00000000-0000-4000-8000-000000000011", 30000m, 0.04m, 12, 2554.5m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000012", new Quote("00000000-0000-4000-8000-000000000012", 32500m, 0.045m, 24, 1418.55m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000013", new Quote("00000000-0000-4000-8000-000000000013", 35000m, 0.05m, 36, 1048.98m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000014", new Quote("00000000-0000-4000-8000-000000000014", 37500m, 0.055m, 48, 872.12m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000015", new Quote("00000000-0000-4000-8000-000000000015", 40000m, 0.06m, 60, 773.31m, "Accepted")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000016", new Quote("00000000-0000-4000-8000-000000000016", 42500m, 0.065m, 12, 3667.6m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000017", new Quote("00000000-0000-4000-8000-000000000017", 45000m, 0.03m, 24, 1934.15m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000018", new Quote("00000000-0000-4000-8000-000000000018", 47500m, 0.035m, 36, 1391.85m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000019", new Quote("00000000-0000-4000-8000-000000000019", 50000m, 0.04m, 48, 1128.95m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000020", new Quote("00000000-0000-4000-8000-000000000020", 52500m, 0.045m, 60, 978.76m, "Accepted")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000021", new Quote("00000000-0000-4000-8000-000000000021", 55000m, 0.05m, 12, 4708.41m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000022", new Quote("00000000-0000-4000-8000-000000000022", 57500m, 0.055m, 24, 2535.5m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000023", new Quote("00000000-0000-4000-8000-000000000023", 60000m, 0.06m, 36, 1825.32m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000024", new Quote("00000000-0000-4000-8000-000000000024", 62500m, 0.065m, 48, 1482.18m, "Open")),
    });
    private static readonly ConcurrentDictionary<string, string> acceptances = new(new[]
    {
        new KeyValuePair<string, string>("00000000-0000-4000-8000-000000000005", "2026-11-30T15:00:00Z"),
        new KeyValuePair<string, string>("00000000-0000-4000-8000-000000000010", "2026-11-30T15:00:00Z"),
        new KeyValuePair<string, string>("00000000-0000-4000-8000-000000000015", "2026-11-30T15:00:00Z"),
        new KeyValuePair<string, string>("00000000-0000-4000-8000-000000000020", "2026-11-30T15:00:00Z"),
    });

    // Sorted by Id, so every request sees the same order. A dictionary doesn't keep an order of its own.
    public static IReadOnlyList<Quote> All() => quotes.Values.OrderBy(quote => quote.Id, StringComparer.Ordinal).ToList();

    public static Quote? Find(string quoteId) => quotes.TryGetValue(quoteId, out var quote) ? quote : null;

    public static Quote Add(decimal amount, decimal annualRate, int termMonths, decimal payment)
    {
        var quote = new Quote(Guid.NewGuid().ToString(), amount, annualRate, termMonths, payment, "Open");
        quotes[quote.Id] = quote;
        return quote;
    }

    public static Quote? Replace(string quoteId, decimal amount, decimal annualRate, int termMonths, decimal payment)
    {
        if (!quotes.TryGetValue(quoteId, out var existing))
        {
            return null;
        }
        var updated = existing with { Amount = amount, AnnualRate = annualRate, TermMonths = termMonths, MonthlyPayment = payment };
        quotes[quoteId] = updated;
        return updated;
    }

    public static bool Remove(string quoteId)
    {
        acceptances.TryRemove(quoteId, out _);
        return quotes.TryRemove(quoteId, out _);
    }

    public static void Accept(string quoteId, string acceptedAt)
    {
        if (quotes.TryGetValue(quoteId, out var quote))
        {
            quotes[quoteId] = quote with { Status = "Accepted" };
        }
        acceptances[quoteId] = acceptedAt;
    }

    public static string? AcceptedAt(string quoteId) => acceptances.TryGetValue(quoteId, out var stamp) ? stamp : null;
}
```

### `Requests.cs`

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

    // RequestId must be a string that isn't empty or only spaces.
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

@python
Where the files go (paths are relative to your project folder):

```text
├── ch01_reference_server/
│   ├── __init__.py   <- copy this file
│   ├── app.py   <- copy this file
│   └── store.py   <- copy this file
└── CHANGELOG.md   <- copy this file
```

### `CHANGELOG.md`

```python
# Changelog

All changes to the loan quote API. Each entry says whether a caller must change anything.

## Unreleased

### Added

* `TotalPaid` on every quote answer: the monthly payment times the number of months. Callers that don't read it need no change.
* The `Api-Version` header. It accepts `1` or `2`.
* Version 2 of the quote routes, under `/v2/`, or with `Api-Version: 2`. Its quote answers call `MonthlyPayment` `Payment`.

### Notes for callers

* Version 1 keeps working, and its answers are unchanged apart from `TotalPaid`.
* To move to version 2, rename `MonthlyPayment` to `Payment` in your code.
* A request that names a version the server doesn't have gets `400 Bad Request`.
* A URL version and an `Api-Version` header that disagree get `400 Bad Request`.

## 1.0

### Added

* The quote routes: list, create, read one, change, delete, and accept.
```

### `ch01_reference_server/__init__.py`

```python
"""The reference server for the loan calculator in Python. It grows one chapter at a time."""
```

### `ch01_reference_server/app.py`

```python
"""The reference server for the loan calculator in Python, built on FastAPI.

Start it from your project folder with `python -m ch01_reference_server.app`.
It listens on http://localhost:5000.
"""
import hashlib
import json
import math
import time
from datetime import datetime, timezone

import uvicorn
from fastapi import FastAPI, Request, Response
from fastapi.openapi.docs import get_swagger_ui_html
from fastapi.openapi.utils import get_openapi
from fastapi.responses import JSONResponse, PlainTextResponse
from loancalculator.payment import monthly_payment
from loancalculator.validation import validate_terms
from ch01_reference_server import store

# Answers already given for an Idempotency-Key. A retried request gets the saved answer, not a second quote.
IDEMPOTENCY: dict[str, dict] = {}

# Creates are limited to 20 in any 60-second window. Retried requests with a saved answer don't count.
CREATE_LIMIT = 20
CREATE_WINDOW_SECONDS = 60
CREATE_TIMES: list[float] = []


def seconds_until_create_allowed() -> int:
    now = time.monotonic()
    while CREATE_TIMES and now - CREATE_TIMES[0] >= CREATE_WINDOW_SECONDS:
        CREATE_TIMES.pop(0)
    if len(CREATE_TIMES) < CREATE_LIMIT:
        return 0
    return max(1, math.ceil(CREATE_WINDOW_SECONDS - (now - CREATE_TIMES[0])))


def replay_answer(key: str, fingerprint: str):
    saved = IDEMPOTENCY.get(key)
    if saved is None:
        return None
    if saved["fingerprint"] != fingerprint:
        return rejected(422, None, ["This Idempotency-Key was used with a different request."])
    return JSONResponse(saved["answer"], status_code=saved["status"], headers=saved["headers"])

# Without this setting, GET /test/ would redirect to /test. With it, a missing value gets a 404.
app = FastAPI(title="Loan Calculator", version="1.0", description="Quotes for loans. Each quote has an Id, and you use that Id in its address.", redirect_slashes=False)

# The page describes only the routes this step covers. Other routes join the page in a later lesson.
DOCUMENTED_ROUTES = {"/loan-quotes/{quote_id}": ["get"], "/loan-quotes": ["post"]}


def documented_only():
    if app.openapi_schema:
        return app.openapi_schema
    schema = get_openapi(title=app.title, version=app.version, description=app.description, routes=app.routes)
    schema["paths"] = {
        path: {method: operation for method, operation in methods.items() if method in DOCUMENTED_ROUTES[path]}
        for path, methods in schema["paths"].items()
        if path in DOCUMENTED_ROUTES
    }
    app.openapi_schema = schema
    return schema


app.openapi = documented_only


# FastAPI serves its Swagger UI page at /docs. With redirect_slashes off, /docs/ needs its own answer, so it gets the same page.
@app.get("/docs/", include_in_schema=False)
@app.get("/docs/index.html", include_in_schema=False)
def docs_with_slash():
    return get_swagger_ui_html(openapi_url="/openapi.json", title="Loan Calculator")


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
    request_id = body.get("RequestId")
    if not (isinstance(request_id, str) and request_id.strip()):
        return rejected(400, None, ["RequestId is required."])
    errors = check_terms_present(body)
    if not errors:
        errors = validate_terms(body["Amount"], body["AnnualRate"], body["TermMonths"])
    if errors:
        return rejected(400, request_id, errors)
    payment = monthly_payment(body["Amount"], body["AnnualRate"], body["TermMonths"])
    return JSONResponse({"RequestId": request_id, "Success": True, "Errors": [], "MonthlyPayment": float(payment)})


def version_of(request: Request) -> str:
    """The version a request asks for: the version in the URL, else the Api-Version header, else 1."""
    if request.url.path.startswith("/v2/"):
        return "2"
    return request.headers.get("api-version", "1")


def for_version(quote: dict, version: str) -> dict:
    """Version 2 calls MonthlyPayment by the name Payment. Version 1 keeps the name it always had."""
    if version != "2" or "MonthlyPayment" not in quote:
        return quote
    renamed = dict(quote)
    renamed["Payment"] = renamed.pop("MonthlyPayment")
    return renamed


# The loan quote endpoints. The quotes live in the store, so they last only as long as the server runs.

def envelope(request_id, **data) -> dict:
    """The response base comes first, then the answer's own data."""
    return {"RequestId": request_id, "Success": True, "Errors": [], **data}


def with_total(quote: dict) -> dict:
    """Adds TotalPaid, the monthly payment times the number of months. A caller that doesn't read the field doesn't notice it."""
    return {**quote, "TotalPaid": round(quote["MonthlyPayment"] * quote["TermMonths"], 2)}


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
    """Reads a JSON object with a RequestId. Returns (body, None), or (None, the error answer)."""
    if not is_json(request):
        return None, unsupported_type()
    try:
        body = json.loads(await request.body())
    except ValueError:
        return None, rejected(400, None, ["The body must be valid JSON."])
    if not isinstance(body, dict):
        return None, rejected(400, None, ["The body must be a JSON object."])
    request_id = body.get("RequestId")
    if not (isinstance(request_id, str) and request_id.strip()):
        return None, rejected(400, None, ["RequestId is required."])
    return body, None


from urllib.parse import urlencode

SORTABLE = ["Id", "Amount", "AnnualRate", "TermMonths", "MonthlyPayment"]
SORT_MESSAGE = "sort must be Id, Amount, AnnualRate, TermMonths or MonthlyPayment, with a - in front to reverse the order."
DEFAULT_PAGE_SIZE = 10
MAX_PAGE_SIZE = 100

ALLOWED_QUERY = {"page", "pageSize", "sort", "after", "fields", "Status", "TermMonths", "minAmount", "maxAmount", "minMonthlyPayment", "maxMonthlyPayment"}


def parse_positive(text, name, default, maximum=None):
    # Returns the number and any errors. An empty value means the default.
    if text is None or text == "":
        return default, []
    if not text.isdigit() or int(text) < 1:
        return None, [f"{name} must be a whole number of 1 or more."]
    value = int(text)
    if maximum is not None and value > maximum:
        return None, [f"{name} must be {maximum} or less."]
    return value, []


def sort_quotes(quotes, text):
    # Returns the quotes in the order asked for, or None when the field isn't one we can sort by.
    # Sorting by Id first means quotes with the same value keep their Id order.
    if not text:
        return quotes
    descending = text.startswith("-")
    field = text[1:] if descending else text
    if field not in SORTABLE:
        return None
    by_id = sorted(quotes, key=lambda quote: quote["Id"])
    return sorted(by_id, key=lambda quote: quote[field], reverse=descending)


def parse_number(text, name, errors):
    try:
        return float(text)
    except ValueError:
        errors.append(f"{name} must be a number.")
        return None


def range_filter(quotes, query, field, low_name, high_name, errors):
    low = query.get(low_name)
    high = query.get(high_name)
    low_value = parse_number(low, low_name, errors) if low is not None else None
    high_value = parse_number(high, high_name, errors) if high is not None else None
    if low_value is not None and high_value is not None and low_value > high_value:
        errors.append(f"{low_name} can't be more than {high_name}.")
    if low_value is not None:
        quotes = [quote for quote in quotes if quote[field] >= low_value]
    if high_value is not None:
        quotes = [quote for quote in quotes if quote[field] <= high_value]
    return quotes


def filter_quotes(quotes, query):
    # Each filter keeps only the quotes that match it. A filter with a value that breaks its rule adds an error.
    errors = []
    status = query.get("Status")
    if status is not None:
        quotes = [quote for quote in quotes if quote["Status"] == status]
    term = query.get("TermMonths")
    if term is not None:
        if term.isdigit():
            quotes = [quote for quote in quotes if quote["TermMonths"] == int(term)]
        else:
            errors.append("TermMonths must be a whole number.")
    quotes = range_filter(quotes, query, "Amount", "minAmount", "maxAmount", errors)
    quotes = range_filter(quotes, query, "MonthlyPayment", "minMonthlyPayment", "maxMonthlyPayment", errors)
    return quotes, errors


def next_page_link(query, page):
    # The next page keeps every other query value the caller sent, and sets page last.
    pairs = [(name, value) for name, value in query.multi_items() if name != "page"]
    pairs.append(("page", str(page)))
    return "/loan-quotes?" + urlencode(pairs)


FIELDS = ["Id", "Amount", "AnnualRate", "TermMonths", "MonthlyPayment", "Status"]


def shape(quotes, requested):
    # Each quote with only the requested fields. Id is always included.
    if not requested:
        return quotes
    names = ["Id"] + [name for name in requested if name != "Id"]
    return [{name: quote[name] for name in names} for quote in quotes]


def cached_answer(request: Request, payload: dict, extra_headers: dict | None = None) -> Response:
    # The ETag is a fingerprint of the whole answer, so any change to the list changes it.
    body = json.dumps(payload).encode("utf-8")
    tag = '"' + hashlib.sha256(body).hexdigest()[:16] + '"'
    headers = {"Cache-Control": "max-age=60", "ETag": tag, **(extra_headers or {})}
    if request.headers.get("if-none-match") == tag:
        return Response(status_code=304, headers=headers)
    return Response(content=body, media_type="application/json", headers=headers)


# The versions this server answers. Version 1 is the only one so far.
SUPPORTED_VERSIONS = ["1", "2"]


def version_problem(request: Request):
    """Returns an error answer when the Api-Version header asks for a version this server doesn't have, or None when the request is fine."""
    header = request.headers.get("api-version")
    if header is not None and header not in SUPPORTED_VERSIONS:
        return rejected(400, None, ["Api-Version must be 1 or 2."])
    path = request.url.path
    url_version = "2" if path.startswith("/v2/") else "1" if path.startswith("/v1/") else None
    if url_version is not None and header is not None and header != url_version:
        return rejected(400, None, ["The version in the URL and the Api-Version header must match."])
    return None


@app.get("/v2/loan-quotes")
@app.get("/v1/loan-quotes")
@app.get("/loan-quotes")
def list_quotes(request: Request):
    problem = version_problem(request)
    if problem is not None:
        return problem
    version = version_of(request)
    query = request.query_params
    unknown = [name for name in query.keys() if name not in ALLOWED_QUERY]
    if unknown:
        return rejected(400, None, [f"Unknown query parameter: {name}." for name in unknown])
    page_size, size_errors = parse_positive(query.get("pageSize"), "pageSize", DEFAULT_PAGE_SIZE, MAX_PAGE_SIZE)
    quotes, filter_errors = filter_quotes(store.all_quotes(), query)
    sorted_quotes = sort_quotes(quotes, query.get("sort"))
    requested = [name for name in query.get("fields", "").split(",") if name]
    field_errors = [f"fields has an unknown name: {name}." for name in requested if name not in FIELDS]
    errors = size_errors + filter_errors + field_errors + ([] if sorted_quotes is not None else [SORT_MESSAGE])
    if errors:
        return rejected(400, None, errors)
    if "after" in query:
        if "page" in query:
            return rejected(400, None, ["Send either page or after, not both."])
        after = query["after"]
        start = 0
        if after:
            ids = [quote["Id"] for quote in sorted_quotes]
            if after not in ids:
                return rejected(400, None, ["after must be the Id of a quote on the list."])
            start = ids.index(after) + 1
        items = sorted_quotes[start:start + page_size]
        next_cursor = items[-1]["Id"] if start + page_size < len(sorted_quotes) and items else None
        return cached_answer(request, envelope(None, Quotes=[for_version(quote, version) for quote in shape(items, requested)], PageSize=page_size, TotalCount=len(sorted_quotes), NextCursor=next_cursor))
    page, page_errors = parse_positive(query.get("page"), "page", 1)
    if page_errors:
        return rejected(400, None, page_errors)
    start = (page - 1) * page_size
    last_page = max(1, (len(sorted_quotes) + page_size - 1) // page_size)
    next_link = next_page_link(query, page + 1) if page < last_page else None
    headers = {"Link": f'<{next_link}>; rel="next"'} if next_link else {}
    return cached_answer(
        request,
        envelope(None, Quotes=[for_version(quote, version) for quote in shape(sorted_quotes[start:start + page_size], requested)], Page=page, PageSize=page_size, TotalCount=len(sorted_quotes), Next=next_link),
        headers,
    )
QUOTE_EXAMPLE = {"RequestId": None, "Success": True, "Errors": [], "Id": "7c9e6679-7425-40de-944b-e07fc1f90ae7", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12, "MonthlyPayment": 860.66, "TotalPaid": 10327.92, "Status": "Open"}
CREATE_EXAMPLE = {"RequestId": "lesson-1", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}
CREATE_DOCS = {
    "status_code": 201,
    "responses": {201: {"description": "The quote was created. The Location header holds its address.", "content": {"application/json": {"example": QUOTE_EXAMPLE}}}},
    "openapi_extra": {"requestBody": {"required": True, "content": {"application/json": {"example": CREATE_EXAMPLE}}}},
}


@app.post("/v2/loan-quotes", **CREATE_DOCS)
@app.post("/v1/loan-quotes", **CREATE_DOCS)
@app.post("/loan-quotes", **CREATE_DOCS)
async def create_quote(request: Request):
    problem = version_problem(request)
    if problem is not None:
        return problem
    version = version_of(request)
    body, error = await read_body(request)
    if error is not None:
        return error
    request_id = body["RequestId"]
    errors = check_terms(body, required=True)
    if errors:
        return rejected(400, request_id, errors)
    errors = validate_terms(body["Amount"], body["AnnualRate"], body["TermMonths"])
    if errors:
        return rejected(422, request_id, errors)
    key = request.headers.get("idempotency-key")
    fingerprint = json.dumps([body["Amount"], body["AnnualRate"], body["TermMonths"], version])
    if key is not None:
        saved = replay_answer(key, fingerprint)
        if saved is not None:
            return saved
    wait = seconds_until_create_allowed()
    if wait > 0:
        limited = rejected(429, request_id, ["Too many quotes were created recently. Wait for the Retry-After time, then try again."])
        limited.headers["Retry-After"] = str(wait)
        return limited
    payment = float(monthly_payment(body["Amount"], body["AnnualRate"], body["TermMonths"]))
    quote = store.add(body["Amount"], body["AnnualRate"], body["TermMonths"], payment)
    CREATE_TIMES.append(time.monotonic())
    answer = envelope(request_id, **for_version(with_total(quote), version))
    headers = {"Location": f"/loan-quotes/{quote['Id']}"}
    if key is not None:
        IDEMPOTENCY[key] = {"answer": answer, "status": 201, "headers": headers, "fingerprint": fingerprint}
    return JSONResponse(answer, status_code=201, headers=headers)

def quote_etag(quote: dict) -> str:
    # The fields that make up the quote, written the same way in every language, so the ETag matches across the three servers.
    text = "|".join([quote["Id"], f"{quote['Amount']:.2f}", f"{quote['AnnualRate']:.4f}", str(quote["TermMonths"]), f"{quote['MonthlyPayment']:.2f}", quote["Status"]])
    return '"' + hashlib.sha256(text.encode("utf-8")).hexdigest()[:16] + '"'


# What the description says a read-one answer can be. FastAPI builds the description from these declarations.
QUOTE_RESPONSES = {
    200: {"description": "The quote.", "content": {"application/json": {"example": QUOTE_EXAMPLE}}},
    404: {"description": "No quote has that Id."},
}


@app.get("/v2/loan-quotes/{quote_id}", summary="Read one loan quote", responses=QUOTE_RESPONSES)
@app.get("/v1/loan-quotes/{quote_id}", summary="Read one loan quote", responses=QUOTE_RESPONSES)
@app.get("/loan-quotes/{quote_id}", summary="Read one loan quote", responses=QUOTE_RESPONSES)
def get_quote(quote_id: str, request: Request):
    problem = version_problem(request)
    if problem is not None:
        return problem
    version = version_of(request)
    quote = store.find(quote_id)
    if quote is None:
        return rejected(404, None, ["No quote has that Id."])
    tag = quote_etag(quote)
    headers = {"Cache-Control": "max-age=60", "ETag": tag, "Vary": "Api-Version"}
    if request.headers.get("if-none-match") == tag:
        return Response(status_code=304, headers=headers)
    return JSONResponse(envelope(None, **for_version(with_total(quote), version)), headers=headers)

async def change_quote(request: Request, quote_id: str, replacing: bool):
    body, error = await read_body(request)
    if error is not None:
        return error
    request_id = body["RequestId"]
    quote = store.find(quote_id)
    if quote is None:
        return rejected(404, request_id, ["No quote has that Id."])
    if quote["Status"] == "Accepted":
        return rejected(409, request_id, ["The quote has been accepted, so its terms can't change."])
    errors = check_terms(body, required=replacing)
    if errors:
        return rejected(400, request_id, errors)
    amount = body.get("Amount", quote["Amount"])
    annual_rate = body.get("AnnualRate", quote["AnnualRate"])
    term_months = body.get("TermMonths", quote["TermMonths"])
    errors = validate_terms(amount, annual_rate, term_months)
    if errors:
        return rejected(422, request_id, errors)
    payment = float(monthly_payment(amount, annual_rate, term_months))
    updated = store.replace(quote_id, amount, annual_rate, term_months, payment)
    return JSONResponse(envelope(request_id, **for_version(with_total(updated), version_of(request))))


@app.put("/loan-quotes/{quote_id}")
async def replace_quote(quote_id: str, request: Request):
    return await change_quote(request, quote_id, replacing=True)


@app.patch("/loan-quotes/{quote_id}")
async def change_quote_fields(quote_id: str, request: Request):
    return await change_quote(request, quote_id, replacing=False)

@app.delete("/loan-quotes/{quote_id}")
def delete_quote(quote_id: str):
    if not store.remove(quote_id):
        return rejected(404, None, ["No quote has that Id."])
    return Response(status_code=204)

@app.post("/loan-quotes/{quote_id}/acceptance")
async def accept_quote(quote_id: str, request: Request):
    body, error = await read_body(request)
    if error is not None:
        return error
    request_id = body["RequestId"]
    key = request.headers.get("idempotency-key")
    fingerprint = f"accept:{quote_id}"
    if key is not None:
        saved = replay_answer(key, fingerprint)
        if saved is not None:
            return saved
    quote = store.find(quote_id)
    if quote is None:
        return rejected(404, request_id, ["No quote has that Id."])
    tag = request.headers.get("if-match")
    if tag is not None and tag != quote_etag(quote):
        return rejected(412, request_id, ["The quote has changed since you last read it."])
    if store.accepted_at(quote_id) is not None:
        return rejected(409, request_id, ["The quote has already been accepted."])
    stamp = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    store.accept(quote_id, stamp)
    answer = envelope(request_id, QuoteId=quote_id, AcceptedAt=stamp)
    headers = {"Location": f"/loan-quotes/{quote_id}/acceptance"}
    if key is not None:
        IDEMPOTENCY[key] = {"answer": answer, "status": 201, "headers": headers, "fingerprint": fingerprint}
    return JSONResponse(answer, status_code=201, headers=headers)


@app.get("/loan-quotes/{quote_id}/acceptance")
def get_acceptance(quote_id: str):
    stamp = store.accepted_at(quote_id)
    if stamp is None:
        return rejected(404, None, ["No quote has been accepted with that Id."])
    return JSONResponse(envelope(None, QuoteId=quote_id, AcceptedAt=stamp))


if __name__ == "__main__":
    uvicorn.run(app, host="localhost", port=5000)
```

### `ch01_reference_server/store.py`

```python
"""The in-memory store for loan quotes. It lives as long as the server process does."""
import uuid

# The quote that is here when the server starts. The lessons use its Id, so each request has a quote to work on.
SEED_ID = "7c9e6679-7425-40de-944b-e07fc1f90ae7"
# Twenty-four more quotes, generated from fixed terms, so a list has enough quotes to page through.
_quotes: dict[str, dict] = {
    "7c9e6679-7425-40de-944b-e07fc1f90ae7": {"Id": "7c9e6679-7425-40de-944b-e07fc1f90ae7", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12, "MonthlyPayment": 860.66, "Status": "Open"},
    "00000000-0000-4000-8000-000000000001": {"Id": "00000000-0000-4000-8000-000000000001", "Amount": 5000, "AnnualRate": 0.03, "TermMonths": 12, "MonthlyPayment": 423.47, "Status": "Open"},
    "00000000-0000-4000-8000-000000000002": {"Id": "00000000-0000-4000-8000-000000000002", "Amount": 7500, "AnnualRate": 0.035, "TermMonths": 24, "MonthlyPayment": 324.02, "Status": "Open"},
    "00000000-0000-4000-8000-000000000003": {"Id": "00000000-0000-4000-8000-000000000003", "Amount": 10000, "AnnualRate": 0.04, "TermMonths": 36, "MonthlyPayment": 295.24, "Status": "Open"},
    "00000000-0000-4000-8000-000000000004": {"Id": "00000000-0000-4000-8000-000000000004", "Amount": 12500, "AnnualRate": 0.045, "TermMonths": 48, "MonthlyPayment": 285.04, "Status": "Open"},
    "00000000-0000-4000-8000-000000000005": {"Id": "00000000-0000-4000-8000-000000000005", "Amount": 15000, "AnnualRate": 0.05, "TermMonths": 60, "MonthlyPayment": 283.07, "Status": "Accepted"},
    "00000000-0000-4000-8000-000000000006": {"Id": "00000000-0000-4000-8000-000000000006", "Amount": 17500, "AnnualRate": 0.055, "TermMonths": 12, "MonthlyPayment": 1502.14, "Status": "Open"},
    "00000000-0000-4000-8000-000000000007": {"Id": "00000000-0000-4000-8000-000000000007", "Amount": 20000, "AnnualRate": 0.06, "TermMonths": 24, "MonthlyPayment": 886.41, "Status": "Open"},
    "00000000-0000-4000-8000-000000000008": {"Id": "00000000-0000-4000-8000-000000000008", "Amount": 22500, "AnnualRate": 0.065, "TermMonths": 36, "MonthlyPayment": 689.6, "Status": "Open"},
    "00000000-0000-4000-8000-000000000009": {"Id": "00000000-0000-4000-8000-000000000009", "Amount": 25000, "AnnualRate": 0.03, "TermMonths": 48, "MonthlyPayment": 553.36, "Status": "Open"},
    "00000000-0000-4000-8000-000000000010": {"Id": "00000000-0000-4000-8000-000000000010", "Amount": 27500, "AnnualRate": 0.035, "TermMonths": 60, "MonthlyPayment": 500.27, "Status": "Accepted"},
    "00000000-0000-4000-8000-000000000011": {"Id": "00000000-0000-4000-8000-000000000011", "Amount": 30000, "AnnualRate": 0.04, "TermMonths": 12, "MonthlyPayment": 2554.5, "Status": "Open"},
    "00000000-0000-4000-8000-000000000012": {"Id": "00000000-0000-4000-8000-000000000012", "Amount": 32500, "AnnualRate": 0.045, "TermMonths": 24, "MonthlyPayment": 1418.55, "Status": "Open"},
    "00000000-0000-4000-8000-000000000013": {"Id": "00000000-0000-4000-8000-000000000013", "Amount": 35000, "AnnualRate": 0.05, "TermMonths": 36, "MonthlyPayment": 1048.98, "Status": "Open"},
    "00000000-0000-4000-8000-000000000014": {"Id": "00000000-0000-4000-8000-000000000014", "Amount": 37500, "AnnualRate": 0.055, "TermMonths": 48, "MonthlyPayment": 872.12, "Status": "Open"},
    "00000000-0000-4000-8000-000000000015": {"Id": "00000000-0000-4000-8000-000000000015", "Amount": 40000, "AnnualRate": 0.06, "TermMonths": 60, "MonthlyPayment": 773.31, "Status": "Accepted"},
    "00000000-0000-4000-8000-000000000016": {"Id": "00000000-0000-4000-8000-000000000016", "Amount": 42500, "AnnualRate": 0.065, "TermMonths": 12, "MonthlyPayment": 3667.6, "Status": "Open"},
    "00000000-0000-4000-8000-000000000017": {"Id": "00000000-0000-4000-8000-000000000017", "Amount": 45000, "AnnualRate": 0.03, "TermMonths": 24, "MonthlyPayment": 1934.15, "Status": "Open"},
    "00000000-0000-4000-8000-000000000018": {"Id": "00000000-0000-4000-8000-000000000018", "Amount": 47500, "AnnualRate": 0.035, "TermMonths": 36, "MonthlyPayment": 1391.85, "Status": "Open"},
    "00000000-0000-4000-8000-000000000019": {"Id": "00000000-0000-4000-8000-000000000019", "Amount": 50000, "AnnualRate": 0.04, "TermMonths": 48, "MonthlyPayment": 1128.95, "Status": "Open"},
    "00000000-0000-4000-8000-000000000020": {"Id": "00000000-0000-4000-8000-000000000020", "Amount": 52500, "AnnualRate": 0.045, "TermMonths": 60, "MonthlyPayment": 978.76, "Status": "Accepted"},
    "00000000-0000-4000-8000-000000000021": {"Id": "00000000-0000-4000-8000-000000000021", "Amount": 55000, "AnnualRate": 0.05, "TermMonths": 12, "MonthlyPayment": 4708.41, "Status": "Open"},
    "00000000-0000-4000-8000-000000000022": {"Id": "00000000-0000-4000-8000-000000000022", "Amount": 57500, "AnnualRate": 0.055, "TermMonths": 24, "MonthlyPayment": 2535.5, "Status": "Open"},
    "00000000-0000-4000-8000-000000000023": {"Id": "00000000-0000-4000-8000-000000000023", "Amount": 60000, "AnnualRate": 0.06, "TermMonths": 36, "MonthlyPayment": 1825.32, "Status": "Open"},
    "00000000-0000-4000-8000-000000000024": {"Id": "00000000-0000-4000-8000-000000000024", "Amount": 62500, "AnnualRate": 0.065, "TermMonths": 48, "MonthlyPayment": 1482.18, "Status": "Open"},
}
_acceptances: dict[str, str] = {
    "00000000-0000-4000-8000-000000000005": "2026-11-30T15:00:00Z",
    "00000000-0000-4000-8000-000000000010": "2026-11-30T15:00:00Z",
    "00000000-0000-4000-8000-000000000015": "2026-11-30T15:00:00Z",
    "00000000-0000-4000-8000-000000000020": "2026-11-30T15:00:00Z",
}


def all_quotes() -> list[dict]:
    # Sorted by Id, so every request sees the same order. A page is only meaningful if the order is fixed.
    return sorted(_quotes.values(), key=lambda quote: quote["Id"])


def find(quote_id: str) -> dict | None:
    return _quotes.get(quote_id)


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


def replace(quote_id: str, amount, annual_rate, term_months, payment: float) -> dict | None:
    existing = _quotes.get(quote_id)
    if existing is None:
        return None
    updated = {**existing, "Amount": amount, "AnnualRate": annual_rate, "TermMonths": term_months, "MonthlyPayment": payment}
    _quotes[quote_id] = updated
    return updated


def remove(quote_id: str) -> bool:
    _acceptances.pop(quote_id, None)
    return _quotes.pop(quote_id, None) is not None


def accept(quote_id: str, accepted_at: str) -> None:
    _quotes[quote_id] = {**_quotes[quote_id], "Status": "Accepted"}
    _acceptances[quote_id] = accepted_at


def accepted_at(quote_id: str) -> str | None:
    return _acceptances.get(quote_id)
```

@javascript
Where the files go (paths are relative to your project folder):

```text
├── CHANGELOG.md   <- copy this file
├── openapi.yaml   <- copy this file
├── server.js   <- copy this file
└── store.js   <- copy this file
```

### `CHANGELOG.md`

```javascript
# Changelog

All changes to the loan quote API. Each entry says whether a caller must change anything.

## Unreleased

### Added

* `TotalPaid` on every quote answer: the monthly payment times the number of months. Callers that don't read it need no change.
* The `Api-Version` header. It accepts `1` or `2`.
* Version 2 of the quote routes, under `/v2/`, or with `Api-Version: 2`. Its quote answers call `MonthlyPayment` `Payment`.

### Notes for callers

* Version 1 keeps working, and its answers are unchanged apart from `TotalPaid`.
* To move to version 2, rename `MonthlyPayment` to `Payment` in your code.
* A request that names a version the server doesn't have gets `400 Bad Request`.
* A URL version and an `Api-Version` header that disagree get `400 Bad Request`.

## 1.0

### Added

* The quote routes: list, create, read one, change, delete, and accept.
```

### `openapi.yaml`

```javascript
openapi: 3.1.0
info:
  title: Loan Calculator
  version: "1.0"
  description: Quotes for loans. Each quote has an Id, and you use that Id in its address.
paths:
  /loan-quotes/{quoteId}:
    get:
      summary: Read one loan quote
      parameters:
        - name: quoteId
          in: path
          required: true
          description: The Id the server gave the quote.
          schema:
            type: string
      responses:
        "200":
          description: The quote.
          content:
            application/json:
              schema:
                $ref: "#/components/schemas/QuoteAnswer"
              example:
                RequestId: null
                Success: true
                Errors: []
                Id: 7c9e6679-7425-40de-944b-e07fc1f90ae7
                Amount: 10000
                AnnualRate: 0.06
                TermMonths: 12
                MonthlyPayment: 860.66
                TotalPaid: 10327.92
                Status: Open
        "404":
          description: No quote has that Id.
          content:
            application/json:
              schema:
                $ref: "#/components/schemas/ErrorAnswer"
  /loan-quotes:
    post:
      summary: Create a loan quote
      requestBody:
        required: true
        content:
          application/json:
            schema:
              $ref: "#/components/schemas/LoanRequest"
            example:
              RequestId: lesson-1
              Amount: 10000
              AnnualRate: 0.06
              TermMonths: 12
      responses:
        "201":
          description: The quote was created. The Location header holds its address.
          content:
            application/json:
              schema:
                $ref: "#/components/schemas/QuoteAnswer"
              example:
                RequestId: lesson-1
                Success: true
                Errors: []
                Id: 7c9e6679-7425-40de-944b-e07fc1f90ae7
                Amount: 10000
                AnnualRate: 0.06
                TermMonths: 12
                MonthlyPayment: 860.66
                TotalPaid: 10327.92
                Status: Open
        "400":
          description: A term is missing or has the wrong type.
          content:
            application/json:
              schema:
                $ref: "#/components/schemas/ErrorAnswer"
        "422":
          description: The terms are well formed, but a rule rejects them.
          content:
            application/json:
              schema:
                $ref: "#/components/schemas/ErrorAnswer"
components:
  schemas:
    QuoteAnswer:
      type: object
      required: [RequestId, Success, Errors, Id, Amount, AnnualRate, TermMonths, MonthlyPayment, TotalPaid, Status]
      properties:
        RequestId:
          type: ["string", "null"]
        Success:
          type: boolean
        Errors:
          type: array
          items:
            type: string
        Id:
          type: string
        Amount:
          type: number
        AnnualRate:
          type: number
        TermMonths:
          type: integer
        MonthlyPayment:
          type: number
        TotalPaid:
          type: number
        Status:
          type: string
          enum: [Open, Accepted]
    LoanRequest:
      type: object
      required: [RequestId, Amount, AnnualRate, TermMonths]
      properties:
        RequestId:
          type: string
        Amount:
          type: number
        AnnualRate:
          type: number
        TermMonths:
          type: integer
    ErrorAnswer:
      type: object
      required: [RequestId, Success, Errors]
      properties:
        RequestId:
          type: ["string", "null"]
        Success:
          type: boolean
          const: false
        Errors:
          type: array
          items:
            type: string
```

### `server.js`

```javascript
// The reference server for the loan calculator in JavaScript, built on Express.
// Start it from your project folder with `node server.js`.
// It listens on http://localhost:5000.
import { readFileSync } from "node:fs";
import { createHash } from "node:crypto";
import swaggerUi from "swagger-ui-express";
import { parse } from "yaml";
import express from "express";
import { monthlyPayment } from "./loancalculator/payment.js";
import { validateTerms } from "./loancalculator/validation.js";
import { allQuotes, findQuote, addQuote, replaceQuote, removeQuote, acceptQuote, acceptedAt } from "./store.js";

const app = express();

// The description of the API, written by hand in openapi.yaml. It is served as JSON at /openapi.json.
const openapiDocument = parse(readFileSync(new URL("./openapi.yaml", import.meta.url), "utf8"));
app.get("/openapi.json", (req, res) => res.json(openapiDocument));
app.get(["/docs", "/docs/", "/docs/index.html"], swaggerUi.setup(openapiDocument));
app.use("/docs", swaggerUi.serve, swaggerUi.setup(openapiDocument));

// Answers already given for an Idempotency-Key. A retried request gets the saved answer, not a second quote.
const idempotency = new Map();

// Creates are limited to 20 in any 60-second window. Retried requests with a saved answer don't count.
const CREATE_LIMIT = 20;
const CREATE_WINDOW_MS = 60000;
const createTimes = [];

function secondsUntilCreateAllowed() {
  const now = Date.now();
  while (createTimes.length > 0 && now - createTimes[0] >= CREATE_WINDOW_MS) createTimes.shift();
  if (createTimes.length < CREATE_LIMIT) return 0;
  return Math.max(1, Math.ceil((CREATE_WINDOW_MS - (now - createTimes[0])) / 1000));
}

// Express would add its own ETag to every answer. Turning that off lets this server make its own, so you can see how it works.
app.set("etag", false);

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
  const requestId = body.RequestId;
  if (typeof requestId !== "string" || requestId.trim() === "") {
    return rejected(res, 400, null, ["RequestId is required."]);
  }
  let errors = checkTermsPresent(body);
  if (errors.length === 0) errors = validateTerms(body.Amount, body.AnnualRate, body.TermMonths);
  if (errors.length > 0) return rejected(res, 400, requestId, errors);
  const payment = monthlyPayment(body.Amount, body.AnnualRate, body.TermMonths);
  res.json({ RequestId: requestId, Success: true, Errors: [], MonthlyPayment: Number(payment.toString()) });
});

// The versions this server answers. Version 1 is the only one so far.
const SUPPORTED_VERSIONS = ["1", "2"];

// Sends an error answer and returns true when the Api-Version header asks for a version this server doesn't have.
function badVersion(req, res) {
  const header = req.get("Api-Version");
  const urlVersion = req.path.startsWith("/v2/") ? "2" : req.path.startsWith("/v1/") ? "1" : undefined;
  if (header !== undefined && !SUPPORTED_VERSIONS.includes(header)) {
    rejected(res, 400, null, ["Api-Version must be 1 or 2."]);
    return true;
  }
  if (urlVersion !== undefined && header !== undefined && header !== urlVersion) {
    rejected(res, 400, null, ["The version in the URL and the Api-Version header must match."]);
    return true;
  }
  return false;
}

// Adds TotalPaid, the monthly payment times the number of months. A caller that doesn't read the field doesn't notice it.
function withTotal(quote) {
  return { ...quote, TotalPaid: Math.round(quote.MonthlyPayment * quote.TermMonths * 100) / 100 };
}

// The version a request asks for: the version in the URL, else the Api-Version header, else 1.
function versionOf(req) {
  if (req.path.startsWith("/v2/")) return "2";
  return req.get("Api-Version") ?? "1";
}

// Version 2 calls MonthlyPayment by the name Payment. Version 1 keeps the name it always had.
function forVersion(quote, version) {
  if (version !== "2" || !("MonthlyPayment" in quote)) return quote;
  const { MonthlyPayment, ...rest } = quote;
  return { ...rest, Payment: MonthlyPayment };
}

// The loan quote endpoints. The quotes live in the store, so they last only as long as the server runs.
// The response base comes first, then the answer's own data.
function answer(requestId, data) {
  return { RequestId: requestId, Success: true, Errors: [], ...data };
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

// Reads a JSON object with a RequestId. Returns the object, or null after it has written the error answer.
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
  if (typeof body.RequestId !== "string" || body.RequestId.trim() === "") {
    rejected(res, 400, null, ["RequestId is required."]);
    return null;
  }
  return body;
}

const SORTABLE = ["Id", "Amount", "AnnualRate", "TermMonths", "MonthlyPayment"];
const SORT_MESSAGE = "sort must be Id, Amount, AnnualRate, TermMonths or MonthlyPayment, with a - in front to reverse the order.";
const DEFAULT_PAGE_SIZE = 10;
const MAX_PAGE_SIZE = 100;

function parsePositive(text, name, fallback, maximum) {
  if (text === undefined || text === "") return { value: fallback, errors: [] };
  if (typeof text !== "string" || !/^\d+$/.test(text) || Number(text) < 1) {
    return { value: null, errors: [`${name} must be a whole number of 1 or more.`] };
  }
  if (maximum !== undefined && Number(text) > maximum) {
    return { value: null, errors: [`${name} must be ${maximum} or less.`] };
  }
  return { value: Number(text), errors: [] };
}

function compareValues(a, b) {
  return a < b ? -1 : a > b ? 1 : 0;
}

// Returns the quotes in the order asked for, or null when the field isn't one we can sort by.
// Sorting by Id first means quotes with the same value keep their Id order.
function sortQuotes(quotes, text) {
  if (text === undefined || text === "") return quotes;
  if (typeof text !== "string") return null;
  const descending = text.startsWith("-");
  const field = descending ? text.slice(1) : text;
  if (!SORTABLE.includes(field)) return null;
  const direction = descending ? -1 : 1;
  const byId = [...quotes].sort((a, b) => compareValues(a.Id, b.Id));
  return byId.sort((a, b) => direction * compareValues(a[field], b[field]));
}

const ALLOWED_QUERY = ["page", "pageSize", "sort", "after", "fields", "Status", "TermMonths", "minAmount", "maxAmount", "minMonthlyPayment", "maxMonthlyPayment"];

function parseNumber(text, name, errors) {
  const value = Number(text);
  if (text === "" || Number.isNaN(value)) {
    errors.push(`${name} must be a number.`);
    return null;
  }
  return value;
}

function rangeFilter(quotes, query, field, lowName, highName, errors) {
  const low = query[lowName] === undefined ? null : parseNumber(query[lowName], lowName, errors);
  const high = query[highName] === undefined ? null : parseNumber(query[highName], highName, errors);
  if (low !== null && high !== null && low > high) errors.push(`${lowName} can't be more than ${highName}.`);
  let result = quotes;
  if (low !== null) result = result.filter((quote) => quote[field] >= low);
  if (high !== null) result = result.filter((quote) => quote[field] <= high);
  return result;
}

// Each filter keeps only the quotes that match it. A filter with a value that breaks its rule adds an error.
function filterQuotes(quotes, query) {
  const errors = [];
  let result = quotes;
  if (query.Status !== undefined) result = result.filter((quote) => quote.Status === query.Status);
  if (query.TermMonths !== undefined) {
    if (/^\d+$/.test(query.TermMonths)) result = result.filter((quote) => quote.TermMonths === Number(query.TermMonths));
    else errors.push("TermMonths must be a whole number.");
  }
  result = rangeFilter(result, query, "Amount", "minAmount", "maxAmount", errors);
  result = rangeFilter(result, query, "MonthlyPayment", "minMonthlyPayment", "maxMonthlyPayment", errors);
  return { quotes: result, errors };
}

// The next page keeps every other query value the caller sent, and sets page last.
function nextPageLink(query, page) {
  const params = new URLSearchParams();
  for (const [name, value] of Object.entries(query)) {
    if (name !== "page") params.set(name, String(value));
  }
  params.set("page", String(page));
  return `/loan-quotes?${params.toString()}`;
}

const FIELDS = ["Id", "Amount", "AnnualRate", "TermMonths", "MonthlyPayment", "Status"];

// Each quote with only the requested fields. Id is always included.
function shapeQuotes(quotes, requested) {
  if (requested.length === 0) return quotes;
  const names = ["Id", ...requested.filter((name) => name !== "Id")];
  return quotes.map((quote) => Object.fromEntries(names.map((name) => [name, quote[name]])));
}

// The ETag is a fingerprint of the whole answer, so any change to the list changes it.
function cachedAnswer(req, res, payload) {
  const tag = `"${createHash("sha256").update(JSON.stringify(payload)).digest("hex").slice(0, 16)}"`;
  res.set({ "Cache-Control": "max-age=60", ETag: tag });
  if (req.get("If-None-Match") === tag) return res.status(304).end();
  return res.json(payload);
}

app.get(["/loan-quotes", "/v1/loan-quotes", "/v2/loan-quotes"], (req, res) => {
  if (badVersion(req, res)) return;
  const version = versionOf(req);
  const unknown = Object.keys(req.query).filter((name) => !ALLOWED_QUERY.includes(name));
  if (unknown.length > 0) return rejected(res, 400, null, unknown.map((name) => `Unknown query parameter: ${name}.`));
  const size = parsePositive(req.query.pageSize, "pageSize", DEFAULT_PAGE_SIZE, MAX_PAGE_SIZE);
  const filtered = filterQuotes(allQuotes(), req.query);
  const sorted = sortQuotes(filtered.quotes, req.query.sort);
  const requested = typeof req.query.fields === "string" ? req.query.fields.split(",").filter((name) => name !== "") : [];
  const fieldErrors = requested.filter((name) => !FIELDS.includes(name)).map((name) => `fields has an unknown name: ${name}.`);
  const errors = [...size.errors, ...filtered.errors, ...fieldErrors, ...(sorted === null ? [SORT_MESSAGE] : [])];
  if (errors.length > 0) return rejected(res, 400, null, errors);
  if ("after" in req.query) {
    if ("page" in req.query) return rejected(res, 400, null, ["Send either page or after, not both."]);
    const after = req.query.after;
    let start = 0;
    if (after !== "") {
      const index = sorted.findIndex((quote) => quote.Id === after);
      if (index < 0) return rejected(res, 400, null, ["after must be the Id of a quote on the list."]);
      start = index + 1;
    }
    const items = sorted.slice(start, start + size.value);
    const nextCursor = start + size.value < sorted.length && items.length > 0 ? items[items.length - 1].Id : null;
    return cachedAnswer(req, res, answer(null, { Quotes: shapeQuotes(items, requested).map((quote) => forVersion(quote, version)), PageSize: size.value, TotalCount: sorted.length, NextCursor: nextCursor }));
  }
  const page = parsePositive(req.query.page, "page", 1);
  if (page.errors.length > 0) return rejected(res, 400, null, page.errors);
  const start = (page.value - 1) * size.value;
  const lastPage = Math.max(1, Math.ceil(sorted.length / size.value));
  const next = page.value < lastPage ? nextPageLink(req.query, page.value + 1) : null;
  if (next !== null) res.set("Link", `<${next}>; rel="next"`);
  return cachedAnswer(req, res, answer(null, { Quotes: shapeQuotes(sorted.slice(start, start + size.value), requested).map((quote) => forVersion(quote, version)), Page: page.value, PageSize: size.value, TotalCount: sorted.length, Next: next }));
});

app.post(["/loan-quotes", "/v1/loan-quotes", "/v2/loan-quotes"], (req, res) => {
  if (badVersion(req, res)) return;
  const version = versionOf(req);
  const body = readBody(req, res);
  if (body === null) return;
  const requestId = body.RequestId;
  let errors = checkTerms(body, true);
  if (errors.length > 0) return rejected(res, 400, requestId, errors);
  errors = validateTerms(body.Amount, body.AnnualRate, body.TermMonths);
  if (errors.length > 0) return rejected(res, 422, requestId, errors);
  const key = req.get("Idempotency-Key");
  const fingerprint = JSON.stringify([body.Amount, body.AnnualRate, body.TermMonths, version]);
  if (key !== undefined && idempotency.has(key)) {
    const replay = idempotency.get(key);
    if (replay.fingerprint !== fingerprint) return rejected(res, 422, requestId, ["This Idempotency-Key was used with a different request."]);
    return res.status(replay.status).set(replay.headers).json(replay.answer);
  }
  const wait = secondsUntilCreateAllowed();
  if (wait > 0) {
    res.set("Retry-After", String(wait));
    return rejected(res, 429, requestId, ["Too many quotes were created recently. Wait for the Retry-After time, then try again."]);
  }
  const payment = Number(monthlyPayment(body.Amount, body.AnnualRate, body.TermMonths).toString());
  const quote = addQuote(body.Amount, body.AnnualRate, body.TermMonths, payment);
  createTimes.push(Date.now());
  const saved = { answer: answer(requestId, forVersion(withTotal(quote), version)), status: 201, headers: { Location: `/loan-quotes/${quote.Id}` }, fingerprint };
  if (key !== undefined) idempotency.set(key, saved);
  return res.status(saved.status).set(saved.headers).json(saved.answer);
});

// The ETag is a short fingerprint of the quote's fields, written the same way in every language.
function quoteEtag(quote) {
  const text = [quote.Id, quote.Amount.toFixed(2), quote.AnnualRate.toFixed(4), String(quote.TermMonths), quote.MonthlyPayment.toFixed(2), quote.Status].join("|");
  return `"${createHash("sha256").update(text).digest("hex").slice(0, 16)}"`;
}

app.get(["/loan-quotes/:quoteId", "/v1/loan-quotes/:quoteId", "/v2/loan-quotes/:quoteId"], (req, res) => {
  if (badVersion(req, res)) return;
  const version = versionOf(req);
  const quote = findQuote(req.params.quoteId);
  if (quote === null) return rejected(res, 404, null, ["No quote has that Id."]);
  const tag = quoteEtag(quote);
  res.set({ "Cache-Control": "max-age=60", ETag: tag, Vary: "Api-Version" });
  if (req.get("If-None-Match") === tag) return res.status(304).end();
  res.json(answer(null, forVersion(withTotal(quote), version)));
});

function changeQuote(req, res, quoteId, replacing) {
  const body = readBody(req, res);
  if (body === null) return;
  const requestId = body.RequestId;
  const quote = findQuote(quoteId);
  if (quote === null) return rejected(res, 404, requestId, ["No quote has that Id."]);
  if (quote.Status === "Accepted") {
    return rejected(res, 409, requestId, ["The quote has been accepted, so its terms can't change."]);
  }
  const errors = checkTerms(body, replacing);
  if (errors.length > 0) return rejected(res, 400, requestId, errors);
  const amount = body.Amount ?? quote.Amount;
  const annualRate = body.AnnualRate ?? quote.AnnualRate;
  const termMonths = body.TermMonths ?? quote.TermMonths;
  const rules = validateTerms(amount, annualRate, termMonths);
  if (rules.length > 0) return rejected(res, 422, requestId, rules);
  const payment = Number(monthlyPayment(amount, annualRate, termMonths).toString());
  const updated = replaceQuote(quoteId, amount, annualRate, termMonths, payment);
  res.json(answer(requestId, forVersion(withTotal(updated), versionOf(req))));
}

app.put("/loan-quotes/:quoteId", (req, res) => changeQuote(req, res, req.params.quoteId, true));
app.patch("/loan-quotes/:quoteId", (req, res) => changeQuote(req, res, req.params.quoteId, false));

app.delete("/loan-quotes/:quoteId", (req, res) => {
  if (!removeQuote(req.params.quoteId)) return rejected(res, 404, null, ["No quote has that Id."]);
  res.status(204).end();
});

app.post("/loan-quotes/:quoteId/acceptance", (req, res) => {
  const body = readBody(req, res);
  if (body === null) return;
  const requestId = body.RequestId;
  const quoteId = req.params.quoteId;
  const key = req.get("Idempotency-Key");
  const fingerprint = `accept:${quoteId}`;
  if (key !== undefined && idempotency.has(key)) {
    const replay = idempotency.get(key);
    if (replay.fingerprint !== fingerprint) return rejected(res, 422, requestId, ["This Idempotency-Key was used with a different request."]);
    return res.status(replay.status).set(replay.headers).json(replay.answer);
  }
  const quote = findQuote(quoteId);
  if (quote === null) return rejected(res, 404, requestId, ["No quote has that Id."]);
  const tag = req.get("If-Match");
  if (tag !== undefined && tag !== quoteEtag(quote)) return rejected(res, 412, requestId, ["The quote has changed since you last read it."]);
  if (acceptedAt(quoteId) !== null) return rejected(res, 409, requestId, ["The quote has already been accepted."]);
  const stamp = new Date().toISOString().replace(/\.\d{3}Z$/, "Z");
  acceptQuote(quoteId, stamp);
  const saved = {
    answer: answer(requestId, { QuoteId: quoteId, AcceptedAt: stamp }),
    status: 201,
    headers: { Location: `/loan-quotes/${quoteId}/acceptance` },
    fingerprint,
  };
  if (key !== undefined) idempotency.set(key, saved);
  return res.status(saved.status).set(saved.headers).json(saved.answer);
});

app.get("/loan-quotes/:quoteId/acceptance", (req, res) => {
  const stamp = acceptedAt(req.params.quoteId);
  if (stamp === null) return rejected(res, 404, null, ["No quote has been accepted with that Id."]);
  res.json(answer(null, { QuoteId: req.params.quoteId, AcceptedAt: stamp }));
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
// Twenty-four more quotes, generated from fixed terms, so a list has enough quotes to page through.
const quotes = new Map([
  ["7c9e6679-7425-40de-944b-e07fc1f90ae7", { Id: "7c9e6679-7425-40de-944b-e07fc1f90ae7", Amount: 10000, AnnualRate: 0.06, TermMonths: 12, MonthlyPayment: 860.66, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000001", { Id: "00000000-0000-4000-8000-000000000001", Amount: 5000, AnnualRate: 0.03, TermMonths: 12, MonthlyPayment: 423.47, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000002", { Id: "00000000-0000-4000-8000-000000000002", Amount: 7500, AnnualRate: 0.035, TermMonths: 24, MonthlyPayment: 324.02, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000003", { Id: "00000000-0000-4000-8000-000000000003", Amount: 10000, AnnualRate: 0.04, TermMonths: 36, MonthlyPayment: 295.24, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000004", { Id: "00000000-0000-4000-8000-000000000004", Amount: 12500, AnnualRate: 0.045, TermMonths: 48, MonthlyPayment: 285.04, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000005", { Id: "00000000-0000-4000-8000-000000000005", Amount: 15000, AnnualRate: 0.05, TermMonths: 60, MonthlyPayment: 283.07, Status: "Accepted" }],
  ["00000000-0000-4000-8000-000000000006", { Id: "00000000-0000-4000-8000-000000000006", Amount: 17500, AnnualRate: 0.055, TermMonths: 12, MonthlyPayment: 1502.14, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000007", { Id: "00000000-0000-4000-8000-000000000007", Amount: 20000, AnnualRate: 0.06, TermMonths: 24, MonthlyPayment: 886.41, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000008", { Id: "00000000-0000-4000-8000-000000000008", Amount: 22500, AnnualRate: 0.065, TermMonths: 36, MonthlyPayment: 689.6, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000009", { Id: "00000000-0000-4000-8000-000000000009", Amount: 25000, AnnualRate: 0.03, TermMonths: 48, MonthlyPayment: 553.36, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000010", { Id: "00000000-0000-4000-8000-000000000010", Amount: 27500, AnnualRate: 0.035, TermMonths: 60, MonthlyPayment: 500.27, Status: "Accepted" }],
  ["00000000-0000-4000-8000-000000000011", { Id: "00000000-0000-4000-8000-000000000011", Amount: 30000, AnnualRate: 0.04, TermMonths: 12, MonthlyPayment: 2554.5, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000012", { Id: "00000000-0000-4000-8000-000000000012", Amount: 32500, AnnualRate: 0.045, TermMonths: 24, MonthlyPayment: 1418.55, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000013", { Id: "00000000-0000-4000-8000-000000000013", Amount: 35000, AnnualRate: 0.05, TermMonths: 36, MonthlyPayment: 1048.98, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000014", { Id: "00000000-0000-4000-8000-000000000014", Amount: 37500, AnnualRate: 0.055, TermMonths: 48, MonthlyPayment: 872.12, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000015", { Id: "00000000-0000-4000-8000-000000000015", Amount: 40000, AnnualRate: 0.06, TermMonths: 60, MonthlyPayment: 773.31, Status: "Accepted" }],
  ["00000000-0000-4000-8000-000000000016", { Id: "00000000-0000-4000-8000-000000000016", Amount: 42500, AnnualRate: 0.065, TermMonths: 12, MonthlyPayment: 3667.6, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000017", { Id: "00000000-0000-4000-8000-000000000017", Amount: 45000, AnnualRate: 0.03, TermMonths: 24, MonthlyPayment: 1934.15, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000018", { Id: "00000000-0000-4000-8000-000000000018", Amount: 47500, AnnualRate: 0.035, TermMonths: 36, MonthlyPayment: 1391.85, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000019", { Id: "00000000-0000-4000-8000-000000000019", Amount: 50000, AnnualRate: 0.04, TermMonths: 48, MonthlyPayment: 1128.95, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000020", { Id: "00000000-0000-4000-8000-000000000020", Amount: 52500, AnnualRate: 0.045, TermMonths: 60, MonthlyPayment: 978.76, Status: "Accepted" }],
  ["00000000-0000-4000-8000-000000000021", { Id: "00000000-0000-4000-8000-000000000021", Amount: 55000, AnnualRate: 0.05, TermMonths: 12, MonthlyPayment: 4708.41, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000022", { Id: "00000000-0000-4000-8000-000000000022", Amount: 57500, AnnualRate: 0.055, TermMonths: 24, MonthlyPayment: 2535.5, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000023", { Id: "00000000-0000-4000-8000-000000000023", Amount: 60000, AnnualRate: 0.06, TermMonths: 36, MonthlyPayment: 1825.32, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000024", { Id: "00000000-0000-4000-8000-000000000024", Amount: 62500, AnnualRate: 0.065, TermMonths: 48, MonthlyPayment: 1482.18, Status: "Open" }],
]);
const acceptances = new Map([
  ["00000000-0000-4000-8000-000000000005", "2026-11-30T15:00:00Z"],
  ["00000000-0000-4000-8000-000000000010", "2026-11-30T15:00:00Z"],
  ["00000000-0000-4000-8000-000000000015", "2026-11-30T15:00:00Z"],
  ["00000000-0000-4000-8000-000000000020", "2026-11-30T15:00:00Z"],
]);

export function allQuotes() {
  // Sorted by Id, so every request sees the same order. A page is only meaningful if the order is fixed.
  return [...quotes.values()].sort((a, b) => (a.Id < b.Id ? -1 : a.Id > b.Id ? 1 : 0));
}

export function findQuote(quoteId) {
  return quotes.get(quoteId) ?? null;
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

export function replaceQuote(quoteId, amount, annualRate, termMonths, payment) {
  const existing = quotes.get(quoteId);
  if (existing === undefined) return null;
  const updated = { ...existing, Amount: amount, AnnualRate: annualRate, TermMonths: termMonths, MonthlyPayment: payment };
  quotes.set(quoteId, updated);
  return updated;
}

export function removeQuote(quoteId) {
  acceptances.delete(quoteId);
  return quotes.delete(quoteId);
}

export function acceptQuote(quoteId, stamp) {
  quotes.set(quoteId, { ...quotes.get(quoteId), Status: "Accepted" });
  acceptances.set(quoteId, stamp);
}

export function acceptedAt(quoteId) {
  return acceptances.get(quoteId) ?? null;
}
```

~~~
