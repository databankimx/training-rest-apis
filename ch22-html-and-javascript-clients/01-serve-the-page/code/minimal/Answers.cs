using LoanCalculator;

namespace LoanCalculator.Ch15.Minimal;

// The answers every route shares. Each error is built here, so its shape never changes.
public static class Answers
{
    public static IResult Rejected(int status, string? requestId, List<string> errors) =>
        Results.Json(new ResponseBase { RequestId = requestId, Success = false, Errors = errors }, statusCode: status);

    public static IResult UnsupportedType() =>
        Rejected(415, null, new List<string> { "The Content-Type must be application/json." });

    // The one answer both Test routes give: the same RequestId, back as a successful response.
    public static IResult Echo(string? requestId)
    {
        if (string.IsNullOrWhiteSpace(requestId))
        {
            return Rejected(400, null, new List<string> { "RequestId is required." });
        }
        return Results.Ok(new ResponseBase { RequestId = requestId, Success = true });
    }

    // The fields of a quote, with the RequestId first when there is one. Every quote route uses this shape.
    public static Dictionary<string, object?> QuoteBody(string? requestId, Quote quote)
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
}
