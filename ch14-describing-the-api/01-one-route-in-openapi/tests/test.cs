// Automatic check for this step. The server must already be running on port 5000.
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace LoanCalculator.Ch14.Tests;

[TestFixture]
public class DescriptionTests
{
    private static readonly HttpClient Client = new() { BaseAddress = new Uri("http://localhost:5000") };
    private const string Seed = "7c9e6679-7425-40de-944b-e07fc1f90ae7";
    private const string Body = "{\"RequestId\":\"test\",\"Amount\":10000,\"AnnualRate\":0.06,\"TermMonths\":12}";

    private static async Task<(int Status, JsonElement Answer)> Send(HttpMethod method, string path, string? json = null)
    {
        var request = new HttpRequestMessage(method, path);
        if (json is not null)
        {
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }
        var response = await Client.SendAsync(request);
        string text = await response.Content.ReadAsStringAsync();
        JsonElement answer = default;
        if (text.Length > 0 && text.TrimStart().StartsWith("{"))
        {
            using var document = JsonDocument.Parse(text);
            answer = document.RootElement.Clone();
        }
        return ((int)response.StatusCode, answer);
    }

    private static string ReadOnePath(JsonElement document)
    {
        foreach (var property in document.GetProperty("paths").EnumerateObject())
        {
            if (Regex.IsMatch(property.Name, @"^/loan-quotes/\{[^}]+\}$"))
            {
                return property.Name;
            }
        }
        throw new InvalidOperationException("No read-one path in the description.");
    }

    [Test]
    public async Task DescriptionIsServed()
    {
        var (status, document) = await Send(HttpMethod.Get, "/openapi.json");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(document.GetProperty("openapi").GetString(), Does.StartWith("3."));
    }

    [Test]
    public async Task ReadOneDocumentsTheCodes()
    {
        var (_, document) = await Send(HttpMethod.Get, "/openapi.json");
        var responses = document.GetProperty("paths").GetProperty(ReadOnePath(document)).GetProperty("get").GetProperty("responses");
        Assert.That(responses.TryGetProperty("200", out _), Is.True);
        Assert.That(responses.TryGetProperty("404", out _), Is.True);
    }
}
