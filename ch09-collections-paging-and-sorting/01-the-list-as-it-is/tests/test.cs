using System.Text;
using System.Text.Json;
using NUnit.Framework;

namespace LoanCalculator.Ch07.Tests;

[TestFixture]
public class QuoteTests
{
    private static readonly HttpClient Client = new() { BaseAddress = new Uri("http://localhost:5000") };

    private static async Task<(int Status, string? Location, JsonElement Body)> Send(HttpMethod method, string path, string? json = null)
    {
        var request = new HttpRequestMessage(method, path);
        if (json is not null)
        {
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }
        var response = await Client.SendAsync(request);
        string text = await response.Content.ReadAsStringAsync();
        JsonElement body = text.Length == 0 ? default : JsonDocument.Parse(text).RootElement.Clone();
        return ((int)response.StatusCode, response.Headers.Location?.ToString(), body);
    }

    private static async Task<string> CreateQuote()
    {
        var (status, _, body) = await Send(HttpMethod.Post, "/loan-quotes", """{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":12}""");
        Assert.That(status, Is.EqualTo(201));
        return body.GetProperty("Id").GetString()!;
    }

    [Test]
    public async Task The_list_answers_with_an_array_of_quotes()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(body.GetProperty("Quotes").ValueKind, Is.EqualTo(JsonValueKind.Array));
    }

    [Test]
    public async Task A_new_quote_appears_in_the_list()
    {
        var id = await CreateQuote();
        var (_, _, body) = await Send(HttpMethod.Get, "/loan-quotes");
        var listed = body.GetProperty("Quotes").EnumerateArray().Select(q => q.GetProperty("Id").GetString());
        Assert.That(listed, Does.Contain(id));
    }

    [Test]
    public async Task The_list_returns_every_quote_in_one_answer()
    {
        var ids = new List<string>();
        for (int i = 0; i < 25; i++)
        {
            ids.Add(await CreateQuote());
        }
        var (_, _, body) = await Send(HttpMethod.Get, "/loan-quotes");
        var listed = body.GetProperty("Quotes").EnumerateArray().Select(q => q.GetProperty("Id").GetString()).ToHashSet();
        foreach (var id in ids)
        {
            Assert.That(listed, Does.Contain(id));
        }
    }
}
