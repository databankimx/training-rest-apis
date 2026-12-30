// Automatic check for the calculate-payment stage. The server must already be running on port 5000.
using System.Text;
using System.Text.Json;
using NUnit.Framework;

namespace LoanCalculator.Ch02.Tests;

[TestFixture]
public class CalculatorTests
{
    private static readonly HttpClient Client = new() { BaseAddress = new Uri("http://localhost:5000") };

    [Test]
    public async Task Calculate_payment_uses_the_terms_it_is_sent()
    {
        var content = new StringContent("""{"RequestId":"123ABC","Amount":250000,"AnnualRate":0.045,"TermMonths":360}""", Encoding.UTF8, "application/json");
        var response = await Client.PostAsync("/calculate-payment", content);
        Assert.That((int)response.StatusCode, Is.EqualTo(200));
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.That(document.RootElement.GetProperty("MonthlyPayment").GetDecimal(), Is.EqualTo(1266.71m));
    }
}
