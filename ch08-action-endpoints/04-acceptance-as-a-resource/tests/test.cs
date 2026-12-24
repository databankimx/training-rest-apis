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
    public async Task Accept_answers_200_with_the_accepted_quote()
    {
        var id = await CreateQuote();
        var (status, _, body) = await Send(HttpMethod.Post, $"/loan-quotes/{id}/acceptance");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(body.GetProperty("Id").GetString(), Is.EqualTo(id));
        Assert.That(body.GetProperty("Status").GetString(), Is.EqualTo("Accepted"));
    }

    [Test]
    public async Task A_second_accept_answers_409()
    {
        var id = await CreateQuote();
        await Send(HttpMethod.Post, $"/loan-quotes/{id}/acceptance");
        var (status, _, body) = await Send(HttpMethod.Post, $"/loan-quotes/{id}/acceptance");
        Assert.That(status, Is.EqualTo(409));
        Assert.That(body.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Does.Contain("This quote has already been accepted."));
    }

    [Test]
    public async Task The_list_shows_the_quote_as_accepted()
    {
        var id = await CreateQuote();
        await Send(HttpMethod.Post, $"/loan-quotes/{id}/acceptance");
        var (_, _, listing) = await Send(HttpMethod.Get, "/loan-quotes");
        var quote = listing.GetProperty("Quotes").EnumerateArray().First(q => q.GetProperty("Id").GetString() == id);
        Assert.That(quote.GetProperty("Status").GetString(), Is.EqualTo("Accepted"));
    }
}
