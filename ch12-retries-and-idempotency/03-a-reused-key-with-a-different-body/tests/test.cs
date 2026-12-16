// Automatic check for this step. The server must already be running on port 5000.
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using NUnit.Framework;

namespace LoanCalculator.Ch12.Tests;

[TestFixture]
public class RetryTests
{
    private static readonly HttpClient Client = new() { BaseAddress = new Uri("http://localhost:5000") };
    private const string Body = "{\"RequestId\":\"test\",\"Amount\":10000,\"AnnualRate\":0.06,\"TermMonths\":12}";

    private static async Task<(int Status, JsonElement? Answer, HttpResponseHeaders Headers)> Send(HttpMethod method, string path, string? json, Dictionary<string, string>? headers = null)
    {
        var request = new HttpRequestMessage(method, path);
        if (json is not null)
        {
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }
        foreach (var pair in headers ?? new Dictionary<string, string>())
        {
            request.Headers.TryAddWithoutValidation(pair.Key, pair.Value);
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

    private static Task<(int Status, JsonElement? Answer, HttpResponseHeaders Headers)> Create(string? key = null, string body = Body)
    {
        var headers = key is null ? null : new Dictionary<string, string> { { "Idempotency-Key", key } };
        return Send(HttpMethod.Post, "/loan-quotes", body, headers);
    }

    private static Task<(int Status, JsonElement? Answer, HttpResponseHeaders Headers)> Accept(string quoteId, string? key = null, string? ifMatch = null)
    {
        var headers = new Dictionary<string, string>();
        if (key is not null)
        {
            headers["Idempotency-Key"] = key;
        }
        if (ifMatch is not null)
        {
            headers["If-Match"] = ifMatch;
        }
        return Send(HttpMethod.Post, $"/loan-quotes/{quoteId}/acceptance", "{\"RequestId\":\"accept\"}", headers);
    }

    private static async Task<int> Total()
    {
        var (_, answer, _) = await Send(HttpMethod.Get, "/loan-quotes?pageSize=1", null);
        return answer!.Value.GetProperty("TotalCount").GetInt32();
    }

    private static string IdOf(JsonElement? answer) => answer!.Value.GetProperty("Id").GetString()!;

    [Test]
    public async Task AReusedKeyWithADifferentBodyGets422()
    {
        await Create("retry-key-10");
        var (status, answer, _) = await Create("retry-key-10", Body.Replace("10000", "20000"));
        Assert.That(status, Is.EqualTo(422));
        Assert.That(answer!.Value.GetProperty("Errors").EnumerateArray().Select(error => error.GetString()!).ToList(), Is.EqualTo(new List<string> { "This Idempotency-Key was used with a different request." }));
    }

    [Test]
    public async Task AReusedKeyWithTheSameBodyIsStillAReplay()
    {
        var first = await Create("retry-key-11");
        var second = await Create("retry-key-11");
        Assert.That(second.Status, Is.EqualTo(201));
        Assert.That(IdOf(first.Answer), Is.EqualTo(IdOf(second.Answer)));
    }

    [Test]
    public async Task ANewKeyWithADifferentBodyMakesANewQuote()
    {
        var (status, answer, _) = await Create("retry-key-12", Body.Replace("10000", "20000"));
        Assert.That(status, Is.EqualTo(201));
        Assert.That(answer!.Value.GetProperty("Amount").GetDecimal(), Is.EqualTo(20000m));
    }
}
