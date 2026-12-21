// Automatic check for this step. The server must already be running on port 5000.
using System.Net.Http;
using System.Text;
using System.Text.Json;
using NUnit.Framework;

namespace LoanCalculator.Ch15.Minimal.Tests;

[TestFixture]
public class CreateErrorTests
{
    private static readonly HttpClient Client = new() { BaseAddress = new Uri("http://localhost:5000") };
    private const string Good = "{\"RequestId\":\"create-1\",\"Amount\":10000,\"AnnualRate\":0.06,\"TermMonths\":12}";

    private static async Task<(int Status, string Text)> Post(string body, string contentType = "application/json")
    {
        var response = await Client.PostAsync("/loan-quotes", new StringContent(body, Encoding.UTF8, contentType));
        return ((int)response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    [Test]
    public async Task CreateAnswers415WhenTheBodyIsNotJson()
    {
        var (status, _) = await Post("RequestId=create-1", "text/plain");
        Assert.That(status, Is.EqualTo(415));
    }

    [Test]
    public async Task CreateAnswers400WhenAnAmountIsNotANumber()
    {
        var (status, text) = await Post("{\"RequestId\":\"create-1\",\"Amount\":\"ten thousand\",\"AnnualRate\":0.06,\"TermMonths\":12}");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(text, Does.Contain("Amount must be a number."));
        Assert.That(text, Does.Contain("create-1"));
    }

    [Test]
    public async Task CreateAnswers400WhenRequestIdIsMissing()
    {
        var (status, text) = await Post("{\"Amount\":10000,\"AnnualRate\":0.06,\"TermMonths\":12}");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(text, Does.Contain("RequestId is required."));
    }

    [Test]
    public async Task CreateAnswers400WhenTermMonthsIsNotWhole()
    {
        var (status, text) = await Post("{\"RequestId\":\"create-1\",\"Amount\":10000,\"AnnualRate\":0.06,\"TermMonths\":12.5}");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(text, Does.Contain("TermMonths must be a whole number."));
    }

    [Test]
    public async Task CreateAnswers400WhenTheBodyIsNotValidJson()
    {
        var (status, text) = await Post("{\"RequestId\": ");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(text, Does.Contain("The body must be valid JSON."));
    }

    [Test]
    public async Task CreateAnswers422WhenTheTermsBreakALoanRule()
    {
        var (status, text) = await Post("{\"RequestId\":\"create-1\",\"Amount\":-1,\"AnnualRate\":0.06,\"TermMonths\":12}");
        Assert.That(status, Is.EqualTo(422));
        Assert.That(text, Does.Contain("create-1"));
    }

    [Test]
    public async Task CreateAnswers201ForAGoodBody()
    {
        var (status, _) = await Post(Good);
        Assert.That(status, Is.EqualTo(201));
    }
}
