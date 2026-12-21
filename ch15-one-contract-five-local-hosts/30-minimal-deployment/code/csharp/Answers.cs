using LoanCalculator;

namespace LoanCalculator.Ch15.Minimal;

// The answers every route shares. Each error answer is a response base with Success set to false.
public static class Answers
{
    public static IResult Rejected(int status, string? requestId, List<string> errors) =>
        Results.Json(new ResponseBase { RequestId = requestId, Success = false, Errors = errors }, statusCode: status);

    public static IResult UnsupportedType() =>
        Rejected(415, null, new List<string> { "The Content-Type must be application/json." });

    // The answer for a quote: the response base first, then the quote's own fields, with TotalPaid.
    public static object ForQuote(string? requestId, Quote quote)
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

    // The one answer both Test routes give: the same RequestId, back as a successful response.
    public static IResult Echo(string? requestId)
    {
        if (string.IsNullOrWhiteSpace(requestId))
        {
            return Rejected(400, null, new List<string> { "RequestId is required." });
        }
        return Results.Json(new ResponseBase { RequestId = requestId, Success = true });
    }
}
