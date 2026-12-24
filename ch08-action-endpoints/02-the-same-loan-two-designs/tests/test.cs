using System.Text;
using System.Text.Json;
using NUnit.Framework;

namespace LoanCalculator.Ch07.Tests;

[TestFixture]
public class QuoteTests
{
    private static readonly HttpClient Client = new() { BaseAddress = new Uri("http://localhost:5000") };

    private static async Task<(int Status, string? Location, JsonElement Body)> Send(HttpMethod method, string path, string? json = null)
    {
        var request = new HttpRequestMessage(method, path);
        if (json is not null)
        {
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }
        var response = await Client.SendAsync(request);
        string text = await response.Content.ReadAsStringAsync();
        JsonElement body = text.Length == 0 ? default : JsonDocument.Parse(text).RootElement.Clone();
        return ((int)response.StatusCode, response.Headers.Location?.ToString(), body);
    }

    private static async Task<string> CreateQuote()
    {
        var (status, _, body) = await Send(HttpMethod.Post, "/loan-quotes", """{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":12}""");
        Assert.That(status, Is.EqualTo(201));
        return body.GetProperty("Id").GetString()!;
    }

    [Test]
    public async Task Both_designs_give_the_same_payment()
    {
        var terms = """{"Amount":10000,"AnnualRate":0.06,"TermMonths":12}""";
        var (_, _, calc) = await Send(HttpMethod.Post, "/calculate-payment", terms);
        var (_, _, quote) = await Send(HttpMethod.Post, "/loan-quotes", terms);
        Assert.That(calc.GetProperty("MonthlyPayment").GetDecimal(), Is.EqualTo(860.66m));
        Assert.That(quote.GetProperty("MonthlyPayment").GetDecimal(), Is.EqualTo(860.66m));
    }

    [Test]
    public async Task The_action_answers_200_and_the_resource_answers_201()
    {
        var terms = """{"Amount":10000,"AnnualRate":0.06,"TermMonths":12}""";
        var (calcStatus, calcLocation, _) = await Send(HttpMethod.Post, "/calculate-payment", terms);
        Assert.That(calcStatus, Is.EqualTo(200));
        Assert.That(calcLocation, Is.Null);
        var (quoteStatus, quoteLocation, _) = await Send(HttpMethod.Post, "/loan-quotes", terms);
        Assert.That(quoteStatus, Is.EqualTo(201));
        Assert.That(quoteLocation, Does.StartWith("/loan-quotes/"));
    }

    [Test]
    public async Task Only_the_resource_design_keeps_a_quote()
    {
        var terms = """{"Amount":10000,"AnnualRate":0.06,"TermMonths":12}""";
        var (_, _, before) = await Send(HttpMethod.Get, "/loan-quotes");
        var beforeCount = before.GetProperty("Quotes").GetArrayLength();
        await Send(HttpMethod.Post, "/calculate-payment", terms);
        var (_, _, afterCalc) = await Send(HttpMethod.Get, "/loan-quotes");
        Assert.That(afterCalc.GetProperty("Quotes").GetArrayLength(), Is.EqualTo(beforeCount));
        await Send(HttpMethod.Post, "/loan-quotes", terms);
        var (_, _, afterQuote) = await Send(HttpMethod.Get, "/loan-quotes");
        Assert.That(afterQuote.GetProperty("Quotes").GetArrayLength(), Is.EqualTo(beforeCount + 1));
    }
}
