// Automatic check for this step. The server must already be running on port 5000.
using System.Net.Http;
using System.Text.Json;
using NUnit.Framework;

namespace LoanCalculator.Ch15.Minimal.Tests;

[TestFixture]
public class ReadOneQuoteTests
{
    private static readonly HttpClient Client = new() { BaseAddress = new Uri("http://localhost:5000") };
    private const string Seed = "7c9e6679-7425-40de-944b-e07fc1f90ae7";

    [Test]
    public async Task ReadOneReturnsTheSeedQuoteWithItsTotal()
    {
        var response = await Client.GetAsync($"/loan-quotes/{Seed}");
        Assert.That((int)response.StatusCode, Is.EqualTo(200));
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.That(document.RootElement.GetProperty("Id").GetString(), Is.EqualTo(Seed));
        Assert.That(document.RootElement.GetProperty("MonthlyPayment").GetDecimal(), Is.EqualTo(860.66m));
        Assert.That(document.RootElement.GetProperty("TotalPaid").GetDecimal(), Is.EqualTo(10327.92m));
    }

    [Test]
    public async Task ReadOneAnswers404ForAnIdThatDoesNotExist()
    {
        var response = await Client.GetAsync("/loan-quotes/00000000-0000-4000-8000-0000000000ff");
        Assert.That((int)response.StatusCode, Is.EqualTo(404));
        string text = await response.Content.ReadAsStringAsync();
        Assert.That(text, Does.Contain("No quote has that Id."));
    }
}
