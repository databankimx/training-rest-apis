using System.Text.Json.Serialization;

namespace LoanCalculator;

// The request and response shapes. C# property names are PascalCase, which is also the JSON on the wire.
// A null RequestId or MonthlyPayment is left out of the JSON, which is how a GET response has no RequestId.
public record RequestBase
{
    public required string RequestId { get; init; }
}

public record LoanRequest : RequestBase
{
    public required decimal Amount { get; init; }
    public required decimal AnnualRate { get; init; }
    public required int TermMonths { get; init; }
}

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

public record PaymentResponse : ResponseBase
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public decimal? MonthlyPayment { get; init; }
}
