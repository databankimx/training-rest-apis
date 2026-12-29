using LoanCalculator;
using Microsoft.AspNetCore.Mvc;

namespace LoanCalculator.Ch15.Mvc.Controllers;

// The loan quote endpoints. The quotes live in QuoteStore, so they last only as long as the server runs.
public sealed class QuotesController : ApiControllerBase
{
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
