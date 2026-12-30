using System.Text.Json.Serialization;

namespace LoanCalculator;

/// <summary>
/// The base class for all request types, containing common properties such as RequestId.
/// </summary>
public record RequestBase
{
    // Optional: the calculation endpoint accepts a request without a RequestId. The Test endpoint requires one and checks it itself.
    public string? RequestId { get; init; }
}

/// <summary>
/// Represents a loan request with the amount, annual interest rate, and term in months.
/// </summary>
public record LoanRequest : RequestBase
{
    public required decimal Amount { get; init; }
    public required decimal AnnualRate { get; init; }
    public required int TermMonths { get; init; }
}

/// <summary>
/// The base class for all response types, containing common properties such as RequestId, Success, and Errors.
/// </summary>
public record ResponseBase
{
    // The base fields come first in the JSON, and derived fields come after.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyOrder(-3)]
    public string? RequestId { get; init; }

    [JsonPropertyOrder(-2)]
    public bool Success { get; init; } = true;

    [JsonPropertyOrder(-1)]
    public List<string> Errors { get; init; } = new();
}

/// <summary>
/// Represents the response for a loan payment calculation, including the monthly payment amount.
/// </summary>
public record PaymentResponse : ResponseBase
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public decimal? MonthlyPayment { get; init; }
}
