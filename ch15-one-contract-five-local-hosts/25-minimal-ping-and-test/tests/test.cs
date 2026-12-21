// Automatic check for this step. The server must already be running on port 5000.
using System.Net.Http;
using System.Text;
using System.Text.Json;
using NUnit.Framework;

namespace LoanCalculator.Ch15.Minimal.Tests;

[TestFixture]
public class PingAndTestTests
{
    private static readonly HttpClient Client = new() { BaseAddress = new Uri("http://localhost:5000") };

    private static async Task<(int Status, string Text)> Send(HttpMethod method, string path, string? body = null, string contentType = "application/json")
    {
        var request = new HttpRequestMessage(method, path);
        if (body is not null)
        {
            request.Content = new StringContent(body, Encoding.UTF8, contentType);
        }
        var response = await Client.SendAsync(request);
        return ((int)response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    [Test]
    public async Task PingSaysTheServerIsOnline()
    {
        var (status, text) = await Send(HttpMethod.Get, "/ping");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(text, Does.Contain("Loan Calculator is online"));
    }

    [Test]
    public async Task TestEchoesTheRequestId()
    {
        var (status, text) = await Send(HttpMethod.Post, "/test", "{\"RequestId\":\"step-1\"}");
        Assert.That(status, Is.EqualTo(200));
        using var document = JsonDocument.Parse(text);
        Assert.That(document.RootElement.GetProperty("RequestId").GetString(), Is.EqualTo("step-1"));
        Assert.That(document.RootElement.GetProperty("Success").GetBoolean(), Is.True);
    }

    [Test]
    public async Task TestByUrlEchoesTheRequestId()
    {
        var (status, text) = await Send(HttpMethod.Get, "/test/step-1");
        Assert.That(status, Is.EqualTo(200));
        using var document = JsonDocument.Parse(text);
        Assert.That(document.RootElement.GetProperty("RequestId").GetString(), Is.EqualTo("step-1"));
    }

    [Test]
    public async Task TestAnswers415WhenTheBodyIsNotJson()
    {
        var (status, _) = await Send(HttpMethod.Post, "/test", "RequestId=step-1", "text/plain");
        Assert.That(status, Is.EqualTo(415));
    }

    [Test]
    public async Task TestAnswers400WhenTheBodyIsNotValidJson()
    {
        var (status, text) = await Send(HttpMethod.Post, "/test", "{\"RequestId\": ");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(text, Does.Contain("The body must be valid JSON."));
    }

    [Test]
    public async Task TestAnswers400WhenTheBodyIsNotAnObject()
    {
        var (status, text) = await Send(HttpMethod.Post, "/test", "[1,2]");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(text, Does.Contain("The body must be a JSON object."));
    }

    [Test]
    public async Task TestAnswers400WhenTheRequestIdIsMissing()
    {
        var (status, text) = await Send(HttpMethod.Post, "/test", "{\"Other\":1}");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(text, Does.Contain("RequestId is required."));
    }
}
