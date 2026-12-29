using LoanCalculator;
using Microsoft.AspNetCore.Mvc;

namespace LoanCalculator.Ch15.Mvc.Controllers;

// The loan quote routes. The quotes live in the store, so they last only as long as the server runs.
public sealed class QuotesController : ApiControllerBase
{
    // The answer every quote route sends: the RequestId when there is one, then Success and Errors, then the quote's fields.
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
        // TotalPaid is the monthly payment times the number of months, rounded to the cent.
        answer["TotalPaid"] = Math.Round(quote.MonthlyPayment * quote.TermMonths, 2);
        return answer;
    }

    [HttpGet("loan-quotes/{id}")]
    public IActionResult GetQuote(string id)
    {
        // A GET has no body, so the RequestId comes from the query string. It's optional, but a blank one is refused.
        string? requestId = null;
        if (Request.Query.TryGetValue("RequestId", out var values))
        {
            requestId = values.ToString();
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
        return StatusCode(200, Answer(requestId, quote));
    }
}
