// Automatic check for the term checks. The server must already be running on port 5000.
using System.Text;
using System.Text.Json;
using NUnit.Framework;

namespace LoanCalculator.Ch02.Tests;

[TestFixture]
public class CalculatorTests
{
    private static readonly HttpClient Client = new() { BaseAddress = new Uri("http://localhost:5000") };

    [Test]
    public async Task Missing_amount_is_reported()
    {
        var content = new StringContent("""{"RequestId":"123ABC","AnnualRate":0.06,"TermMonths":12}""", Encoding.UTF8, "application/json");
        var response = await Client.PostAsync("/calculate-payment", content);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var errors = document.RootElement.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()).ToList();
        Assert.That((int)response.StatusCode, Is.EqualTo(400));
        Assert.That(errors, Does.Contain("Amount is required."));
    }
}
