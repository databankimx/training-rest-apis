using System.Text.Json;

namespace LoanCalculator.Ch15.Minimal;

// Checks that the body's terms are present and are numbers. A missing term, or one of the wrong type, adds its message.
public static class Checks
{
    public static List<string> CheckTerms(JsonElement body)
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
}
