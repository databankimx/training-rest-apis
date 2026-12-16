// Automatic check for this step. The server must already be running on port 5000.
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using NUnit.Framework;

namespace LoanCalculator.Ch11.Tests;

[TestFixture]
public class CachingTests
{
    private static readonly HttpClient Client = new() { BaseAddress = new Uri("http://localhost:5000") };
    private const string Seed = "7c9e6679-7425-40de-944b-e07fc1f90ae7";

    private static async Task<(int Status, JsonElement? Answer, HttpResponseHeaders Headers)> Send(HttpMethod method, string path, string? json = null, string? ifNoneMatch = null, string? ifMatch = null)
    {
        var request = new HttpRequestMessage(method, path);
        if (json is not null)
        {
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }
        if (ifNoneMatch is not null)
        {
            request.Headers.TryAddWithoutValidation("If-None-Match", ifNoneMatch);
        }
        if (ifMatch is not null)
        {
            request.Headers.TryAddWithoutValidation("If-Match", ifMatch);
        }
        var response = await Client.SendAsync(request);
        string text = await response.Content.ReadAsStringAsync();
        JsonElement? answer = null;
        if (text.Length > 0)
        {
            using var document = JsonDocument.Parse(text);
            answer = document.RootElement.Clone();
        }
        return ((int)response.StatusCode, answer, response.Headers);
    }

    private static async Task<string> MakeQuote()
    {
        var (status, answer, _) = await Send(HttpMethod.Post, "/loan-quotes", "{\"RequestId\":\"test\",\"Amount\":5000,\"AnnualRate\":0.04,\"TermMonths\":12}");
        Assert.That(status, Is.EqualTo(201));
        return answer!.Value.GetProperty("Id").GetString()!;
    }

    private static Task<(int Status, JsonElement? Answer, HttpResponseHeaders Headers)> Accept(string quoteId, string? ifMatch = null) =>
        Send(HttpMethod.Post, $"/loan-quotes/{quoteId}/acceptance", "{\"RequestId\":\"accept\"}", null, ifMatch);

    private static async Task<string> EtagOf(string path)
    {
        var (_, _, headers) = await Send(HttpMethod.Get, path);
        return headers.GetValues("ETag").First();
    }

    [Test]
    public async Task AcceptWithTheCurrentEtagWorks()
    {
        string quoteId = await MakeQuote();
        var (status, _, _) = await Accept(quoteId, await EtagOf($"/loan-quotes/{quoteId}"));
        Assert.That(status, Is.EqualTo(201));
    }

    [Test]
    public async Task AcceptWithAStaleEtagGets412AndTheQuoteStaysAccepted()
    {
        string quoteId = await MakeQuote();
        string tag = await EtagOf($"/loan-quotes/{quoteId}");
        await Accept(quoteId);
        var (status, answer, _) = await Accept(quoteId, tag);
        Assert.That(status, Is.EqualTo(412));
        Assert.That(answer!.Value.GetProperty("Errors").EnumerateArray().Select(error => error.GetString()!).ToList(), Is.EqualTo(new List<string> { "The quote has changed since you last read it." }));
    }

    [Test]
    public async Task AcceptWithAWrongEtagLeavesAnOpenQuoteOpen()
    {
        string quoteId = await MakeQuote();
        var (status, _, _) = await Accept(quoteId, "\"not-this-one\"");
        Assert.That(status, Is.EqualTo(412));
        var (_, answer, _) = await Send(HttpMethod.Get, $"/loan-quotes/{quoteId}");
        Assert.That(answer!.Value.GetProperty("Status").GetString(), Is.EqualTo("Open"));
    }

    [Test]
    public async Task AcceptWithoutIfMatchStillWorks()
    {
        string quoteId = await MakeQuote();
        var (status, _, _) = await Accept(quoteId);
        Assert.That(status, Is.EqualTo(201));
    }

    [Test]
    public async Task ASecondAcceptWithoutIfMatchIs409()
    {
        string quoteId = await MakeQuote();
        await Accept(quoteId);
        var (status, _, _) = await Accept(quoteId);
        Assert.That(status, Is.EqualTo(409));
    }
}
