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
    public async Task Every_limit_problem_is_reported()
    {
        var content = new StringContent("""{"RequestId":"123ABC","Amount":0,"AnnualRate":2,"TermMonths":12}""", Encoding.UTF8, "application/json");
        var response = await Client.PostAsync("/calculate-payment", content);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var errors = document.RootElement.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()).ToList();
        Assert.That((int)response.StatusCode, Is.EqualTo(400));
        Assert.That(errors, Does.Contain("Amount must be greater than 0."));
        Assert.That(errors, Does.Contain("AnnualRate must be between 0 and 1."));
    }
}
