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

    private static async Task<JsonElement> Post(string path, string json)
    {
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        var response = await Client.PostAsync(path, content);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.Clone();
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

    [Test]
    public async Task The_action_and_the_resource_give_the_same_payment()
    {
        var terms = """{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":12}""";
        var action = await Post("/calculate-payment", terms);
        var resource = await Post("/loan-quotes", terms);
        Assert.That(action.GetProperty("MonthlyPayment").GetDecimal(), Is.EqualTo(860.66m));
        Assert.That(resource.GetProperty("MonthlyPayment").GetDecimal(), Is.EqualTo(860.66m));
    }
}
