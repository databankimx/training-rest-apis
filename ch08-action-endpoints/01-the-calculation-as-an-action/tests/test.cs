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
    public async Task Calculation_answers_the_payment()
    {
        var (status, _, body) = await Send(HttpMethod.Post, "/calculate-payment", """{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":12}""");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(body.GetProperty("MonthlyPayment").GetDecimal(), Is.EqualTo(860.66m));
        Assert.That(body.GetProperty("RequestId").GetString(), Is.EqualTo("123ABC"));
    }

    [Test]
    public async Task Calculation_has_no_location_header()
    {
        var (_, location, _) = await Send(HttpMethod.Post, "/calculate-payment", """{"Amount":10000,"AnnualRate":0.06,"TermMonths":12}""");
        Assert.That(location, Is.Null);
    }

    [Test]
    public async Task Calculation_stores_nothing()
    {
        var (_, _, before) = await Send(HttpMethod.Get, "/loan-quotes");
        var beforeCount = before.GetProperty("Quotes").GetArrayLength();
        await Send(HttpMethod.Post, "/calculate-payment", """{"Amount":10000,"AnnualRate":0.06,"TermMonths":12}""");
        var (_, _, after) = await Send(HttpMethod.Get, "/loan-quotes");
        Assert.That(after.GetProperty("Quotes").GetArrayLength(), Is.EqualTo(beforeCount));
    }
}
