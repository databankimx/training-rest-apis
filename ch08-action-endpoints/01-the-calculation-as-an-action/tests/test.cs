// Automatic check for the calculation as an action. The server must already be running on port 5000.
using System.Text;
using System.Text.Json;
using NUnit.Framework;

namespace LoanCalculator.Ch08.Tests;

[TestFixture]
public class ActionTests
{
    private static readonly HttpClient Client = new() { BaseAddress = new Uri("http://localhost:5000") };

    private static async Task<int> CountQuotes()
    {
        using var document = JsonDocument.Parse(await Client.GetStringAsync("/loan-quotes"));
        return document.RootElement.GetProperty("Quotes").GetArrayLength();
    }

    [Test]
    public async Task The_calculation_answers_the_payment_and_stores_nothing()
    {
        int before = await CountQuotes();
        var content = new StringContent("""{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":12}""", Encoding.UTF8, "application/json");
        var response = await Client.PostAsync("/calculate-payment", content);
        Assert.That((int)response.StatusCode, Is.EqualTo(200));
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.That(document.RootElement.GetProperty("MonthlyPayment").GetDecimal(), Is.EqualTo(860.66m));
        Assert.That(await CountQuotes(), Is.EqualTo(before));
    }
}
