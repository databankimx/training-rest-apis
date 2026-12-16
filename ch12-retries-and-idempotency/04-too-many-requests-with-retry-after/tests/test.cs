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
    public async Task ACreateUnderTheLimitWorks()
    {
        var (status, _, headers) = await Create();
        Assert.That(status, Is.EqualTo(201));
        Assert.That(headers.Contains("Retry-After"), Is.False);
    }

    [Test]
    public async Task TheLimitAnswers429WithRetryAfterAndAReplayStillWorks()
    {
        var first = await Create("retry-key-20");
        Assert.That(first.Status, Is.EqualTo(201));
        var last = first;
        for (int i = 0; i < 25; i++)
        {
            last = await Create();
            if (last.Status == 429)
            {
                break;
            }
        }
        Assert.That(last.Status, Is.EqualTo(429));
        Assert.That(int.Parse(last.Headers.GetValues("Retry-After").First()), Is.GreaterThanOrEqualTo(1));
        var replay = await Create("retry-key-20");
        Assert.That(replay.Status, Is.EqualTo(201));
        Assert.That(IdOf(replay.Answer), Is.EqualTo(IdOf(first.Answer)));
    }
}
