using System.Text.Json;
using LoanCalculator;
using Microsoft.AspNetCore.Mvc;

namespace LoanCalculator.Ch15.Mvc.Controllers;

// The loan quote endpoints. The quotes live in QuoteStore, so they last only as long as the server runs.
public sealed class QuotesController : ApiControllerBase
{
    // The terms a create body carries. The record's constructor matches the property names in the body.
    public sealed record CreateBody(string RequestId, decimal Amount, decimal AnnualRate, int TermMonths);

    // The answer for a quote. A named type lets Swashbuckle describe the 200 and 201 responses, so the example can attach to them.
    public sealed record QuoteAnswer(string? RequestId, bool Success, List<string> Errors, string Id, decimal Amount, decimal AnnualRate, int TermMonths, decimal MonthlyPayment, string Status, decimal TotalPaid);

    // Checks that each loan term is present and a number. A missing term, or one of the wrong type, adds its message.
    private static List<string> CheckTerms(JsonElement body)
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

    // POST /loan-quotes creates a quote. A bad body gets 415 or 400, and terms that break a loan rule get 422.
    [HttpPost("loan-quotes")]
    [ProducesResponseType(typeof(QuoteAnswer), 201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(415)]
    [ProducesResponseType(422)]
    public async Task<IActionResult> CreateQuote()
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
            return Rejected(400, null, errors);
        }
        errors.AddRange(CheckTerms(body.Value));
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        CreateBody loan = body.Value.Deserialize<CreateBody>()!;
        errors.AddRange(Validation.ValidateTerms(loan.Amount, loan.AnnualRate, loan.TermMonths));
        if (errors.Count > 0)
        {
            return Rejected(422, requestId, errors);
        }
        decimal payment = Payment.MonthlyPaymentFor(loan.Amount, loan.AnnualRate, loan.TermMonths);
        Quote quote = QuoteStore.Add(loan.Amount, loan.AnnualRate, loan.TermMonths, payment);
        Response.Headers["Location"] = $"/loan-quotes/{quote.Id}";
        return StatusCode(201, Answer(requestId, quote));
    }

    // GET /loan-quotes/{id} answers with the quote and its TotalPaid, or 404 when no quote has that Id.
    [HttpGet("loan-quotes/{id}")]
    [ProducesResponseType(typeof(QuoteAnswer), 200)]
    [ProducesResponseType(404)]
    public IActionResult GetQuote(string id)
    {
        Quote? quote = QuoteStore.Find(id);
        if (quote is null)
        {
            return Rejected(404, null, new List<string> { "No quote has that Id." });
        }
        return Ok(Answer(null, quote));
    }

    // The answer for a quote: the response base first, then the quote's own fields.
    private static QuoteAnswer Answer(string? requestId, Quote quote)
    {
        decimal totalPaid = Math.Round(quote.MonthlyPayment * quote.TermMonths, 2);
        return new QuoteAnswer(requestId, true, new List<string>(), quote.Id, quote.Amount, quote.AnnualRate, quote.TermMonths, quote.MonthlyPayment, quote.Status, totalPaid);
    }
}
