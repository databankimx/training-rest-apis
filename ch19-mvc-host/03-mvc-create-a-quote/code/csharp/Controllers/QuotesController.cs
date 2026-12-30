using System.Text.Json;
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
        string? requestId = null;
        if (Request.Query.TryGetValue("RequestId", out var values))
        {
            requestId = values.ToString();
            if (string.IsNullOrWhiteSpace(requestId))
            {
                return Rejected(400, null, new List<string> { "RequestId must be text that isn't blank." });
            }
        }
        Quote? quote = QuoteStore.Find(id);
        if (quote is null)
        {
            return Rejected(404, requestId, new List<string> { $"No quote has the Id {id}." });
        }
        return StatusCode(200, Answer(requestId, quote));
    }

    // Reads the body and the optional RequestId. Returns the error answer itself when something is wrong.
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

    [HttpPost("loan-quotes")]
    public async Task<IActionResult> CreateQuote()
    {
        var (body, requestId, error) = await ReadRequest();
        if (error is not null)
        {
            return error;
        }
        // Step 4 adds the checks. For now the terms are trusted once the body is a JSON object.
        JsonElement terms = body!.Value;
        decimal amount = terms.GetProperty("Amount").GetDecimal();
        decimal annualRate = terms.GetProperty("AnnualRate").GetDecimal();
        int termMonths = terms.GetProperty("TermMonths").GetInt32();
        // Work out the payment, then store the new quote. Its status starts as Open.
        decimal payment = Payment.MonthlyPaymentFor(amount, annualRate, termMonths);
        Quote quote = QuoteStore.Add(amount, annualRate, termMonths, payment);
        // Point the Location header at the new quote, then answer 201 Created.
        Response.Headers.Location = $"/loan-quotes/{quote.Id}";
        return StatusCode(201, Answer(requestId, quote));
    }
}
