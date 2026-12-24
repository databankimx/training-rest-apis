using System.Globalization;
using System.Text;
using System.Text.Json;
using NUnit.Framework;

namespace LoanCalculator.Ch07.Tests;

[TestFixture]
public class QuoteTests
{
    private static readonly HttpClient Client = new() { BaseAddress = new Uri("http://localhost:5000") };

    private const string SortMessage = "sort must be Id, Amount, AnnualRate, TermMonths, or MonthlyPayment, with an optional leading -.";
    private const string PageMessage = "page must be a whole number of 1 or more.";
    private const string PageSizeMessage = "pageSize must be a whole number from 1 to 100.";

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

    private static async Task<string> CreateQuote(string amount = "10000")
    {
        var (status, _, body) = await Send(HttpMethod.Post, "/loan-quotes", $$"""{"RequestId":"123ABC","Amount":{{amount}},"AnnualRate":0.06,"TermMonths":12}""");
        Assert.That(status, Is.EqualTo(201));
        return body.GetProperty("Id").GetString()!;
    }

    private static async Task EnsureQuotes(int minimum)
    {
        var (_, _, body) = await Send(HttpMethod.Get, "/loan-quotes");
        while (body.GetProperty("TotalCount").GetInt32() < minimum)
        {
            await CreateQuote();
            (_, _, body) = await Send(HttpMethod.Get, "/loan-quotes");
        }
    }

    private static List<string> IdsOf(JsonElement body) =>
        body.GetProperty("Quotes").EnumerateArray().Select(q => q.GetProperty("Id").GetString()!).ToList();

