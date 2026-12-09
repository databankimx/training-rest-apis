using LoanCalculator;

namespace LoanCalculator.ReferenceServer;

// A quote as the API returns it. RequestId is present only when the request sent a request object.
public sealed record QuoteResponse : ResponseBase
{
    public required string Id { get; init; }
    public required decimal Amount { get; init; }
    public required decimal AnnualRate { get; init; }
    public required int TermMonths { get; init; }
    public required decimal MonthlyPayment { get; init; }
}

// The list of quotes. GET /loan-quotes has no request object, so it has no RequestId.
public sealed record QuoteListResponse : ResponseBase
{
    public required List<QuoteResponse> Quotes { get; init; }
}

// The payment schedule of one quote, as the specification's Payments array.
public sealed record ScheduleResponse : ResponseBase
{
    public required List<PaymentRow> Payments { get; init; }
}

public static class QuoteMapping
{
    public static QuoteResponse ToResponse(Quote quote, string? requestId) => new()
    {
        RequestId = requestId,
        Id = quote.Id,
        Amount = quote.Amount,
        AnnualRate = quote.AnnualRate,
        TermMonths = quote.TermMonths,
        MonthlyPayment = quote.MonthlyPayment,
    };
}
