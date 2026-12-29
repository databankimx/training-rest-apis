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

    // Every field a quote shows. TotalPaid is the monthly payment times the number of months.
    private static Dictionary<string, object?> QuoteValues(Quote quote, string version) => new()
    {
        ["Id"] = quote.Id,
        ["Amount"] = quote.Amount,
        ["AnnualRate"] = quote.AnnualRate,
        ["TermMonths"] = quote.TermMonths,
        [version == "2" ? "PaymentAmount" : "MonthlyPayment"] = quote.MonthlyPayment,
        ["Status"] = quote.Status,
        ["TotalPaid"] = Math.Round(quote.MonthlyPayment * quote.TermMonths, 2),
    };

    // The answer for a quote: RequestId first, but only when the request sent one. Then the quote's own fields.
    private static Dictionary<string, object?> Answer(string? requestId, Quote quote, string version)
    {
        var answer = new Dictionary<string, object?>();
        if (requestId is not null)
        {
            answer["RequestId"] = requestId;
        }
        answer["Success"] = true;
        answer["Errors"] = new List<string>();
        foreach (var pair in QuoteValues(quote, version))
        {
            answer[pair.Key] = pair.Value;
        }
        return answer;
    }

    // POST /loan-quotes checks the body and the terms, works out the payment, and stores the quote.
        // POST /loan-quotes creates a quote and answers 201 Created.
    // Saved answers, by Idempotency-Key. A retry with a key that was used before gets the saved answer back.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, SavedAnswer> SavedAnswers = new();
    // How many creates one client may make in each 60-second window. The CREATE_LIMIT environment variable sets it.
    private static readonly int CreateLimit = int.TryParse(Environment.GetEnvironmentVariable("CREATE_LIMIT"), out var limit) ? limit : 20;
    private static readonly TimeSpan CreateWindow = TimeSpan.FromSeconds(60);
    // Each client's count and the start of its window. A client is named by its X-Client-Id header, or "anonymous".
    private static readonly Dictionary<string, (int Count, DateTime Started)> CreateCounts = new();
    private static readonly object CreateLock = new();
    private sealed record SavedAnswer(int Status, string Location, object Body, string Fingerprint);
    // An accept's answer is saved under a key that also names the quote, so a key can't replay another quote's accept.
    private static string AcceptKey(string quoteId, string key) => $"acceptance {quoteId} {key}";

    [HttpPost("loan-quotes")]
    [HttpPost("v1/loan-quotes")]
    [HttpPost("v2/loan-quotes")]
    [ProducesResponseType(201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(415)]
    [ProducesResponseType(422)]
    [ProducesResponseType(429)]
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
        // The Idempotency-Key is read after the body is checked, so an invalid request is never saved.
        // The fingerprint stands for the request: the amount, the rate, and the term. Two requests with the same values match.
        string fingerprint = $"{loan.Amount:F2}|{loan.AnnualRate:F4}|{loan.TermMonths}";
        bool hasKey = Request.Headers.ContainsKey("Idempotency-Key");
        string key = Request.Headers["Idempotency-Key"].ToString();
        if (hasKey)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return Rejected(400, requestId, new List<string> { "Idempotency-Key must be text that isn't blank." });
            }
            // This key was used before, so send back the saved answer. Nothing new is created.
            if (SavedAnswers.TryGetValue(key, out var saved))
            {
                // The same key with a different request is a mistake, so refuse it. Nothing is replayed or created.
                if (saved.Fingerprint != fingerprint)
                {
                    return Rejected(422, requestId, new List<string> { "This Idempotency-Key was already used for a different request." });
                }
                Response.Headers.Location = saved.Location;
                return StatusCode(saved.Status, saved.Body);
            }
        }
        // Count this create against the client's window. A full window answers 429 with Retry-After and creates nothing.
        string client = Request.Headers.TryGetValue("X-Client-Id", out var clientId) && !string.IsNullOrWhiteSpace(clientId) ? clientId.ToString() : "anonymous";
        int waitSeconds = 0;
        bool full = false;
        lock (CreateLock)
        {
            DateTime now = DateTime.UtcNow;
            var (count, started) = CreateCounts.TryGetValue(client, out var state) ? state : (0, now);
            if (now - started >= CreateWindow)
            {
                count = 0;
                started = now;
            }
            if (count >= CreateLimit)
            {
                full = true;
                waitSeconds = (int)Math.Ceiling((started + CreateWindow - now).TotalSeconds);
            }
            else
            {
                CreateCounts[client] = (count + 1, started);
            }
        }
        if (full)
        {
            Response.Headers["Retry-After"] = waitSeconds.ToString();
            return Rejected(429, requestId, new List<string> { "Too many quotes were created in a short time. Wait, then try again." });
        }
        // Work out the payment, then store the new quote. Its status starts as Open.
        decimal payment = Payment.MonthlyPaymentFor(loan.Amount, loan.AnnualRate, loan.TermMonths);
        Quote quote = QuoteStore.Add(loan.Amount, loan.AnnualRate, loan.TermMonths, payment);
        // Point the Location header at the new quote. Save the answer under the key, if there is one, then answer 201 Created.
        string location = $"/loan-quotes/{quote.Id}";
        var created = Answer(requestId, quote, ApiVersion);
        if (hasKey)
        {
            SavedAnswers[key] = new SavedAnswer(201, location, created, fingerprint);
        }
        Response.Headers.Location = location;
        return StatusCode(201, created);
    }

    // The fields a list can be sorted by. The names are the same as the quote's fields.
    private static readonly string[] SortFields = { "Id", "Amount", "AnnualRate", "TermMonths", "MonthlyPayment" };
    private const string SortMessage = "sort must be Id, Amount, AnnualRate, TermMonths, or MonthlyPayment, with an optional leading -.";
    private static readonly string[] ListQueryNames = { "sort", "page", "pageSize", "after", "Status", "TermMonths", "AmountMin", "AmountMax", "fields", "RequestId" };
    private static readonly string[] QuoteFields = { "Id", "Amount", "AnnualRate", "TermMonths", "MonthlyPayment", "Status", "TotalPaid" };
    // The field names a version shows. Version 2 calls MonthlyPayment PaymentAmount.
    private static string[] FieldNames(string version) => QuoteFields.Select(name => name == "MonthlyPayment" && version == "2" ? "PaymentAmount" : name).ToArray();
    private const string FieldsBlankMessage = "fields must name at least one field.";
    private const string StatusMessage = "Status must be Open or Accepted.";
    private const string TermMessage = "TermMonths must be a whole number.";
    private const string AmountMinMessage = "AmountMin must be a number.";
    private const string AmountMaxMessage = "AmountMax must be a number.";
    private const string RangeMessage = "AmountMin can't be more than AmountMax.";

    // The fields to show for one quote. With no fields asked for (null), the whole quote shows.
    private static object PickFields(Quote quote, List<string>? names, string version)
    {
        var values = QuoteValues(quote, version);
        if (names is null)
        {
            return values;
        }
        var shown = new Dictionary<string, object?>();
        foreach (var fieldName in names)
        {
            shown[fieldName] = values[fieldName];
        }
        return shown;
    }

    // Build the address of the next page. It keeps every query value the caller sent, except the paging values, which change.
    private string NextAddress(params (string Name, string Value)[] changes)
    {
        var parts = new List<string>();
        foreach (var pair in Request.Query)
        {
            if (pair.Key is "page" or "after" or "pageSize")
            {
                continue;
            }
            parts.Add($"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(pair.Value.ToString())}");
        }
        foreach (var (name, value) in changes)
        {
            parts.Add($"{Uri.EscapeDataString(name)}={Uri.EscapeDataString(value)}");
        }
        return "/loan-quotes?" + string.Join("&", parts);
    }
    private const string PageMessage = "page must be a whole number of 1 or more.";
    private const string PageSizeMessage = "pageSize must be a whole number from 1 to 100.";
    private const string AfterBlankMessage = "after must be the Id of a quote, not blank.";
    private const string AfterPageMessage = "after can't be used with page. Send only the Next address to move through the list.";
    private const string AfterSortMessage = "after works only in Id order. Leave out sort, or use sort=Id.";

    // GET /loan-quotes lists the quotes. sort orders them, and ties keep the Id order.
    // The list's own ETag is a fingerprint of the whole answer. A matching If-None-Match gets 304 with no body.
    private IActionResult CachedAnswer(Dictionary<string, object?> payload)
    {
        string text = System.Text.Json.JsonSerializer.Serialize(payload);
        string hash = System.Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text)));
        string tag = "\"" + hash[..16].ToLowerInvariant() + "\"";
        Response.Headers["Cache-Control"] = "max-age=60";
        Response.Headers["ETag"] = tag;
        if (Request.Headers["If-None-Match"].ToString() == tag)
        {
            return StatusCode(304);
        }
        return StatusCode(200, payload);
    }

    [HttpGet("loan-quotes")]
    [HttpGet("v1/loan-quotes")]
    [HttpGet("v2/loan-quotes")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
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
        // Each query name must be one the list takes. A name it doesn't know is refused, so a typo can't pass silently.
        foreach (var name in Request.Query.Keys)
        {
            if (!ListQueryNames.Contains(name))
            {
                return Rejected(400, requestId, new List<string> { $"{name} is not a query name the list takes." });
            }
        }
        // fields picks which fields each quote shows. Id always comes first, even when the caller leaves it out.
        List<string>? wanted = null;
        if (Request.Query.TryGetValue("fields", out var fieldsValues))
        {
            string fieldsText = fieldsValues.ToString();
            if (string.IsNullOrWhiteSpace(fieldsText))
            {
                return Rejected(400, requestId, new List<string> { FieldsBlankMessage });
            }
            wanted = new List<string> { "Id" };
            foreach (var fieldName in fieldsText.Split(','))
            {
                if (!FieldNames(ApiVersion).Contains(fieldName))
                {
                    return Rejected(400, requestId, new List<string> { $"{fieldName} is not a field a quote has." });
                }
                if (!wanted.Contains(fieldName))
                {
                    wanted.Add(fieldName);
                }
            }
        }
        // Filters keep only the quotes that match. They run before sorting and paging, so TotalCount counts matches only.
        IEnumerable<Quote> matching = QuoteStore.All();
        if (Request.Query.TryGetValue("Status", out var statusValues))
        {
            string status = statusValues.ToString();
            if (status != "Open" && status != "Accepted")
            {
                return Rejected(400, requestId, new List<string> { StatusMessage });
            }
            matching = matching.Where(q => q.Status == status);
        }
        if (Request.Query.TryGetValue("TermMonths", out var termValues))
        {
            if (!int.TryParse(termValues.ToString(), NumberStyles.None, CultureInfo.InvariantCulture, out int term))
            {
                return Rejected(400, requestId, new List<string> { TermMessage });
            }
            matching = matching.Where(q => q.TermMonths == term);
        }
        // AmountMin and AmountMax keep the quotes between two amounts, both included. Either one can be left out.
        decimal? minimum = null;
        decimal? maximum = null;
        if (Request.Query.TryGetValue("AmountMin", out var minValues))
        {
            if (!decimal.TryParse(minValues.ToString(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal min))
            {
                return Rejected(400, requestId, new List<string> { AmountMinMessage });
            }
            minimum = min;
        }
        if (Request.Query.TryGetValue("AmountMax", out var maxValues))
        {
            if (!decimal.TryParse(maxValues.ToString(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal max))
            {
                return Rejected(400, requestId, new List<string> { AmountMaxMessage });
            }
            maximum = max;
        }
        if (minimum is not null && maximum is not null && minimum > maximum)
        {
            return Rejected(400, requestId, new List<string> { RangeMessage });
        }
        if (minimum is not null)
        {
            matching = matching.Where(q => q.Amount >= minimum.Value);
        }
        if (maximum is not null)
        {
            matching = matching.Where(q => q.Amount <= maximum.Value);
        }
        var byId = matching.OrderBy(q => q.Id, StringComparer.Ordinal);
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
                cursorNext = NextAddress(("after", cursorItems[^1].Id), ("pageSize", pageSize.ToString()));
            }
            answer["Quotes"] = cursorItems.Select(q => PickFields(q, wanted, ApiVersion)).ToList();
            answer["Page"] = null;
            answer["PageSize"] = pageSize;
            answer["TotalCount"] = all.Count;
            answer["Next"] = cursorNext;
            return CachedAnswer(answer);
        }
        long skip = (long)(page - 1) * pageSize;
        var items = skip >= all.Count ? new List<Quote>() : all.Skip((int)skip).Take(pageSize).ToList();
        // Next is the address of the page after this one, or null on the last page. It keeps the sort and the page size.
        string? next = null;
        if (skip + pageSize < all.Count)
        {
            next = NextAddress(("page", (page + 1).ToString()), ("pageSize", pageSize.ToString()));
        }
        answer["Quotes"] = items.Select(q => PickFields(q, wanted, ApiVersion)).ToList();
        answer["Next"] = next;
        answer["Page"] = page;
        answer["PageSize"] = pageSize;
        answer["TotalCount"] = all.Count;
        return CachedAnswer(answer);
    }

    // GET /loan-quotes/{id} answers with one quote. RequestId comes from the query string, as on the list route.
        // GET /loan-quotes/{id} answers with one quote, or 404 when the store doesn't hold it.
    // The ETag is a fingerprint of the quote's fields. It changes when any field changes.
    private static string QuoteEtag(Quote quote, string version)
    {
        var culture = System.Globalization.CultureInfo.InvariantCulture;
        // Version 1 tags are unchanged. Other versions prefix the text, so each version has its own tags.
        string prefix = version == "1" ? "" : $"v{version}|";
        string text = prefix + string.Join("|", quote.Id, quote.Amount.ToString("F2", culture), quote.AnnualRate.ToString("F4", culture), quote.TermMonths.ToString(culture), quote.MonthlyPayment.ToString("F2", culture), quote.Status);
        string hash = System.Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text)));
        return "\"" + hash[..16].ToLowerInvariant() + "\"";
    }

    [HttpGet("loan-quotes/{id}")]
    [HttpGet("v1/loan-quotes/{id}")]
    [HttpGet("v2/loan-quotes/{id}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(304)]
    [ProducesResponseType(404)]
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
        // The header tells the client how long it may keep this copy. Then answer 200 OK with the quote.
        Response.Headers["Cache-Control"] = "max-age=60";
        string tag = QuoteEtag(quote, ApiVersion);
        Response.Headers["ETag"] = tag;
        // If the client's copy has this ETag, nothing has changed. Answer 304 with no body.
        if (Request.Headers["If-None-Match"].ToString() == tag)
        {
            return StatusCode(304);
        }
        return StatusCode(200, Answer(requestId, quote, ApiVersion));
    }

    // PUT /loan-quotes/{id} replaces the terms of an open quote. The payment is worked out again.
        // PUT /loan-quotes/{id} replaces the terms of an open quote. The payment is worked out again.
    [HttpPut("loan-quotes/{id}")]
    [HttpPut("v1/loan-quotes/{id}")]
    [HttpPut("v2/loan-quotes/{id}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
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
        return StatusCode(200, Answer(requestId, changed, ApiVersion));
    }

    // PATCH changes only the terms it names. The terms it leaves out keep their current values.
    [HttpPatch("loan-quotes/{id}")]
    [HttpPatch("v1/loan-quotes/{id}")]
    [HttpPatch("v2/loan-quotes/{id}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> ChangeQuoteFields(string id)
    {
        var (body, requestId, error) = await ReadRequest();
        if (error is not null)
        {
            return error;
        }
        Quote? existing = QuoteStore.Find(id);
        if (existing is null)
        {
            return Rejected(404, requestId, new List<string> { $"No quote has the Id {id}." });
        }
        if (existing.Status == "Accepted")
        {
            return Rejected(409, requestId, new List<string> { "An accepted quote can't be changed." });
        }
        var errors = CheckTerms(body!.Value, allRequired: false);
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        // Use the new value for each term that was sent, and the stored value for the rest.
        decimal amount = body.Value.TryGetProperty("Amount", out var amountValue) ? amountValue.GetDecimal() : existing.Amount;
        decimal annualRate = body.Value.TryGetProperty("AnnualRate", out var rateValue) ? rateValue.GetDecimal() : existing.AnnualRate;
        int termMonths = body.Value.TryGetProperty("TermMonths", out var termValue) ? termValue.GetInt32() : existing.TermMonths;
        errors.AddRange(Validation.ValidateTerms(amount, annualRate, termMonths));
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        decimal payment = Payment.MonthlyPaymentFor(amount, annualRate, termMonths);
        Quote changed = QuoteStore.Replace(id, amount, annualRate, termMonths, payment);
        return StatusCode(200, Answer(requestId, changed, ApiVersion));
    }

    // DELETE /loan-quotes/{id} removes a quote. A successful delete has no body, so RequestId comes back in a header.
        // DELETE /loan-quotes/{id} removes a quote. A successful delete has no body, so RequestId comes back in a header.
    [HttpDelete("loan-quotes/{id}")]
    [HttpDelete("v1/loan-quotes/{id}")]
    [HttpDelete("v2/loan-quotes/{id}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(404)]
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
    [HttpPost("v1/loan-quotes/{id}/acceptance")]
    [HttpPost("v2/loan-quotes/{id}/acceptance")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    [ProducesResponseType(412)]
    [ProducesResponseType(415)]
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
        // An Idempotency-Key that was used for this accept before gets the saved answer back. This runs before the checks below, so a retry never fails them.
        bool hasKey = Request.Headers.ContainsKey("Idempotency-Key");
        string key = Request.Headers["Idempotency-Key"].ToString();
        if (hasKey)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return Rejected(400, requestId, new List<string> { "Idempotency-Key must be text that isn't blank." });
            }
            if (SavedAnswers.TryGetValue(AcceptKey(id, key), out var saved))
            {
                Response.Headers["Cache-Control"] = "no-cache";
                return StatusCode(saved.Status, saved.Body);
            }
        }
        // The quote must exist.
        Quote? quote = QuoteStore.Find(id);
        if (quote is null)
        {
            return Rejected(404, requestId, new List<string> { $"No quote has the Id {id}." });
        }
        // If the client sent If-Match, it must hold the quote's current ETag. A changed quote answers 412 and accepts nothing.
        string ifMatch = Request.Headers["If-Match"].ToString();
        if (ifMatch != "" && ifMatch != QuoteEtag(quote, ApiVersion))
        {
            return Rejected(412, requestId, new List<string> { "The quote has changed since you last read it." });
        }
        // A quote can only be accepted once.
        if (quote.Status == "Accepted")
        {
            return Rejected(409, requestId, new List<string> { "This quote has already been accepted." });
        }
        // An accept changes the quote, so its answer must not be reused from a cache.
        Response.Headers["Cache-Control"] = "no-cache";
        // Accept the quote, and answer 200 OK with the accepted quote.
        var accepted = Answer(requestId, QuoteStore.Accept(id), ApiVersion);
        if (hasKey)
        {
            SavedAnswers[AcceptKey(id, key)] = new SavedAnswer(200, string.Empty, accepted, string.Empty);
        }
        return StatusCode(200, accepted);
    }

    // GET /loan-quotes/{id}/acceptance answers with the accept time. A quote that was never accepted has no acceptance to read, so it answers 404.
    [HttpGet("loan-quotes/{id}/acceptance")]
    [HttpGet("v1/loan-quotes/{id}/acceptance")]
    [HttpGet("v2/loan-quotes/{id}/acceptance")]
    [ProducesResponseType(200)]
    [ProducesResponseType(404)]
    public IActionResult GetAcceptance(string id)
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
        if (QuoteStore.Find(id) is null || !QuoteStore.AcceptedAt.TryGetValue(id, out var stamp))
        {
            return Rejected(404, requestId, new List<string> { "No quote has been accepted with that Id." });
        }
        var answer = new Dictionary<string, object?>();
        if (requestId is not null)
        {
            answer["RequestId"] = requestId;
        }
        answer["Success"] = true;
        answer["Errors"] = new List<string>();
        answer["QuoteId"] = id;
        answer["AcceptedAt"] = stamp;
        return StatusCode(200, answer);
    }
}