    [Test]
    public async Task The_list_answers_with_an_array_of_quotes()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(body.GetProperty("Quotes").ValueKind, Is.EqualTo(JsonValueKind.Array));
    }

    [Test]
    public async Task The_default_page_holds_ten_quotes()
    {
        await EnsureQuotes(10);
        var (_, _, body) = await Send(HttpMethod.Get, "/loan-quotes");
        Assert.That(body.GetProperty("Page").GetInt32(), Is.EqualTo(1));
        Assert.That(body.GetProperty("PageSize").GetInt32(), Is.EqualTo(10));
        Assert.That(IdsOf(body), Has.Count.EqualTo(10));
    }

    [Test]
    public async Task Creating_a_quote_raises_the_total_count_by_one()
    {
        var (_, _, before) = await Send(HttpMethod.Get, "/loan-quotes");
        await CreateQuote();
        var (_, _, after) = await Send(HttpMethod.Get, "/loan-quotes");
        Assert.That(after.GetProperty("TotalCount").GetInt32(), Is.EqualTo(before.GetProperty("TotalCount").GetInt32() + 1));
    }

    [Test]
    public async Task The_second_page_holds_the_next_quotes()
    {
        await EnsureQuotes(20);
        var (_, _, first) = await Send(HttpMethod.Get, "/loan-quotes?page=1&pageSize=10");
        var (_, _, second) = await Send(HttpMethod.Get, "/loan-quotes?page=2&pageSize=10");
        Assert.That(second.GetProperty("Page").GetInt32(), Is.EqualTo(2));
        Assert.That(IdsOf(second), Has.Count.EqualTo(10));
        Assert.That(IdsOf(second).Intersect(IdsOf(first)), Is.Empty);
    }

    [Test]
    public async Task A_page_past_the_end_is_empty()
    {
        var (_, _, first) = await Send(HttpMethod.Get, "/loan-quotes");
        int total = first.GetProperty("TotalCount").GetInt32();
        var (status, _, later) = await Send(HttpMethod.Get, $"/loan-quotes?page={total / 10 + 2}");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(IdsOf(later), Is.Empty);
        Assert.That(later.GetProperty("TotalCount").GetInt32(), Is.EqualTo(total));
    }

    [Test]
    public async Task A_page_below_one_answers_400()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes?page=0");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(body.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Is.EqualTo(new[] { PageMessage }));
    }

    [Test]
    public async Task A_page_size_below_one_answers_400()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes?pageSize=0");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(body.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Is.EqualTo(new[] { PageSizeMessage }));
    }

    [Test]
    public async Task A_page_size_of_one_hundred_is_the_largest_allowed()
    {
        await EnsureQuotes(101);
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes?pageSize=100");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(body.GetProperty("PageSize").GetInt32(), Is.EqualTo(100));
        Assert.That(IdsOf(body), Has.Count.EqualTo(100));
    }

    [Test]
    public async Task A_page_size_above_one_hundred_answers_400()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes?pageSize=101");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(body.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Is.EqualTo(new[] { PageSizeMessage }));
    }

    [Test]
    public async Task A_page_with_more_after_it_has_a_next_link()
    {
        await EnsureQuotes(11);
        var (_, _, body) = await Send(HttpMethod.Get, "/loan-quotes?page=1&pageSize=10");
        Assert.That(body.GetProperty("Next").GetString(), Is.EqualTo("/loan-quotes?page=2&pageSize=10"));
    }

    [Test]
    public async Task Following_the_next_link_reaches_the_next_page()
    {
        await EnsureQuotes(11);
        var (_, _, first) = await Send(HttpMethod.Get, "/loan-quotes?pageSize=10");
        var (status, _, second) = await Send(HttpMethod.Get, first.GetProperty("Next").GetString()!);
        Assert.That(status, Is.EqualTo(200));
        Assert.That(second.GetProperty("Page").GetInt32(), Is.EqualTo(2));
    }

    [Test]
    public async Task The_next_link_keeps_the_sort()
    {
        await EnsureQuotes(11);
        var (_, _, body) = await Send(HttpMethod.Get, "/loan-quotes?sort=Amount&pageSize=10");
        Assert.That(body.GetProperty("Next").GetString(), Is.EqualTo("/loan-quotes?sort=Amount&page=2&pageSize=10"));
    }

    [Test]
    public async Task The_last_page_has_no_next_link()
    {
        var (_, _, first) = await Send(HttpMethod.Get, "/loan-quotes?pageSize=10");
        int total = first.GetProperty("TotalCount").GetInt32();
        var (_, _, body) = await Send(HttpMethod.Get, $"/loan-quotes?page={(total + 9) / 10}&pageSize=10");
        Assert.That(body.GetProperty("Next").ValueKind, Is.EqualTo(JsonValueKind.Null));
    }

    private const string CursorStart = "00000000-0000-0000-0000-000000000000";
    private const string AfterBlankMessage = "after must be the Id of a quote, not blank.";
    private const string AfterPageMessage = "after can't be used with page. Send only the Next address to move through the list.";
    private const string AfterSortMessage = "after works only in Id order. Leave out sort, or use sort=Id.";

    [Test]
    public async Task A_cursor_returns_quotes_after_the_given_id_in_id_order()
    {
        var (_, _, body) = await Send(HttpMethod.Get, $"/loan-quotes?after={CursorStart}&pageSize=5");
        var ids = IdsOf(body);
        Assert.That(ids, Has.Count.EqualTo(5));
        Assert.That(ids, Is.EqualTo(ids.OrderBy(x => x, StringComparer.Ordinal).ToList()));
        Assert.That(body.GetProperty("Page").ValueKind, Is.EqualTo(JsonValueKind.Null));
    }

    [Test]
    public async Task The_cursor_next_link_continues_without_repeats()
    {
        await EnsureQuotes(12);
        var (_, _, first) = await Send(HttpMethod.Get, $"/loan-quotes?after={CursorStart}&pageSize=5");
        var (_, _, second) = await Send(HttpMethod.Get, first.GetProperty("Next").GetString()!);
        var firstIds = IdsOf(first);
        var secondIds = IdsOf(second);
        Assert.That(secondIds, Has.Count.EqualTo(5));
        Assert.That(string.CompareOrdinal(secondIds[0], firstIds[^1]) > 0, Is.True);
    }

    [Test]
    public async Task Walking_with_next_visits_every_quote_once()
    {
        await EnsureQuotes(30);
        var (_, _, body) = await Send(HttpMethod.Get, $"/loan-quotes?after={CursorStart}&pageSize=7");
        int total = body.GetProperty("TotalCount").GetInt32();
        var seen = new List<string>();
        while (true)
        {
            seen.AddRange(IdsOf(body));
            if (body.GetProperty("Next").ValueKind == JsonValueKind.Null)
            {
                break;
            }
            (_, _, body) = await Send(HttpMethod.Get, body.GetProperty("Next").GetString()!);
        }
        Assert.That(seen, Has.Count.EqualTo(total));
        Assert.That(seen.Distinct().Count(), Is.EqualTo(total));
    }

    [Test]
    public async Task After_with_page_answers_400()
    {
        var (status, _, body) = await Send(HttpMethod.Get, $"/loan-quotes?after={CursorStart}&page=2");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(body.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Is.EqualTo(new[] { AfterPageMessage }));
    }

    [Test]
    public async Task After_with_a_sort_answers_400()
    {
        var (status, _, body) = await Send(HttpMethod.Get, $"/loan-quotes?after={CursorStart}&sort=Amount");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(body.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Is.EqualTo(new[] { AfterSortMessage }));
    }

    [Test]
    public async Task A_blank_after_answers_400()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes?after=");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(body.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Is.EqualTo(new[] { AfterBlankMessage }));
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
        await CreateQuote("999999");
        await CreateQuote("999999");
        var (_, _, body) = await Send(HttpMethod.Get, "/loan-quotes?sort=-Amount&pageSize=100");
        var ids = body.GetProperty("Quotes").EnumerateArray()
            .Where(q => q.GetProperty("Amount").GetDecimal() == 999999m)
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
        Assert.That(body.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Is.EqualTo(new[] { SortMessage }));
    }
}
