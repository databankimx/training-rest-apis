// Automatic check for this step. The server must already be running on port 5000.
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace LoanCalculator.Ch15.Mvc.Tests;

[TestFixture]
public class DescriptionTests
{
    private static readonly HttpClient Client = new() { BaseAddress = new Uri("http://localhost:5000") };
    private const string Seed = "7c9e6679-7425-40de-944b-e07fc1f90ae7";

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
        if (text.TrimStart().StartsWith("{"))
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
    public async Task DescriptionIsServedWithTheTitle()
    {
        var (status, document) = await Send(HttpMethod.Get, "/openapi.json");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(document.GetProperty("info").GetProperty("title").GetString(), Is.EqualTo("Loan Calculator"));
    }

    [Test]
    public async Task ReadOneAnswerHasAnExample()
    {
        var (_, document) = await Send(HttpMethod.Get, "/openapi.json");
        var media = document.GetProperty("paths").GetProperty(ReadOnePath(document)).GetProperty("get").GetProperty("responses").GetProperty("200").GetProperty("content").GetProperty("application/json");
        Assert.That(media.TryGetProperty("example", out _), Is.True);
    }

    [Test]
    public async Task CreateRouteHasARequestExample()
    {
        var (_, document) = await Send(HttpMethod.Get, "/openapi.json");
        var media = document.GetProperty("paths").GetProperty("/loan-quotes").GetProperty("post").GetProperty("requestBody").GetProperty("content").GetProperty("application/json");
        Assert.That(media.GetProperty("example").GetProperty("Amount").GetDecimal(), Is.EqualTo(10000m));
    }

    [Test]
    public async Task DocumentedReadOneCodesMatchTheRealAnswers()
    {
        var (_, document) = await Send(HttpMethod.Get, "/openapi.json");
        var responses = document.GetProperty("paths").GetProperty(ReadOnePath(document)).GetProperty("get").GetProperty("responses");
        Assert.That(responses.TryGetProperty("200", out _) && responses.TryGetProperty("404", out _), Is.True);
        var (found, _) = await Send(HttpMethod.Get, $"/loan-quotes/{Seed}");
        var (missing, _) = await Send(HttpMethod.Get, "/loan-quotes/00000000-0000-4000-8000-0000000000ff");
        Assert.That(found, Is.EqualTo(200));
        Assert.That(missing, Is.EqualTo(404));
    }

    [Test]
    public async Task CreateExampleGets201()
    {
        var (_, document) = await Send(HttpMethod.Get, "/openapi.json");
        var example = document.GetProperty("paths").GetProperty("/loan-quotes").GetProperty("post").GetProperty("requestBody").GetProperty("content").GetProperty("application/json").GetProperty("example");
        var (status, _) = await Send(HttpMethod.Post, "/loan-quotes", example.GetRawText());
        Assert.That(status, Is.EqualTo(201));
    }
}
