using System.Text;
using System.Text.Json;
using NUnit.Framework;

namespace LoanCalculator.Ch07.Tests;

[TestFixture]
public class QuoteTests
{
    private static readonly HttpClient Client = new() { BaseAddress = new Uri("http://localhost:5000") };
    private const string CursorStart = "00000000-0000-0000-0000-000000000000";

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

    // Walk the whole list with the cursor, so the check doesn't depend on how many quotes exist.
    private static async Task<List<JsonElement>> AllQuotes()
    {
        var quotes = new List<JsonElement>();
        string? path = $"/loan-quotes?after={CursorStart}&pageSize=100";
        while (path is not null)
        {
            var (_, _, body) = await Send(HttpMethod.Get, path);
            quotes.AddRange(body.GetProperty("Quotes").EnumerateArray());
            path = body.GetProperty("Next").ValueKind == JsonValueKind.Null ? null : body.GetProperty("Next").GetString();
        }
        return quotes;
    }

    [Test]
    public async Task The_list_answers_with_an_array_of_quotes()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(body.GetProperty("Quotes").ValueKind, Is.EqualTo(JsonValueKind.Array));
    }

    [Test]
    public async Task The_list_holds_the_accepted_quotes()
    {
        var accepted = (await AllQuotes()).Count(q => q.GetProperty("Status").GetString() == "Accepted");
        Assert.That(accepted, Is.GreaterThanOrEqualTo(5));
    }

    [Test]
    public async Task An_accepted_quote_shows_Accepted_in_the_list()
    {
        string id = await CreateQuote();
        var (acceptStatus, _, _) = await Send(HttpMethod.Post, $"/loan-quotes/{id}/acceptance");
        Assert.That(acceptStatus, Is.EqualTo(200));
        var listed = (await AllQuotes()).First(q => q.GetProperty("Id").GetString() == id);
        Assert.That(listed.GetProperty("Status").GetString(), Is.EqualTo("Accepted"));
    }

    [Test]
    public async Task A_second_accept_answers_409()
    {
        string id = await CreateQuote();
        var (first, _, _) = await Send(HttpMethod.Post, $"/loan-quotes/{id}/acceptance");
        Assert.That(first, Is.EqualTo(200));
        var (second, _, _) = await Send(HttpMethod.Post, $"/loan-quotes/{id}/acceptance");
        Assert.That(second, Is.EqualTo(409));
    }
}
