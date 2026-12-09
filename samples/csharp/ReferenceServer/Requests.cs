using System.Text.Json;
using LoanCalculator;
using Microsoft.AspNetCore.Http;

namespace LoanCalculator.ReferenceServer;

// The request checks from Chapter 6, in the order the chapter gives. Each check adds its messages to the errors list,
// so one response reports every problem.
public static class Requests
{
    public static bool IsJson(HttpRequest request) =>
        request.ContentType is not null
        && request.ContentType.StartsWith("application/json", StringComparison.OrdinalIgnoreCase);

    // Reads the body and parses it. Returns null when the body isn't a JSON object, and adds the reason to the errors.
    public static async Task<JsonElement?> ReadBodyAsync(HttpRequest request, List<string> errors)
    {
        using var reader = new StreamReader(request.Body, leaveOpen: true);
        string text = await reader.ReadToEndAsync();
        try
        {
            using var document = JsonDocument.Parse(text);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                errors.Add("The body must be a JSON object.");
                return null;
            }
            return document.RootElement.Clone();
        }
        catch (JsonException)
        {
            errors.Add("The body must be valid JSON.");
            return null;
        }
    }

    // RequestId must be a string that isn't empty or only spaces.
    public static string? ReadRequestId(JsonElement body, List<string> errors)
    {
        if (body.TryGetProperty("RequestId", out var element)
            && element.ValueKind == JsonValueKind.String
            && !string.IsNullOrWhiteSpace(element.GetString()))
        {
            return element.GetString();
        }
        errors.Add("RequestId is required.");
        return null;
    }

    // Reads the three loan terms. A term that is missing or has the wrong type is reported and returns null.
    // A term that is the right type but outside its limits is reported by the library's validation, and the terms are returned.
    public static LoanTerms? ReadTerms(JsonElement body, List<string> errors)
    {
        bool typesOk = true;
        if (!TryGetDecimal(body, "Amount", out decimal amount))
        {
            errors.Add("Amount must be a number.");
            typesOk = false;
        }
        if (!TryGetDecimal(body, "AnnualRate", out decimal annualRate))
        {
            errors.Add("AnnualRate must be a number.");
            typesOk = false;
        }
        if (!TryGetInt(body, "TermMonths", out int termMonths))
        {
            errors.Add("TermMonths must be a whole number.");
            typesOk = false;
        }
        if (!typesOk)
        {
            return null;
        }
        errors.AddRange(Validation.ValidateTerms(amount, annualRate, termMonths));
        return new LoanTerms(amount, annualRate, termMonths);
    }

    private static bool TryGetDecimal(JsonElement body, string name, out decimal value)
    {
        value = 0m;
        return body.TryGetProperty(name, out var element)
            && element.ValueKind == JsonValueKind.Number
            && element.TryGetDecimal(out value);
    }

    private static bool TryGetInt(JsonElement body, string name, out int value)
    {
        value = 0;
        return body.TryGetProperty(name, out var element)
            && element.ValueKind == JsonValueKind.Number
            && element.TryGetInt32(out value);
    }
}

// The loan terms read from a request, after the type checks have passed.
public sealed record LoanTerms(decimal Amount, decimal AnnualRate, int TermMonths);
