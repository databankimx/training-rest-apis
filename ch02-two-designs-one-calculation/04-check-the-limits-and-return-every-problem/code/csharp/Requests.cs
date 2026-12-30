using System.Text.Json;
using Microsoft.AspNetCore.Http;

namespace LoanCalculator.Ch01.ReferenceServer;

// Checks on the request body. Each check adds its message to the errors list.
public static class Requests
{
    // Checks the Content-Type header. Returns true only when the media type is application/json.
    // Parameters such as charset=utf-8 are allowed, and capital letters don't matter.
    public static bool IsJson(HttpRequest request)
    {
        string? mediaType = request.ContentType?.Split(';')[0].Trim();
        return string.Equals(mediaType, "application/json", StringComparison.OrdinalIgnoreCase);
    }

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

    // The one rule for RequestId: it can't be blank. The body and the URL both use it.
    public static bool IsValidRequestId(string? value) => !string.IsNullOrWhiteSpace(value);

    // Checks that RequestId is present, is a string, and isn't blank. Returns null and adds the message when it fails.
    public static string? ReadRequestId(JsonElement body, List<string> errors)
    {
        if (body.TryGetProperty("RequestId", out var element)
            && element.ValueKind == JsonValueKind.String
            && IsValidRequestId(element.GetString()))
        {
            return element.GetString();
        }
        errors.Add("RequestId is required.");
        return null;
    }

    // Reads RequestId when the request sends one. It's optional, so a missing one is not an error.
    // A RequestId that is sent must be text that isn't blank. Returns null when there is none, or when it fails.
    public static string? ReadOptionalRequestId(JsonElement body, List<string> errors)
    {
        if (!body.TryGetProperty("RequestId", out var element))
        {
            return null;
        }
        if (element.ValueKind == JsonValueKind.String && IsValidRequestId(element.GetString()))
        {
            return element.GetString();
        }
        errors.Add("RequestId must be text that isn't blank.");
        return null;
    }
}
