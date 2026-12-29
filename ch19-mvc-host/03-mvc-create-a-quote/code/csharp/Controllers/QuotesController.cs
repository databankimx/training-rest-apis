using System.Text.Json;
using LoanCalculator;
using Microsoft.AspNetCore.Mvc;

namespace LoanCalculator.Ch15.Mvc.Controllers;

// The loan quote endpoints. The quotes live in QuoteStore, so they last only as long as the server runs.
public sealed class QuotesController : ApiControllerBase
{
    // The terms a create body carries. The record's constructor matches the property names in the body.
    public sealed record CreateBody(string RequestId, decimal Amount, decimal AnnualRate, int TermMonths);

    // POST /loan-quotes creates a quote from the terms in the body, and answers 201 with the address of the new quote.
    [HttpPost("loan-quotes")]
    public async Task<IActionResult> CreateQuote()
    {
        CreateBody body = (await JsonSerializer.DeserializeAsync<CreateBody>(Request.Body))!;
        decimal payment = Payment.MonthlyPaymentFor(body.Amount, body.AnnualRate, body.TermMonths);
        Quote quote = QuoteStore.Add(body.Amount, body.AnnualRate, body.TermMonths, payment);
        Response.Headers["Location"] = $"/loan-quotes/{quote.Id}";
        return StatusCode(201, Answer(body.RequestId, quote));
    }

    // GET /loan-quotes/{id} answers with the quote and its TotalPaid, or 404 when no quote has that Id.
    [HttpGet("loan-quotes/{id}")]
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
    private static object Answer(string? requestId, Quote quote)
    {
        decimal totalPaid = Math.Round(quote.MonthlyPayment * quote.TermMonths, 2);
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
}
