using System.Text.Json.Serialization;

namespace LoanCalculator;

// The request and response shapes from Chapter 0, step 3. C# property names are PascalCase, which is also the JSON on the wire.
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
    // The order numbers keep the base fields first in the JSON, as the specification lists them. Derived fields come after.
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
