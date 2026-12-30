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
    public async Task The_list_answers_with_an_array_of_quotes()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(body.GetProperty("Quotes").ValueKind, Is.EqualTo(JsonValueKind.Array));
    }

    [Test]
    public async Task A_new_quote_appears_in_the_list()
    {
        var id = await CreateQuote();
        var (_, _, body) = await Send(HttpMethod.Get, "/loan-quotes");
        var listed = body.GetProperty("Quotes").EnumerateArray().Select(q => q.GetProperty("Id").GetString());
        Assert.That(listed, Does.Contain(id));
    }

    [Test]
    public async Task The_list_returns_every_quote_in_one_answer()
    {
        var ids = new List<string>();
        for (int i = 0; i < 25; i++)
        {
            ids.Add(await CreateQuote());
        }
        var (_, _, body) = await Send(HttpMethod.Get, "/loan-quotes");
        var listed = body.GetProperty("Quotes").EnumerateArray().Select(q => q.GetProperty("Id").GetString()).ToHashSet();
        foreach (var id in ids)
        {
            Assert.That(listed, Does.Contain(id));
        }
    }


    [Test]
    public async Task Sort_by_amount_puts_the_smallest_first()
    {
        var (_, _, body) = await Send(HttpMethod.Get, "/loan-quotes?sort=Amount");
        var amounts = body.GetProperty("Quotes").EnumerateArray().Select(q => q.GetProperty("Amount").GetDecimal()).ToList();
        Assert.That(amounts, Is.EqualTo(amounts.OrderBy(x => x).ToList()));
    }

    [Test]
    public async Task Sort_by_negative_amount_puts_the_largest_first()
    {
        var (_, _, body) = await Send(HttpMethod.Get, "/loan-quotes?sort=-Amount");
        var amounts = body.GetProperty("Quotes").EnumerateArray().Select(q => q.GetProperty("Amount").GetDecimal()).ToList();
        Assert.That(amounts, Is.EqualTo(amounts.OrderByDescending(x => x).ToList()));
    }

    [Test]
    public async Task Ties_are_broken_by_id()
    {
        var terms = """{"Amount":55555,"AnnualRate":0.06,"TermMonths":12}""";
        await Send(HttpMethod.Post, "/loan-quotes", terms);
        await Send(HttpMethod.Post, "/loan-quotes", terms);
        var (_, _, body) = await Send(HttpMethod.Get, "/loan-quotes?sort=Amount");
        var ids = body.GetProperty("Quotes").EnumerateArray()
            .Where(q => q.GetProperty("Amount").GetDecimal() == 55555m)
            .Select(q => q.GetProperty("Id").GetString()!)
            .ToList();
        Assert.That(ids.Count, Is.GreaterThanOrEqualTo(2));
        Assert.That(ids, Is.EqualTo(ids.OrderBy(x => x, StringComparer.Ordinal).ToList()));
    }

    [Test]
    public async Task An_unknown_sort_answers_400()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes?sort=Nope");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(body.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Is.EqualTo(new[] { "sort must be Id, Amount, AnnualRate, TermMonths, or MonthlyPayment, with an optional leading -." }));
    }
}
