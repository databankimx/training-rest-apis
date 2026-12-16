// Automatic check for this step. The server must already be running on port 5000.
using System.Net.Http;
using System.Text;
using System.Text.Json;
using NUnit.Framework;

namespace LoanCalculator.Ch13.Tests;

[TestFixture]
public class VersionTests
{
    private static readonly HttpClient Client = new() { BaseAddress = new Uri("http://localhost:5000") };
    private const string Seed = "7c9e6679-7425-40de-944b-e07fc1f90ae7";
    private const string Body = "{\"RequestId\":\"test\",\"Amount\":10000,\"AnnualRate\":0.06,\"TermMonths\":12}";

    private static async Task<(int Status, JsonElement Answer)> Send(HttpMethod method, string path, string? json = null, Dictionary<string, string>? headers = null)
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
        JsonElement answer = default;
        if (text.Length > 0)
        {
            using var document = JsonDocument.Parse(text);
            answer = document.RootElement.Clone();
        }
        return ((int)response.StatusCode, answer);
    }

    [Test]
    public async Task V2GetRenamesThePayment()
    {
        var (status, answer) = await Send(HttpMethod.Get, $"/v2/loan-quotes/{Seed}");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(answer.GetProperty("Payment").GetDecimal(), Is.EqualTo(860.66m));
        Assert.That(answer.TryGetProperty("MonthlyPayment", out _), Is.False);
    }

    [Test]
    public async Task V1GetKeepsMonthlyPayment()
    {
        var (_, answer) = await Send(HttpMethod.Get, $"/loan-quotes/{Seed}");
        Assert.That(answer.GetProperty("MonthlyPayment").GetDecimal(), Is.EqualTo(860.66m));
        Assert.That(answer.TryGetProperty("Payment", out _), Is.False);
    }

    [Test]
    public async Task Header2RenamesOnTheList()
    {
        var headers = new Dictionary<string, string> { ["Api-Version"] = "2" };
        var (status, answer) = await Send(HttpMethod.Get, "/loan-quotes?pageSize=1", null, headers);
        Assert.That(status, Is.EqualTo(200));
        Assert.That(answer.GetProperty("Quotes")[0].TryGetProperty("Payment", out _), Is.True);
    }

    [Test]
    public async Task V2CreateAnswersPayment()
    {
        var (status, answer) = await Send(HttpMethod.Post, "/v2/loan-quotes", Body);
        Assert.That(status, Is.EqualTo(201));
        Assert.That(answer.GetProperty("Payment").GetDecimal(), Is.EqualTo(860.66m));
    }

    [Test]
    public async Task Header3Answers400WithBothVersions()
    {
        var headers = new Dictionary<string, string> { ["Api-Version"] = "3" };
        var (status, answer) = await Send(HttpMethod.Get, "/loan-quotes?pageSize=1", null, headers);
        Assert.That(status, Is.EqualTo(400));
        Assert.That(answer.GetProperty("Errors")[0].GetString(), Is.EqualTo("Api-Version must be 1 or 2."));
    }
}
