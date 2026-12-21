// Automatic check for this step. The server must already be running on port 5000.
using System.Net.Http;
using System.Text;
using System.Text.Json;
using NUnit.Framework;

namespace LoanCalculator.Ch15.Minimal.Tests;

[TestFixture]
public class CreateQuoteTests
{
    private static readonly HttpClient Client = new() { BaseAddress = new Uri("http://localhost:5000") };

    [Test]
    public async Task CreateAnswers201WithTheNewQuoteAndItsLocation()
    {
        const string body = "{\"RequestId\":\"lesson-create\",\"Amount\":10000,\"AnnualRate\":0.06,\"TermMonths\":12}";
        var response = await Client.PostAsync("/loan-quotes", new StringContent(body, Encoding.UTF8, "application/json"));
        Assert.That((int)response.StatusCode, Is.EqualTo(201));
        string? location = response.Headers.Location?.ToString();
        Assert.That(location, Does.StartWith("/loan-quotes/"));
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.That(document.RootElement.GetProperty("RequestId").GetString(), Is.EqualTo("lesson-create"));
        Assert.That(document.RootElement.GetProperty("MonthlyPayment").GetDecimal(), Is.EqualTo(860.66m));
    }
}
