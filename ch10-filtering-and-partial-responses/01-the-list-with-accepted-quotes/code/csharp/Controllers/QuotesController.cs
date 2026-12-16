using System.Globalization;
using System.Text.Json;
using LoanCalculator;
using Microsoft.AspNetCore.Mvc;

namespace LoanCalculator.Ch01.ReferenceServer.Controllers;

// The loan quote endpoints. The quotes live in QuoteStore, so they last only as long as the server runs.
public sealed class QuotesController : ApiControllerBase
{
    // The answer for a quote: the response base first, then the quote's own fields.
    private static object Answer(string? requestId, Quote quote) => new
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
    };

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

    private const int DefaultPageSize = 10;
    private const int MaxPageSize = 100;

    // Reads a positive whole number from the query string. An empty value means the default.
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

    [HttpGet("loan-quotes")]
    public IActionResult ListQuotes([FromQuery] string? page, [FromQuery] string? pageSize, [FromQuery] string? after, [FromQuery] string? sort)
    {
        var (size, sizeErrors) = ParsePositive(pageSize, "pageSize", DefaultPageSize, MaxPageSize);
        var quotes = SortQuotes(QuoteStore.All(), sort);
        if (quotes is null)
        {
            sizeErrors.Add(SortMessage);
        }
        if (sizeErrors.Count > 0)
        {
            return Rejected(400, null, sizeErrors);
        }
        var sorted = quotes!;
        if (after is not null)
        {
            if (page is not null)
            {
                return Rejected(400, null, new List<string> { "Send either page or after, not both." });
            }
            int start = 0;
            if (after.Length > 0)
            {
                int index = sorted.Select(quote => quote.Id).ToList().IndexOf(after);
                if (index < 0)
                {
                    return Rejected(400, null, new List<string> { "after must be the Id of a quote on the list." });
                }
                start = index + 1;
            }
            var found = sorted.Skip(start).Take(size).ToList();
            string? nextCursor = start + size < sorted.Count && found.Count > 0 ? found[^1].Id : null;
            return StatusCode(200, new { RequestId = (string?)null, Success = true, Errors = new List<string>(), Quotes = found, PageSize = size, TotalCount = sorted.Count, NextCursor = nextCursor });
        }
        var (pageNumber, pageErrors) = ParsePositive(page, "page", 1);
        if (pageErrors.Count > 0)
        {
            return Rejected(400, null, pageErrors);
        }
        int lastPage = Math.Max(1, (sorted.Count + size - 1) / size);
        string? next = pageNumber < lastPage ? $"/loan-quotes?page={pageNumber + 1}&pageSize={size}" : null;
        if (next is not null)
        {
            Response.Headers.Append("Link", $"<{next}>; rel=\"next\"");
        }
        var items = sorted.Skip((pageNumber - 1) * size).Take(size).ToList();
        return StatusCode(200, new { RequestId = (string?)null, Success = true, Errors = new List<string>(), Quotes = items, Page = pageNumber, PageSize = size, TotalCount = sorted.Count, Next = next });
    }

    [HttpPost("loan-quotes")]
    public async Task<IActionResult> CreateQuote()
    {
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
        decimal payment = Payment.MonthlyPaymentFor(loan.Amount, loan.AnnualRate, loan.TermMonths);
        Quote quote = QuoteStore.Add(loan.Amount, loan.AnnualRate, loan.TermMonths, payment);
        Response.Headers.Location = $"/loan-quotes/{quote.Id}";
        return StatusCode(201, Answer(requestId, quote));
    }

    [HttpGet("loan-quotes/{id}")]
    public IActionResult GetQuote(string id)
    {
        Quote? quote = QuoteStore.Find(id);
        if (quote is null)
        {
            return Rejected(404, null, new List<string> { "No quote has that Id." });
        }
        return StatusCode(200, Answer(null, quote));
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
        return StatusCode(200, Answer(requestId, updated));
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
        if (QuoteStore.Find(id) is null)
        {
            return Rejected(404, requestId, new List<string> { "No quote has that Id." });
        }
        if (QuoteStore.AcceptedAt(id) is not null)
        {
            return Rejected(409, requestId, new List<string> { "The quote has already been accepted." });
        }
        string stamp = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        QuoteStore.Accept(id, stamp);
        Response.Headers.Location = $"/loan-quotes/{id}/acceptance";
        return StatusCode(201, new { RequestId = requestId, Success = true, Errors = new List<string>(), QuoteId = id, AcceptedAt = stamp });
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
