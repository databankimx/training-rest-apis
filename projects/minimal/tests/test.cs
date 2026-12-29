// Automatic checks for this step. The server must already be running. BASE_URL sets its address.
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using NUnit.Framework;

namespace LoanCalculator.Ch15.Minimal.Tests;

[TestFixture]
public class DeploymentTests
{
    private static readonly HttpClient Client = new()
    {
        BaseAddress = new Uri(Environment.GetEnvironmentVariable("BASE_URL") ?? "http://127.0.0.1:5000"),
    };

    // Send one request. Returns the status, the body text, and the response headers.
    private static async Task<(int Status, string Text, HttpResponseHeaders Headers)> Send(HttpMethod method, string path, string? body = null, string contentType = "application/json")
    {
        var request = new HttpRequestMessage(method, path);
        if (body is not null)
        {
            request.Content = new StringContent(body, Encoding.UTF8, contentType);
        }
        var response = await Client.SendAsync(request);
        return ((int)response.StatusCode, await response.Content.ReadAsStringAsync(), response.Headers);
    }

    // The Errors list of an answer, as text.
    private static List<string> ErrorsOf(string text) =>
        JsonDocument.Parse(text).RootElement.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()!).ToList();

    private const string SeedId = "7c9e6679-7425-40de-944b-e07fc1f90ae7";

    [Test]
    public async Task PingSaysTheServerIsOnline()
    {
        var (status, text, _) = await Send(HttpMethod.Get, "/ping");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(text, Does.Contain("Loan Calculator is online"));
    }

    [Test]
    public async Task TestEchoesTheRequestId()
    {
        var (status, text, _) = await Send(HttpMethod.Post, "/test", "{\"RequestId\":\"step-1\"}");
        var answer = JsonDocument.Parse(text).RootElement;
        Assert.That(status, Is.EqualTo(200));
        Assert.That(answer.GetProperty("RequestId").GetString(), Is.EqualTo("step-1"));
        Assert.That(answer.GetProperty("Success").GetBoolean(), Is.True);
    }

    [Test]
    public async Task TestRefusesABodyThatIsNotJsonWith415()
    {
        var (status, _, _) = await Send(HttpMethod.Post, "/test", "RequestId=123", "text/plain");
        Assert.That(status, Is.EqualTo(415));
    }

    [Test]
    public async Task TestRefusesAMissingRequestIdWith400()
    {
        var (status, text, _) = await Send(HttpMethod.Post, "/test", "{}");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(ErrorsOf(text), Is.EqualTo(new[] { "RequestId is required." }));
    }

    [Test]
    public async Task TestByUrlEchoesTheRequestId()
    {
        var (status, text, _) = await Send(HttpMethod.Get, "/test/xyz789");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(JsonDocument.Parse(text).RootElement.GetProperty("RequestId").GetString(), Is.EqualTo("xyz789"));
    }

    [Test]
    public async Task ReadsTheSeedQuoteWithTotalPaid()
    {
        var (status, text, _) = await Send(HttpMethod.Get, $"/loan-quotes/{SeedId}");
        var quote = JsonDocument.Parse(text).RootElement;
        Assert.That(status, Is.EqualTo(200));
        Assert.That(quote.GetProperty("Amount").GetDecimal(), Is.EqualTo(10000m));
        Assert.That(quote.GetProperty("MonthlyPayment").GetDecimal(), Is.EqualTo(860.66m));
        Assert.That(quote.GetProperty("TotalPaid").GetDecimal(), Is.EqualTo(10327.92m));
        Assert.That(quote.GetProperty("Status").GetString(), Is.EqualTo("Open"));
    }

    [Test]
    public async Task EchoesARequestIdFromTheQueryString()
    {
        var (_, text, _) = await Send(HttpMethod.Get, $"/loan-quotes/{SeedId}?RequestId=abc");
        Assert.That(JsonDocument.Parse(text).RootElement.GetProperty("RequestId").GetString(), Is.EqualTo("abc"));
    }

    [Test]
    public async Task RefusesABlankRequestIdWith400()
    {
        var (status, text, _) = await Send(HttpMethod.Get, $"/loan-quotes/{SeedId}?RequestId=%20");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(ErrorsOf(text), Is.EqualTo(new[] { "RequestId must be text that isn't blank." }));
    }

    [Test]
    public async Task Answers404ForAnUnknownId()
    {
        var (status, text, _) = await Send(HttpMethod.Get, "/loan-quotes/no-such-id");
        Assert.That(status, Is.EqualTo(404));
        Assert.That(ErrorsOf(text), Is.EqualTo(new[] { "No quote has the Id no-such-id." }));
    }

    [Test]
    public async Task CreatesAQuoteWith201AndALocation()
    {
        var (status, text, headers) = await Send(HttpMethod.Post, "/loan-quotes", "{\"RequestId\":\"make-1\",\"Amount\":10000,\"AnnualRate\":0.06,\"TermMonths\":12}");
        var quote = JsonDocument.Parse(text).RootElement;
        Assert.That(status, Is.EqualTo(201));
        Assert.That(headers.Location?.ToString(), Does.StartWith("/loan-quotes/"));
        Assert.That(quote.GetProperty("RequestId").GetString(), Is.EqualTo("make-1"));
        Assert.That(quote.GetProperty("MonthlyPayment").GetDecimal(), Is.EqualTo(860.66m));
        Assert.That(quote.GetProperty("TotalPaid").GetDecimal(), Is.EqualTo(10327.92m));
    }

    [Test]
    public async Task TheQuoteFromPostCanBeReadBack()
    {
        var (_, text, headers) = await Send(HttpMethod.Post, "/loan-quotes", "{\"Amount\":5000,\"AnnualRate\":0.05,\"TermMonths\":24}");
        string location = headers.Location!.ToString();
        var (status, readText, _) = await Send(HttpMethod.Get, location);
        Assert.That(status, Is.EqualTo(200));
        Assert.That(JsonDocument.Parse(readText).RootElement.GetProperty("Amount").GetDecimal(), Is.EqualTo(5000m));
    }

    [Test]
    public async Task RefusesABodyThatIsNotJsonWith415()
    {
        var (status, _, _) = await Send(HttpMethod.Post, "/loan-quotes", "Amount=1", "text/plain");
        Assert.That(status, Is.EqualTo(415));
    }

    [Test]
    public async Task RefusesBrokenJsonWith400()
    {
        var (status, text, _) = await Send(HttpMethod.Post, "/loan-quotes", "{ broken");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(ErrorsOf(text), Is.EqualTo(new[] { "The body must be valid JSON." }));
    }

    [Test]
    public async Task RefusesAJsonArrayWith400()
    {
        var (status, text, _) = await Send(HttpMethod.Post, "/loan-quotes", "[1,2]");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(ErrorsOf(text), Is.EqualTo(new[] { "The body must be a JSON object." }));
    }

    [Test]
    public async Task ReportsAMissingTermWith400()
    {
        var (status, text, _) = await Send(HttpMethod.Post, "/loan-quotes", "{\"Amount\":1000,\"AnnualRate\":0.05}");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(ErrorsOf(text), Does.Contain("TermMonths is required."));
    }

    [Test]
    public async Task ReportsATermThatIsNotAWholeNumber()
    {
        var (status, text, _) = await Send(HttpMethod.Post, "/loan-quotes", "{\"Amount\":1000,\"AnnualRate\":0.05,\"TermMonths\":1.5}");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(ErrorsOf(text), Does.Contain("TermMonths must be a whole number."));
    }

    [Test]
    public async Task ReportsEveryRuleThatFails()
    {
        var (status, text, _) = await Send(HttpMethod.Post, "/loan-quotes", "{\"RequestId\":\"bad-1\",\"Amount\":0,\"AnnualRate\":2,\"TermMonths\":1000}");
        var answer = JsonDocument.Parse(text).RootElement;
        Assert.That(status, Is.EqualTo(400));
        Assert.That(answer.GetProperty("RequestId").GetString(), Is.EqualTo("bad-1"));
        var errors = ErrorsOf(text);
        Assert.That(errors, Does.Contain("Amount must be greater than 0."));
        Assert.That(errors, Does.Contain("AnnualRate must be between 0 and 1."));
        Assert.That(errors, Does.Contain("TermMonths must be between 1 and 600."));
    }

    [Test]
    public async Task RefusesABlankCreateRequestIdWith400()
    {
        var (status, text, _) = await Send(HttpMethod.Post, "/loan-quotes", "{\"RequestId\":\"  \",\"Amount\":1000,\"AnnualRate\":0.05,\"TermMonths\":12}");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(ErrorsOf(text), Is.EqualTo(new[] { "RequestId must be text that isn't blank." }));
    }

    [Test]
    public async Task OpenApiJsonDescribesTheFiveRoutes()
    {
        var (status, text, _) = await Send(HttpMethod.Get, "/openapi.json");
        var paths = JsonDocument.Parse(text).RootElement.GetProperty("paths");
        Assert.That(status, Is.EqualTo(200));
        foreach (string path in new[] { "/ping", "/test", "/test/{requestId}", "/loan-quotes", "/loan-quotes/{id}" })
        {
            Assert.That(paths.TryGetProperty(path, out _), Is.True, $"missing {path}");
        }
    }

    [Test]
    public async Task DocsServesTheSwaggerPageForThisApi()
    {
        var (status, text, _) = await Send(HttpMethod.Get, "/docs/index.html");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(text.ToLowerInvariant(), Does.Contain("swagger"));
        Assert.That(text.ToLowerInvariant(), Does.Not.Contain("petstore"));
    }

    [Test]
    public async Task TheDeployedHostStillAnswersPing()
    {
        var (status, text, _) = await Send(HttpMethod.Get, "/ping");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(text, Does.Contain("Loan Calculator is online"));
    }
}
