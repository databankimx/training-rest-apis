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
