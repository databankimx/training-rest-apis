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
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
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

    // Checks that each term is present and is a number. A missing term, or one of the wrong type, adds its message.
    private static List<string> CheckTerms(JsonElement body)
    {
        var errors = new List<string>();
        foreach (string name in new[] { "Amount", "AnnualRate", "TermMonths" })
        {
            if (!body.TryGetProperty(name, out var value))
            {
                errors.Add($"{name} is required.");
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
    [ProducesResponseType(201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(415)]
    public async Task<IActionResult> CreateQuote()
    {
        var (body, requestId, error) = await ReadRequest();
        if (error is not null)
        {
            return error;
        }
        // Check that each term is present and is a number. Then check the rules, but only when the shapes are right.
        var errors = CheckTerms(body!.Value);
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        JsonElement terms = body.Value;
        decimal amount = terms.GetProperty("Amount").GetDecimal();
        decimal annualRate = terms.GetProperty("AnnualRate").GetDecimal();
        int termMonths = terms.GetProperty("TermMonths").GetInt32();
        errors = Validation.ValidateTerms(amount, annualRate, termMonths);
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        decimal payment = Payment.MonthlyPaymentFor(amount, annualRate, termMonths);
        Quote quote = QuoteStore.Add(amount, annualRate, termMonths, payment);
        Response.Headers.Location = $"/loan-quotes/{quote.Id}";
        return StatusCode(201, Answer(requestId, quote));
    }
}
