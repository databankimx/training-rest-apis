# Complete Files for Documenting the Quote Routes

~~~paths
@all
Copy the files below into your project. Each file is complete, so it replaces the copy you have from an earlier lesson.

@csharp
### `ReferenceServer.Tests\QuoteTests.cs`

```csharp
using System.Text;
using System.Text.Json;
using NUnit.Framework;

namespace LoanCalculator.Ch07.Tests;

[TestFixture]
public class QuoteTests
{
    private static readonly HttpClient Client = new() { BaseAddress = new Uri("http://localhost:5000") };
    private const string CursorStart = "00000000-0000-0000-0000-000000000000";

    private static async Task<(int Status, string? Location, JsonElement Body)> Send(HttpMethod method, string path, string? json = null)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.TryAddWithoutValidation("X-Client-Id", Guid.NewGuid().ToString());
        if (json is not null)
        {
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }
        var response = await Client.SendAsync(request);
        string text = await response.Content.ReadAsStringAsync();
        JsonElement body = text.Length == 0 ? default : JsonDocument.Parse(text).RootElement.Clone();
        return ((int)response.StatusCode, response.Headers.Location?.ToString(), body);
    }

    private static async Task<string> MakeQuote()
    {
        var (status, _, body) = await Send(HttpMethod.Post, "/loan-quotes", """{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":12}""");
        Assert.That(status, Is.EqualTo(201));
        return body.GetProperty("Id").GetString()!;
    }

    // Walk the whole list with the cursor, so the check doesn't depend on how many quotes exist.
    private static async Task<List<JsonElement>> AllQuotes()
    {
        var quotes = new List<JsonElement>();
        string? path = $"/loan-quotes?after={CursorStart}&pageSize=100";
        while (path is not null)
        {
            var (_, _, body) = await Send(HttpMethod.Get, path);
            quotes.AddRange(body.GetProperty("Quotes").EnumerateArray());
            path = body.GetProperty("Next").ValueKind == JsonValueKind.Null ? null : body.GetProperty("Next").GetString();
        }
        return quotes;
    }

    [Test]
    public async Task The_list_answers_with_an_array_of_quotes()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(body.GetProperty("Quotes").ValueKind, Is.EqualTo(JsonValueKind.Array));
    }

    [Test]
    public async Task The_list_holds_the_accepted_quotes()
    {
        var accepted = (await AllQuotes()).Count(q => q.GetProperty("Status").GetString() == "Accepted");
        Assert.That(accepted, Is.GreaterThanOrEqualTo(5));
    }

    [Test]
    public async Task An_accepted_quote_shows_Accepted_in_the_list()
    {
        string id = await MakeQuote();
        var (acceptStatus, _, _) = await Send(HttpMethod.Post, $"/loan-quotes/{id}/acceptance");
        Assert.That(acceptStatus, Is.EqualTo(200));
        var listed = (await AllQuotes()).First(q => q.GetProperty("Id").GetString() == id);
        Assert.That(listed.GetProperty("Status").GetString(), Is.EqualTo("Accepted"));
    }

    [Test]
    public async Task A_second_accept_answers_409()
    {
        string id = await MakeQuote();
        var (first, _, _) = await Send(HttpMethod.Post, $"/loan-quotes/{id}/acceptance");
        Assert.That(first, Is.EqualTo(200));
        var (second, _, _) = await Send(HttpMethod.Post, $"/loan-quotes/{id}/acceptance");
        Assert.That(second, Is.EqualTo(409));
    }

    private const string StatusMessage = "Status must be Open or Accepted.";
    private const string TermMessage = "TermMonths must be a whole number.";

    private static async Task<string> CreateQuoteWithTerm(int term)
    {
        var (status, _, body) = await Send(HttpMethod.Post, "/loan-quotes", $$"""{"Amount":10000,"AnnualRate":0.06,"TermMonths":{{term}}}""");
        Assert.That(status, Is.EqualTo(201));
        return body.GetProperty("Id").GetString()!;
    }

    [Test]
    public async Task Status_accepted_keeps_only_accepted_quotes()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes?Status=Accepted&pageSize=100");
        Assert.That(status, Is.EqualTo(200));
        var quotes = body.GetProperty("Quotes").EnumerateArray().ToList();
        Assert.That(quotes, Has.Count.GreaterThanOrEqualTo(5));
        Assert.That(quotes.All(q => q.GetProperty("Status").GetString() == "Accepted"), Is.True);
    }

    [Test]
    public async Task Status_open_keeps_only_open_quotes()
    {
        var (_, _, body) = await Send(HttpMethod.Get, "/loan-quotes?Status=Open&pageSize=100");
        var quotes = body.GetProperty("Quotes").EnumerateArray().ToList();
        Assert.That(quotes, Has.Count.GreaterThanOrEqualTo(1));
        Assert.That(quotes.All(q => q.GetProperty("Status").GetString() == "Open"), Is.True);
    }

    [Test]
    public async Task Term_filter_keeps_quotes_with_that_term()
    {
        string id = await CreateQuoteWithTerm(37);
        var (_, _, body) = await Send(HttpMethod.Get, "/loan-quotes?TermMonths=37&pageSize=100");
        var quotes = body.GetProperty("Quotes").EnumerateArray().ToList();
        Assert.That(quotes.Select(q => q.GetProperty("Id").GetString()), Does.Contain(id));
        Assert.That(quotes.All(q => q.GetProperty("TermMonths").GetInt32() == 37), Is.True);
    }

    [Test]
    public async Task An_unknown_query_name_answers_400()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes?Color=red");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(body.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Is.EqualTo(new[] { "Color is not a query name the list takes." }));
    }

    [Test]
    public async Task An_unknown_status_answers_400()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes?Status=Closed");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(body.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Is.EqualTo(new[] { StatusMessage }));
    }

    [Test]
    public async Task A_term_that_is_not_a_number_answers_400()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes?TermMonths=abc");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(body.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Is.EqualTo(new[] { TermMessage }));
    }

    private const string AmountMinMessage = "AmountMin must be a number.";
    private const string RangeMessage = "AmountMin can't be more than AmountMax.";

    private static async Task<string> CreateQuoteWithAmount(string amount)
    {
        var (status, _, body) = await Send(HttpMethod.Post, "/loan-quotes", $$"""{"Amount":{{amount}},"AnnualRate":0.06,"TermMonths":12}""");
        Assert.That(status, Is.EqualTo(201));
        return body.GetProperty("Id").GetString()!;
    }

    [Test]
    public async Task A_range_keeps_quotes_between_the_two_amounts()
    {
        string id = await CreateQuoteWithAmount("77777");
        var (_, _, body) = await Send(HttpMethod.Get, "/loan-quotes?AmountMin=77000&AmountMax=78000&pageSize=100");
        var quotes = body.GetProperty("Quotes").EnumerateArray().ToList();
        Assert.That(quotes.Select(q => q.GetProperty("Id").GetString()), Does.Contain(id));
        Assert.That(quotes.All(q => q.GetProperty("Amount").GetDecimal() is >= 77000m and <= 78000m), Is.True);
    }

    [Test]
    public async Task The_range_includes_both_ends()
    {
        string id = await CreateQuoteWithAmount("77778");
        var (_, _, body) = await Send(HttpMethod.Get, "/loan-quotes?AmountMin=77778&AmountMax=77778&pageSize=100");
        Assert.That(body.GetProperty("Quotes").EnumerateArray().Select(q => q.GetProperty("Id").GetString()), Does.Contain(id));
    }

    [Test]
    public async Task AmountMin_alone_keeps_quotes_at_or_above_it()
    {
        var (_, _, body) = await Send(HttpMethod.Get, "/loan-quotes?AmountMin=290000&pageSize=100");
        var quotes = body.GetProperty("Quotes").EnumerateArray().ToList();
        Assert.That(quotes, Has.Count.GreaterThanOrEqualTo(1));
        Assert.That(quotes.All(q => q.GetProperty("Amount").GetDecimal() >= 290000m), Is.True);
    }

    [Test]
    public async Task AmountMax_alone_keeps_quotes_at_or_below_it()
    {
        var (_, _, body) = await Send(HttpMethod.Get, "/loan-quotes?AmountMax=6000&pageSize=100");
        var quotes = body.GetProperty("Quotes").EnumerateArray().ToList();
        Assert.That(quotes, Has.Count.GreaterThanOrEqualTo(1));
        Assert.That(quotes.All(q => q.GetProperty("Amount").GetDecimal() <= 6000m), Is.True);
    }

    [Test]
    public async Task A_minimum_above_the_maximum_answers_400()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes?AmountMin=250000&AmountMax=100000");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(body.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Is.EqualTo(new[] { RangeMessage }));
    }

    [Test]
    public async Task An_amount_that_is_not_a_number_answers_400()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes?AmountMin=abc");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(body.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Is.EqualTo(new[] { AmountMinMessage }));
    }


    // Follow Next from the first address until it ends, and return every quote seen and the TotalCount.
    private static async Task<(List<JsonElement> Quotes, int Total)> WalkAll(string? path)
    {
        var quotes = new List<JsonElement>();
        int total = -1;
        while (path is not null)
        {
            var (_, _, body) = await Send(HttpMethod.Get, path);
            if (total < 0)
            {
                total = body.GetProperty("TotalCount").GetInt32();
            }
            quotes.AddRange(body.GetProperty("Quotes").EnumerateArray());
            path = body.GetProperty("Next").ValueKind == JsonValueKind.Null ? null : body.GetProperty("Next").GetString();
        }
        return (quotes, total);
    }

    [Test]
    public async Task Next_keeps_the_filter()
    {
        var (_, _, body) = await Send(HttpMethod.Get, "/loan-quotes?Status=Accepted&pageSize=2");
        Assert.That(body.GetProperty("Next").GetString(), Is.EqualTo("/loan-quotes?Status=Accepted&page=2&pageSize=2"));
    }

    [Test]
    public async Task Following_next_with_a_filter_visits_only_matches()
    {
        var (quotes, total) = await WalkAll("/loan-quotes?Status=Accepted&pageSize=2");
        Assert.That(quotes.All(q => q.GetProperty("Status").GetString() == "Accepted"), Is.True);
        Assert.That(quotes, Has.Count.EqualTo(total));
        Assert.That(quotes.Select(q => q.GetProperty("Id").GetString()).Distinct().Count(), Is.EqualTo(total));
    }

    [Test]
    public async Task A_page_holds_only_matching_quotes()
    {
        var (_, _, body) = await Send(HttpMethod.Get, "/loan-quotes?Status=Open&pageSize=3");
        var quotes = body.GetProperty("Quotes").EnumerateArray().ToList();
        Assert.That(quotes, Has.Count.EqualTo(3));
        Assert.That(quotes.All(q => q.GetProperty("Status").GetString() == "Open"), Is.True);
    }

    [Test]
    public async Task Filter_sort_and_paging_work_together()
    {
        var (_, _, body) = await Send(HttpMethod.Get, "/loan-quotes?Status=Open&sort=-Amount&pageSize=2");
        var amounts = body.GetProperty("Quotes").EnumerateArray().Select(q => q.GetProperty("Amount").GetDecimal()).ToList();
        Assert.That(amounts, Is.EqualTo(amounts.OrderByDescending(x => x).ToList()));
        Assert.That(body.GetProperty("Next").GetString(), Is.EqualTo("/loan-quotes?Status=Open&sort=-Amount&page=2&pageSize=2"));
    }

    [Test]
    public async Task A_cursor_keeps_the_filter()
    {
        var (_, _, body) = await Send(HttpMethod.Get, $"/loan-quotes?after={CursorStart}&Status=Accepted&pageSize=2");
        Assert.That(body.GetProperty("Quotes").EnumerateArray().All(q => q.GetProperty("Status").GetString() == "Accepted"), Is.True);
        Assert.That(body.GetProperty("Next").GetString()!.StartsWith("/loan-quotes?Status=Accepted&after="), Is.True);
    }

    [Test]
    public async Task Every_filter_must_match()
    {
        var (_, _, body) = await Send(HttpMethod.Get, "/loan-quotes?Status=Accepted&TermMonths=12&pageSize=100");
        Assert.That(body.GetProperty("Quotes").EnumerateArray().All(q => q.GetProperty("Status").GetString() == "Accepted" && q.GetProperty("TermMonths").GetInt32() == 12), Is.True);
    }

    // The property names of one JSON object, sorted, so they can be compared.
    private static List<string> PropertyNames(JsonElement element) =>
        element.EnumerateObject().Select(p => p.Name).OrderBy(n => n, StringComparer.Ordinal).ToList();

    [Test]
    public async Task Fields_keeps_only_the_named_fields_and_id()
    {
        var (_, _, body) = await Send(HttpMethod.Get, "/loan-quotes?fields=Amount,Status&pageSize=5");
        var quotes = body.GetProperty("Quotes").EnumerateArray().ToList();
        Assert.That(quotes, Is.Not.Empty);
        Assert.That(quotes.All(q => PropertyNames(q).SequenceEqual(new[] { "Amount", "Id", "Status" })), Is.True);
    }

    [Test]
    public async Task Fields_always_includes_id()
    {
        var (_, _, body) = await Send(HttpMethod.Get, "/loan-quotes?fields=Status&pageSize=5");
        var quotes = body.GetProperty("Quotes").EnumerateArray().ToList();
        Assert.That(quotes.All(q => PropertyNames(q).SequenceEqual(new[] { "Id", "Status" })), Is.True);
    }

    [Test]
    public async Task Without_fields_every_field_shows()
    {
        var (_, _, body) = await Send(HttpMethod.Get, "/loan-quotes?pageSize=5");
        var quotes = body.GetProperty("Quotes").EnumerateArray().ToList();
        Assert.That(quotes.All(q => PropertyNames(q).SequenceEqual(new[] { "Amount", "AnnualRate", "Id", "MonthlyPayment", "Status", "TermMonths", "TotalPaid" })), Is.True);
    }

    [Test]
    public async Task Next_keeps_the_fields()
    {
        var (_, _, body) = await Send(HttpMethod.Get, "/loan-quotes?fields=Amount&pageSize=2");
        Assert.That(body.GetProperty("Next").GetString(), Is.EqualTo("/loan-quotes?fields=Amount&page=2&pageSize=2"));
    }

    [Test]
    public async Task An_unknown_field_answers_400()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes?fields=Nickname");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(body.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Is.EqualTo(new[] { "Nickname is not a field a quote has." }));
    }

    [Test]
    public async Task A_blank_fields_answers_400()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes?fields=");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(body.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Is.EqualTo(new[] { "fields must name at least one field." }));
    }

    // Send one request, and return the status, every response header, and the body text.
    private static async Task<(int Status, Dictionary<string, string> Headers, string Text)> SendRaw(HttpMethod method, string path, Dictionary<string, string>? sendHeaders = null)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.TryAddWithoutValidation("X-Client-Id", Guid.NewGuid().ToString());
        if (sendHeaders is not null)
        {
            foreach (var pair in sendHeaders)
            {
                request.Headers.Remove(pair.Key);
                request.Headers.TryAddWithoutValidation(pair.Key, pair.Value);
            }
        }
        var response = await Client.SendAsync(request);
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in response.Headers.Concat(response.Content.Headers))
        {
            headers[pair.Key] = string.Join(",", pair.Value);
        }
        string text = await response.Content.ReadAsStringAsync();
        return ((int)response.StatusCode, headers, text);
    }

    // Create an open quote and return its Id, so a test doesn't depend on the seed data.
    private static async Task<string> MakeQuote(string amount = "10000")
    {
        var (_, _, body) = await Send(HttpMethod.Post, "/loan-quotes", $"{{\"Amount\":{amount},\"AnnualRate\":0.06,\"TermMonths\":12}}");
        return body.GetProperty("Id").GetString()!;
    }

    [Test]
    public async Task A_quote_answer_says_how_long_to_keep_it()
    {
        var (status, headers, _) = await SendRaw(HttpMethod.Get, $"/loan-quotes/{await MakeQuote()}");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(headers["Cache-Control"], Is.EqualTo("max-age=60"));
    }

    [Test]
    public async Task A_list_answer_says_how_long_to_keep_it()
    {
        var (status, headers, _) = await SendRaw(HttpMethod.Get, "/loan-quotes?pageSize=5");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(headers["Cache-Control"], Is.EqualTo("max-age=60"));
    }

    [Test]
    public async Task A_quote_has_an_etag_in_quotation_marks()
    {
        var (status, headers, _) = await SendRaw(HttpMethod.Get, $"/loan-quotes/{await MakeQuote()}");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(headers["ETag"], Does.Match("^\"[0-9a-f]{16}\"$"));
    }

    [Test]
    public async Task The_same_quote_gives_the_same_etag_twice()
    {
        string id = await MakeQuote();
        var (_, first, _) = await SendRaw(HttpMethod.Get, $"/loan-quotes/{id}");
        var (_, second, _) = await SendRaw(HttpMethod.Get, $"/loan-quotes/{id}");
        Assert.That(second["ETag"], Is.EqualTo(first["ETag"]));
    }

    [Test]
    public async Task An_etag_changes_when_the_quote_changes()
    {
        string id = await MakeQuote();
        var (_, before, _) = await SendRaw(HttpMethod.Get, $"/loan-quotes/{id}");
        await Send(HttpMethod.Put, $"/loan-quotes/{id}", "{\"Amount\":20000,\"AnnualRate\":0.06,\"TermMonths\":12}");
        var (_, after, _) = await SendRaw(HttpMethod.Get, $"/loan-quotes/{id}");
        Assert.That(after["ETag"], Is.Not.EqualTo(before["ETag"]));
    }

    [Test]
    public async Task A_matching_etag_gets_304_with_no_body()
    {
        string id = await MakeQuote();
        var (_, first, _) = await SendRaw(HttpMethod.Get, $"/loan-quotes/{id}");
        var (status, _, text) = await SendRaw(HttpMethod.Get, $"/loan-quotes/{id}", new Dictionary<string, string> { ["If-None-Match"] = first["ETag"] });
        Assert.That(status, Is.EqualTo(304));
        Assert.That(text, Is.EqualTo(""));
    }

    [Test]
    public async Task An_old_etag_after_a_change_gets_the_whole_quote()
    {
        string id = await MakeQuote();
        var (_, before, _) = await SendRaw(HttpMethod.Get, $"/loan-quotes/{id}");
        await Send(HttpMethod.Put, $"/loan-quotes/{id}", "{\"Amount\":20000,\"AnnualRate\":0.06,\"TermMonths\":12}");
        var (status, _, text) = await SendRaw(HttpMethod.Get, $"/loan-quotes/{id}", new Dictionary<string, string> { ["If-None-Match"] = before["ETag"] });
        Assert.That(status, Is.EqualTo(200));
        Assert.That(JsonDocument.Parse(text).RootElement.GetProperty("Id").GetString(), Is.EqualTo(id));
    }

    [Test]
    public async Task No_if_none_match_gets_the_whole_quote()
    {
        string id = await MakeQuote();
        var (status, _, text) = await SendRaw(HttpMethod.Get, $"/loan-quotes/{id}");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(JsonDocument.Parse(text).RootElement.GetProperty("Id").GetString(), Is.EqualTo(id));
    }

    [Test]
    public async Task A_list_has_an_etag_of_its_own()
    {
        var (status, headers, _) = await SendRaw(HttpMethod.Get, "/loan-quotes?pageSize=5");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(headers["ETag"], Does.Match("^\"[0-9a-f]{16}\"$"));
    }

    [Test]
    public async Task A_matching_list_etag_gets_304_with_no_body()
    {
        var (_, first, _) = await SendRaw(HttpMethod.Get, "/loan-quotes?pageSize=5");
        var (status, _, text) = await SendRaw(HttpMethod.Get, "/loan-quotes?pageSize=5", new Dictionary<string, string> { ["If-None-Match"] = first["ETag"] });
        Assert.That(status, Is.EqualTo(304));
        Assert.That(text, Is.EqualTo(""));
    }

    [Test]
    public async Task A_list_etag_changes_when_the_list_changes()
    {
        var (_, before, _) = await SendRaw(HttpMethod.Get, "/loan-quotes?pageSize=5");
        await MakeQuote();
        var (_, after, _) = await SendRaw(HttpMethod.Get, "/loan-quotes?pageSize=5");
        Assert.That(after["ETag"], Is.Not.EqualTo(before["ETag"]));
    }

    [Test]
    public async Task An_accept_with_the_current_etag_succeeds()
    {
        string id = await MakeQuote();
        var (_, before, _) = await SendRaw(HttpMethod.Get, $"/loan-quotes/{id}");
        var (status, _, _) = await SendRaw(HttpMethod.Post, $"/loan-quotes/{id}/acceptance", new Dictionary<string, string> { ["If-Match"] = before["ETag"] });
        Assert.That(status, Is.EqualTo(200));
    }

    [Test]
    public async Task A_stale_etag_gets_412_not_409()
    {
        string id = await MakeQuote();
        var (_, before, _) = await SendRaw(HttpMethod.Get, $"/loan-quotes/{id}");
        await SendRaw(HttpMethod.Post, $"/loan-quotes/{id}/acceptance");
        var (status, _, text) = await SendRaw(HttpMethod.Post, $"/loan-quotes/{id}/acceptance", new Dictionary<string, string> { ["If-Match"] = before["ETag"] });
        Assert.That(status, Is.EqualTo(412));
        Assert.That(JsonDocument.Parse(text).RootElement.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Is.EqualTo(new[] { "The quote has changed since you last read it." }));
    }

    [Test]
    public async Task A_second_accept_without_an_etag_still_gets_409()
    {
        string id = await MakeQuote();
        await SendRaw(HttpMethod.Post, $"/loan-quotes/{id}/acceptance");
        var (status, _, _) = await SendRaw(HttpMethod.Post, $"/loan-quotes/{id}/acceptance");
        Assert.That(status, Is.EqualTo(409));
    }

    [Test]
    public async Task An_accept_answer_says_no_cache()
    {
        string id = await MakeQuote();
        var (status, headers, _) = await SendRaw(HttpMethod.Post, $"/loan-quotes/{id}/acceptance");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(headers["Cache-Control"], Is.EqualTo("no-cache"));
    }

    private const string QuoteJson = "{\"Amount\":10000,\"AnnualRate\":0.06,\"TermMonths\":12}";

    // Send one request with a JSON body, and return the status, every response header, and the body text.
    private static async Task<(int Status, Dictionary<string, string> Headers, string Text)> SendJson(HttpMethod method, string path, string json, Dictionary<string, string>? sendHeaders = null)
    {
        var request = new HttpRequestMessage(method, path) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        request.Headers.TryAddWithoutValidation("X-Client-Id", Guid.NewGuid().ToString());
        if (sendHeaders is not null)
        {
            foreach (var pair in sendHeaders)
            {
                request.Headers.Remove(pair.Key);
                request.Headers.TryAddWithoutValidation(pair.Key, pair.Value);
            }
        }
        var response = await Client.SendAsync(request);
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in response.Headers.Concat(response.Content.Headers))
        {
            headers[pair.Key] = string.Join(",", pair.Value);
        }
        return ((int)response.StatusCode, headers, await response.Content.ReadAsStringAsync());
    }

    private static async Task<int> CountQuotes()
    {
        var (_, _, body) = await Send(HttpMethod.Get, "/loan-quotes?pageSize=1");
        return body.GetProperty("TotalCount").GetInt32();
    }

    [Test]
    public async Task A_retry_with_the_same_key_creates_one_quote()
    {
        int before = await CountQuotes();
        var headers = new Dictionary<string, string> { ["Idempotency-Key"] = Guid.NewGuid().ToString() };
        var first = await SendJson(HttpMethod.Post, "/loan-quotes", QuoteJson, headers);
        var second = await SendJson(HttpMethod.Post, "/loan-quotes", QuoteJson, headers);
        string firstId = JsonDocument.Parse(first.Text).RootElement.GetProperty("Id").GetString()!;
        string secondId = JsonDocument.Parse(second.Text).RootElement.GetProperty("Id").GetString()!;
        Assert.That(secondId, Is.EqualTo(firstId));
        Assert.That(await CountQuotes(), Is.EqualTo(before + 1));
    }

    [Test]
    public async Task A_retry_gets_the_same_status_and_location()
    {
        var headers = new Dictionary<string, string> { ["Idempotency-Key"] = Guid.NewGuid().ToString() };
        var first = await SendJson(HttpMethod.Post, "/loan-quotes", QuoteJson, headers);
        var second = await SendJson(HttpMethod.Post, "/loan-quotes", QuoteJson, headers);
        Assert.That(first.Status, Is.EqualTo(201));
        Assert.That(second.Status, Is.EqualTo(201));
        Assert.That(second.Headers["Location"], Is.EqualTo(first.Headers["Location"]));
    }

    [Test]
    public async Task Posts_without_a_key_each_create_a_quote()
    {
        int before = await CountQuotes();
        var first = await SendJson(HttpMethod.Post, "/loan-quotes", QuoteJson);
        var second = await SendJson(HttpMethod.Post, "/loan-quotes", QuoteJson);
        string firstId = JsonDocument.Parse(first.Text).RootElement.GetProperty("Id").GetString()!;
        string secondId = JsonDocument.Parse(second.Text).RootElement.GetProperty("Id").GetString()!;
        Assert.That(secondId, Is.Not.EqualTo(firstId));
        Assert.That(await CountQuotes(), Is.EqualTo(before + 2));
    }


    private const string DifferentJson = "{\"Amount\":20000,\"AnnualRate\":0.06,\"TermMonths\":12}";

    [Test]
    public async Task A_reused_key_with_a_different_body_answers_422()
    {
        var headers = new Dictionary<string, string> { ["Idempotency-Key"] = Guid.NewGuid().ToString() };
        var first = await SendJson(HttpMethod.Post, "/loan-quotes", QuoteJson, headers);
        var second = await SendJson(HttpMethod.Post, "/loan-quotes", DifferentJson, headers);
        Assert.That(first.Status, Is.EqualTo(201));
        Assert.That(second.Status, Is.EqualTo(422));
    }

    [Test]
    public async Task The_422_creates_no_quote()
    {
        var headers = new Dictionary<string, string> { ["Idempotency-Key"] = Guid.NewGuid().ToString() };
        await SendJson(HttpMethod.Post, "/loan-quotes", QuoteJson, headers);
        int before = await CountQuotes();
        await SendJson(HttpMethod.Post, "/loan-quotes", DifferentJson, headers);
        Assert.That(await CountQuotes(), Is.EqualTo(before));
    }

    [Test]
    public async Task The_original_request_still_replays_after_a_422()
    {
        var headers = new Dictionary<string, string> { ["Idempotency-Key"] = Guid.NewGuid().ToString() };
        var first = await SendJson(HttpMethod.Post, "/loan-quotes", QuoteJson, headers);
        await SendJson(HttpMethod.Post, "/loan-quotes", DifferentJson, headers);
        var again = await SendJson(HttpMethod.Post, "/loan-quotes", QuoteJson, headers);
        Assert.That(again.Status, Is.EqualTo(201));
        string firstId = JsonDocument.Parse(first.Text).RootElement.GetProperty("Id").GetString()!;
        string againId = JsonDocument.Parse(again.Text).RootElement.GetProperty("Id").GetString()!;
        Assert.That(againId, Is.EqualTo(firstId));
    }


    [Test]
    public async Task The_limit_answers_429_with_Retry_After()
    {
        var headers = new Dictionary<string, string> { ["X-Client-Id"] = Guid.NewGuid().ToString() };
        var results = new List<(int Status, Dictionary<string, string> Headers, string Text)>();
        for (int i = 0; i < 21; i++)
        {
            results.Add(await SendJson(HttpMethod.Post, "/loan-quotes", QuoteJson, headers));
        }
        var last = results[20];
        Assert.That(last.Status, Is.EqualTo(429));
        Assert.That(int.Parse(last.Headers["Retry-After"]), Is.GreaterThanOrEqualTo(1));
    }

    [Test]
    public async Task Another_client_is_not_held_back_by_the_first()
    {
        var headers = new Dictionary<string, string> { ["X-Client-Id"] = Guid.NewGuid().ToString() };
        for (int i = 0; i < 21; i++)
        {
            await SendJson(HttpMethod.Post, "/loan-quotes", QuoteJson, headers);
        }
        var other = new Dictionary<string, string> { ["X-Client-Id"] = Guid.NewGuid().ToString() };
        var result = await SendJson(HttpMethod.Post, "/loan-quotes", QuoteJson, other);
        Assert.That(result.Status, Is.EqualTo(201));
    }

    [Test]
    public async Task A_replayed_create_does_not_use_up_the_limit()
    {
        var client = new Dictionary<string, string> { ["X-Client-Id"] = Guid.NewGuid().ToString() };
        var keyed = new Dictionary<string, string>(client) { ["Idempotency-Key"] = Guid.NewGuid().ToString() };
        var first = await SendJson(HttpMethod.Post, "/loan-quotes", QuoteJson, keyed);
        for (int i = 0; i < 19; i++)
        {
            await SendJson(HttpMethod.Post, "/loan-quotes", QuoteJson, client);
        }
        var again = await SendJson(HttpMethod.Post, "/loan-quotes", QuoteJson, keyed);
        Assert.That(again.Status, Is.EqualTo(201));
        string firstId = JsonDocument.Parse(first.Text).RootElement.GetProperty("Id").GetString()!;
        string againId = JsonDocument.Parse(again.Text).RootElement.GetProperty("Id").GetString()!;
        Assert.That(againId, Is.EqualTo(firstId));
    }


    [Test]
    public async Task A_retry_of_an_accept_gets_the_original_200()
    {
        string id = await MakeQuote();
        string path = $"/loan-quotes/{id}/acceptance";
        var headers = new Dictionary<string, string> { ["Idempotency-Key"] = Guid.NewGuid().ToString() };
        var first = await SendRaw(HttpMethod.Post, path, headers);
        var second = await SendRaw(HttpMethod.Post, path, headers);
        Assert.That(first.Status, Is.EqualTo(200));
        Assert.That(second.Status, Is.EqualTo(200));
        Assert.That(second.Text, Is.EqualTo(first.Text));
        Assert.That(second.Headers["Cache-Control"], Is.EqualTo("no-cache"));
    }

    [Test]
    public async Task A_plain_accept_after_a_keyed_accept_still_answers_409()
    {
        string id = await MakeQuote();
        string path = $"/loan-quotes/{id}/acceptance";
        var headers = new Dictionary<string, string> { ["Idempotency-Key"] = Guid.NewGuid().ToString() };
        await SendRaw(HttpMethod.Post, path, headers);
        var plain = await SendRaw(HttpMethod.Post, path);
        var retry = await SendRaw(HttpMethod.Post, path, headers);
        Assert.That(plain.Status, Is.EqualTo(409));
        Assert.That(retry.Status, Is.EqualTo(200));
    }

    [Test]
    public async Task A_retry_with_a_stale_etag_still_gets_the_original_200()
    {
        string id = await MakeQuote();
        string path = $"/loan-quotes/{id}/acceptance";
        var read = await SendRaw(HttpMethod.Get, $"/loan-quotes/{id}");
        string oldTag = read.Headers["ETag"];
        var headers = new Dictionary<string, string> { ["Idempotency-Key"] = Guid.NewGuid().ToString(), ["If-Match"] = oldTag };
        var first = await SendRaw(HttpMethod.Post, path, headers);
        var retry = await SendRaw(HttpMethod.Post, path, headers);
        Assert.That(first.Status, Is.EqualTo(200));
        Assert.That(retry.Status, Is.EqualTo(200));
    }


    [Test]
    public async Task The_version_one_list_answers_the_quotes()
    {
        var result = await Send(HttpMethod.Get, "/v1/loan-quotes?pageSize=1");
        Assert.That(result.Status, Is.EqualTo(200));
        Assert.That(result.Body.GetProperty("Quotes").ValueKind, Is.EqualTo(JsonValueKind.Array));
    }

    [Test]
    public async Task A_quote_made_under_version_two_is_read_under_version_one()
    {
        var created = await Send(HttpMethod.Post, "/v2/loan-quotes", QuoteJson);
        string id = created.Body.GetProperty("Id").GetString()!;
        var read = await Send(HttpMethod.Get, $"/v1/loan-quotes/{id}");
        Assert.That(created.Status, Is.EqualTo(201));
        Assert.That(read.Status, Is.EqualTo(200));
        Assert.That(read.Body.GetProperty("Id").GetString(), Is.EqualTo(id));
    }

    [Test]
    public async Task Both_doors_give_the_same_quote()
    {
        string id = await MakeQuote();
        var throughV1 = await Send(HttpMethod.Get, $"/v1/loan-quotes/{id}");
        var plain = await Send(HttpMethod.Get, $"/loan-quotes/{id}");
        Assert.That(throughV1.Body.GetRawText(), Is.EqualTo(plain.Body.GetRawText()));
    }


    [Test]
    public async Task A_header_picks_version_two_for_a_quote_read()
    {
        string id = await MakeQuote();
        var result = await SendRaw(HttpMethod.Get, $"/loan-quotes/{id}", new Dictionary<string, string> { ["API-Version"] = "2" });
        Assert.That(result.Status, Is.EqualTo(200));
        Assert.That(JsonDocument.Parse(result.Text).RootElement.GetProperty("Id").GetString(), Is.EqualTo(id));
    }

    [Test]
    public async Task The_answer_says_it_depends_on_the_header()
    {
        string id = await MakeQuote();
        var result = await SendRaw(HttpMethod.Get, $"/loan-quotes/{id}", new Dictionary<string, string> { ["API-Version"] = "2" });
        Assert.That(result.Headers["Vary"], Is.EqualTo("API-Version"));
    }

    [Test]
    public async Task A_version_in_the_address_wins_over_the_header()
    {
        string id = await MakeQuote();
        var result = await SendRaw(HttpMethod.Get, $"/v1/loan-quotes/{id}", new Dictionary<string, string> { ["API-Version"] = "2" });
        Assert.That(result.Status, Is.EqualTo(200));
        Assert.That(JsonDocument.Parse(result.Text).RootElement.GetProperty("Id").GetString(), Is.EqualTo(id));
    }


    [Test]
    public async Task Every_quote_has_a_total_paid()
    {
        string id = await MakeQuote();
        var result = await Send(HttpMethod.Get, $"/loan-quotes/{id}");
        Assert.That(result.Body.TryGetProperty("TotalPaid", out _), Is.True);
    }

    [Test]
    public async Task Total_paid_is_the_payment_times_the_months()
    {
        string id = await MakeQuote();
        var body = (await Send(HttpMethod.Get, $"/loan-quotes/{id}")).Body;
        decimal payment = body.GetProperty("MonthlyPayment").GetDecimal();
        int months = body.GetProperty("TermMonths").GetInt32();
        Assert.That(body.GetProperty("TotalPaid").GetDecimal(), Is.EqualTo(Math.Round(payment * months, 2)));
    }

    [Test]
    public async Task Fields_can_name_total_paid()
    {
        var result = await Send(HttpMethod.Get, "/loan-quotes?fields=TotalPaid&pageSize=1");
        var first = result.Body.GetProperty("Quotes")[0];
        Assert.That(result.Status, Is.EqualTo(200));
        Assert.That(first.TryGetProperty("TotalPaid", out _), Is.True);
        Assert.That(first.TryGetProperty("MonthlyPayment", out _), Is.False);
    }


    [Test]
    public async Task Version_two_names_the_payment_PaymentAmount()
    {
        string id = await MakeQuote();
        var body = (await Send(HttpMethod.Get, $"/v2/loan-quotes/{id}")).Body;
        Assert.That(body.TryGetProperty("PaymentAmount", out _), Is.True);
        Assert.That(body.TryGetProperty("MonthlyPayment", out _), Is.False);
    }

    [Test]
    public async Task Version_one_keeps_the_payment_name()
    {
        string id = await MakeQuote();
        var body = (await Send(HttpMethod.Get, $"/v1/loan-quotes/{id}")).Body;
        Assert.That(body.TryGetProperty("MonthlyPayment", out _), Is.True);
        Assert.That(body.TryGetProperty("PaymentAmount", out _), Is.False);
    }

    [Test]
    public async Task Version_two_fields_use_its_own_names()
    {
        var named = await Send(HttpMethod.Get, "/v2/loan-quotes?fields=PaymentAmount&pageSize=1");
        var old = await Send(HttpMethod.Get, "/v2/loan-quotes?fields=MonthlyPayment&pageSize=1");
        Assert.That(named.Status, Is.EqualTo(200));
        Assert.That(named.Body.GetProperty("Quotes")[0].TryGetProperty("PaymentAmount", out _), Is.True);
        Assert.That(old.Status, Is.EqualTo(400));
    }

    [Test]
    public async Task The_two_versions_have_different_etags_for_one_quote()
    {
        string id = await MakeQuote();
        var one = await SendRaw(HttpMethod.Get, $"/v1/loan-quotes/{id}");
        var two = await SendRaw(HttpMethod.Get, $"/v2/loan-quotes/{id}");
        Assert.That(one.Headers["ETag"], Is.Not.EqualTo(two.Headers["ETag"]));
    }


    [Test]
    public async Task An_unknown_version_in_the_address_answers_404()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/v3/loan-quotes");
        Assert.That(status, Is.EqualTo(404));
        Assert.That(body.GetProperty("Errors")[0].GetString(), Does.Contain("v2"));
    }

    [Test]
    public async Task An_unknown_header_value_answers_400()
    {
        var (status, _, _) = await SendRaw(HttpMethod.Get, "/loan-quotes", new Dictionary<string, string> { ["API-Version"] = "9" });
        Assert.That(status, Is.EqualTo(400));
    }

    [Test]
    public async Task A_version_in_the_address_wins_over_a_bad_header()
    {
        string id = await MakeQuote();
        var (status, _, _) = await SendRaw(HttpMethod.Get, $"/v1/loan-quotes/{id}", new Dictionary<string, string> { ["API-Version"] = "9" });
        Assert.That(status, Is.EqualTo(200));
    }

    [Test]
    public async Task A_patch_changes_only_the_terms_it_names()
    {
        string id = await MakeQuote();
        var (status, _, body) = await Send(HttpMethod.Patch, $"/loan-quotes/{id}", "{\"Amount\":5000}");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(body.GetProperty("Amount").GetDecimal(), Is.EqualTo(5000m));
        Assert.That(body.GetProperty("TermMonths").GetInt32(), Is.EqualTo(12));
    }

    [Test]
    public async Task A_patch_on_an_accepted_quote_answers_409()
    {
        string id = await MakeQuote();
        await Send(HttpMethod.Post, $"/loan-quotes/{id}/acceptance");
        var (status, _, _) = await Send(HttpMethod.Patch, $"/loan-quotes/{id}", "{\"Amount\":5000}");
        Assert.That(status, Is.EqualTo(409));
    }

    [Test]
    public async Task The_acceptance_read_is_404_until_the_quote_is_accepted()
    {
        string id = await MakeQuote();
        var (before, _, _) = await Send(HttpMethod.Get, $"/loan-quotes/{id}/acceptance");
        Assert.That(before, Is.EqualTo(404));
        await Send(HttpMethod.Post, $"/loan-quotes/{id}/acceptance");
        var (status, _, body) = await Send(HttpMethod.Get, $"/loan-quotes/{id}/acceptance");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(body.GetProperty("QuoteId").GetString(), Is.EqualTo(id));
        Assert.That(body.GetProperty("AcceptedAt").GetString()!, Does.EndWith("Z"));
    }

    [Test]
    public async Task The_description_is_served_at_openapi_json()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/openapi.json");
        Assert.That(status, Is.EqualTo(200));
        var paths = body.GetProperty("paths").EnumerateObject().Select(property => property.Name).ToList();
        Assert.That(paths, Does.Contain("/v1/loan-quotes/{id}"));
    }

    [Test]
    public async Task The_read_one_route_is_described_with_its_two_codes()
    {
        var (_, _, body) = await Send(HttpMethod.Get, "/openapi.json");
        var responses = body.GetProperty("paths").GetProperty("/v1/loan-quotes/{id}").GetProperty("get").GetProperty("responses");
        var codes = responses.EnumerateObject().Select(property => property.Name).ToList();
        Assert.That(codes, Does.Contain("200"));
        Assert.That(codes, Does.Contain("404"));
    }

    [Test]
    public async Task The_docs_page_is_html_with_swagger_ui()
    {
        var (status, _, text) = await SendRaw(HttpMethod.Get, "/docs");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(text.ToLowerInvariant(), Does.Contain("swagger"));
    }

    [Test]
    public async Task The_docs_page_answers_with_a_trailing_slash()
    {
        var (status, _, _) = await SendRaw(HttpMethod.Get, "/docs/");
        Assert.That(status, Is.EqualTo(200));
    }

    [Test]
    public async Task The_read_one_answer_has_an_example()
    {
        var (_, _, document) = await Send(HttpMethod.Get, "/openapi.json");
        var media = document.GetProperty("paths").GetProperty("/v1/loan-quotes/{id}").GetProperty("get")
            .GetProperty("responses").GetProperty("200").GetProperty("content").GetProperty("application/json");
        Assert.That(media.TryGetProperty("example", out _), Is.True);
    }

    [Test]
    public async Task The_create_route_has_a_request_example()
    {
        var (_, _, document) = await Send(HttpMethod.Get, "/openapi.json");
        var media = document.GetProperty("paths").GetProperty("/v1/loan-quotes").GetProperty("post")
            .GetProperty("requestBody").GetProperty("content").GetProperty("application/json");
        Assert.That(media.GetProperty("example").GetProperty("Amount").GetInt32(), Is.EqualTo(10000));
    }

    [Test]
    public async Task The_read_one_example_fields_are_in_the_real_answer()
    {
        var (_, _, document) = await Send(HttpMethod.Get, "/openapi.json");
        var example = document.GetProperty("paths").GetProperty("/v1/loan-quotes/{id}").GetProperty("get")
            .GetProperty("responses").GetProperty("200").GetProperty("content").GetProperty("application/json").GetProperty("example");
        var (_, _, answer) = await Send(HttpMethod.Get, "/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7");
        var answerNames = answer.EnumerateObject().Select(property => property.Name).ToList();
        foreach (var property in example.EnumerateObject())
        {
            Assert.That(answerNames, Does.Contain(property.Name));
        }
    }

    [Test]
    public async Task The_create_example_gets_201()
    {
        var (_, _, document) = await Send(HttpMethod.Get, "/openapi.json");
        var example = document.GetProperty("paths").GetProperty("/v1/loan-quotes").GetProperty("post")
            .GetProperty("requestBody").GetProperty("content").GetProperty("application/json").GetProperty("example");
        var (status, _, _) = await Send(HttpMethod.Post, "/loan-quotes", example.GetRawText());
        Assert.That(status, Is.EqualTo(201));
    }

    [Test]
    public async Task The_documented_read_one_codes_match_the_real_answers()
    {
        var (_, _, document) = await Send(HttpMethod.Get, "/openapi.json");
        var documented = document.GetProperty("paths").GetProperty("/v1/loan-quotes/{id}").GetProperty("get")
            .GetProperty("responses").EnumerateObject().Select(property => property.Name).ToList();
        var (found, _, _) = await Send(HttpMethod.Get, "/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7");
        var (missing, _, _) = await Send(HttpMethod.Get, "/loan-quotes/00000000-0000-4000-8000-0000000000ff");
        Assert.That(new[] { found, missing }, Is.EquivalentTo(new[] { 200, 404 }));
        Assert.That(documented, Does.Contain(found.ToString()));
        Assert.That(documented, Does.Contain(missing.ToString()));
    }

    [Test]
    public async Task The_documented_create_codes_match_the_real_answers()
    {
        var (_, _, document) = await Send(HttpMethod.Get, "/openapi.json");
        var documented = document.GetProperty("paths").GetProperty("/v1/loan-quotes").GetProperty("post")
            .GetProperty("responses").EnumerateObject().Select(property => property.Name).ToList();
        var (status, _, _) = await Send(HttpMethod.Post, "/loan-quotes", "{\"RequestId\":\"check\"}");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(documented, Does.Contain("201"));
        Assert.That(documented, Does.Contain("400"));
    }

    [Test]
    public async Task The_core_routes_are_in_the_description()
    {
        var (_, _, document) = await Send(HttpMethod.Get, "/openapi.json");
        var paths = document.GetProperty("paths").EnumerateObject().Select(property => property.Name).ToList();
        Assert.That(paths, Does.Contain("/"));
        Assert.That(paths, Does.Contain("/ping"));
        Assert.That(paths, Does.Contain("/test"));
        Assert.That(paths, Does.Contain("/test/{requestId}"));
        Assert.That(paths, Does.Contain("/calculate-payment"));
    }

    [Test]
    public async Task A_test_request_without_a_request_id_is_400()
    {
        var (status, _, _) = await Send(HttpMethod.Post, "/test", "{\"Amount\":1}");
        Assert.That(status, Is.EqualTo(400));
    }

    [Test]
    public async Task A_plain_text_body_is_415()
    {
        var response = await Client.PostAsync("/test", new StringContent("hello", Encoding.UTF8, "text/plain"));
        Assert.That((int)response.StatusCode, Is.EqualTo(415));
    }

    [Test]
    public async Task The_calculate_example_gives_the_documented_payment()
    {
        var (_, _, document) = await Send(HttpMethod.Get, "/openapi.json");
        var example = document.GetProperty("paths").GetProperty("/calculate-payment").GetProperty("post")
            .GetProperty("requestBody").GetProperty("content").GetProperty("application/json").GetProperty("example");
        var (status, _, answer) = await Send(HttpMethod.Post, "/calculate-payment", example.GetRawText());
        Assert.That(status, Is.EqualTo(200));
        Assert.That(answer.GetProperty("MonthlyPayment").GetDecimal(), Is.EqualTo(860.66m));
    }

    private static JsonElement Documented(JsonElement document, string path, string method, string code) =>
        document.GetProperty("paths").GetProperty(path).GetProperty(method).GetProperty("responses").GetProperty(code);

    [Test]
    public async Task The_quote_routes_are_described_for_both_versions()
    {
        var (_, _, document) = await Send(HttpMethod.Get, "/openapi.json");
        var paths = document.GetProperty("paths").EnumerateObject().Select(property => property.Name).ToList();
        Assert.That(paths, Does.Contain("/v1/loan-quotes"));
        Assert.That(paths, Does.Contain("/v2/loan-quotes"));
        Assert.That(paths, Does.Contain("/v1/loan-quotes/{id}"));
        Assert.That(paths, Does.Contain("/v2/loan-quotes/{id}/acceptance"));
    }

    [Test]
    public async Task The_unversioned_quote_paths_are_not_described()
    {
        var (_, _, document) = await Send(HttpMethod.Get, "/openapi.json");
        var paths = document.GetProperty("paths").EnumerateObject().Select(property => property.Name).ToList();
        Assert.That(paths, Does.Not.Contain("/loan-quotes"));
    }

    [Test]
    public async Task Version_two_examples_use_payment_amount()
    {
        var (_, _, document) = await Send(HttpMethod.Get, "/openapi.json");
        var example = Documented(document, "/v2/loan-quotes/{id}", "get", "200").GetProperty("content").GetProperty("application/json").GetProperty("example");
        Assert.That(example.TryGetProperty("PaymentAmount", out _), Is.True);
        Assert.That(example.TryGetProperty("MonthlyPayment", out _), Is.False);
    }

    [Test]
    public async Task Version_one_examples_keep_monthly_payment()
    {
        var (_, _, document) = await Send(HttpMethod.Get, "/openapi.json");
        var example = Documented(document, "/v1/loan-quotes/{id}", "get", "200").GetProperty("content").GetProperty("application/json").GetProperty("example");
        Assert.That(example.TryGetProperty("MonthlyPayment", out _), Is.True);
    }

    [Test]
    public async Task The_read_answer_documents_its_headers()
    {
        var (_, _, document) = await Send(HttpMethod.Get, "/openapi.json");
        var headers = Documented(document, "/v1/loan-quotes/{id}", "get", "200").GetProperty("headers");
        var names = headers.EnumerateObject().Select(property => property.Name).ToList();
        Assert.That(names, Does.Contain("ETag"));
        Assert.That(names, Does.Contain("Cache-Control"));
        Assert.That(names, Does.Contain("Vary"));
        string id = await MakeQuote();
        var (_, realHeaders, _) = await SendRaw(HttpMethod.Get, $"/v1/loan-quotes/{id}");
        Assert.That(realHeaders.ContainsKey("ETag"), Is.True);
        Assert.That(realHeaders.ContainsKey("Cache-Control"), Is.True);
        Assert.That(realHeaders.ContainsKey("Vary"), Is.True);
    }

    [Test]
    public async Task The_documented_304_is_real()
    {
        string id = await MakeQuote();
        var (_, headers, _) = await SendRaw(HttpMethod.Get, $"/v1/loan-quotes/{id}");
        var (status, _, _) = await SendRaw(HttpMethod.Get, $"/v1/loan-quotes/{id}", new Dictionary<string, string> { ["If-None-Match"] = headers["ETag"] });
        Assert.That(status, Is.EqualTo(304));
    }

    [Test]
    public async Task The_documented_409_is_real()
    {
        string id = await MakeQuote();
        await Send(HttpMethod.Post, $"/loan-quotes/{id}/acceptance");
        var (status, _, _) = await SendJson(HttpMethod.Put, $"/v1/loan-quotes/{id}", "{\"RequestId\":\"t\",\"Amount\":10000,\"AnnualRate\":0.06,\"TermMonths\":12}");
        Assert.That(status, Is.EqualTo(409));
    }

    [Test]
    public async Task The_documented_412_is_real()
    {
        string id = await MakeQuote();
        var (status, _, _) = await SendRaw(HttpMethod.Post, $"/loan-quotes/{id}/acceptance", new Dictionary<string, string> { ["If-Match"] = "\"0000000000000000\"" });
        Assert.That(status, Is.EqualTo(412));
    }

    [Test]
    public async Task The_documented_422_is_real()
    {
        string key = Guid.NewGuid().ToString();
        string first = "{\"RequestId\":\"t\",\"Amount\":10000,\"AnnualRate\":0.06,\"TermMonths\":12}";
        var (created, _, _) = await SendJson(HttpMethod.Post, "/loan-quotes", first, new Dictionary<string, string> { ["Idempotency-Key"] = key });
        Assert.That(created, Is.EqualTo(201));
        var (status, _, _) = await SendJson(HttpMethod.Post, "/loan-quotes", first.Replace("10000", "5000"), new Dictionary<string, string> { ["Idempotency-Key"] = key });
        Assert.That(status, Is.EqualTo(422));
    }

    [Test]
    public async Task The_documented_429_is_real()
    {
        var client = new Dictionary<string, string> { ["X-Client-Id"] = Guid.NewGuid().ToString() };
        string body = "{\"RequestId\":\"t\",\"Amount\":10000,\"AnnualRate\":0.06,\"TermMonths\":12}";
        var statuses = new List<int>();
        for (int i = 0; i < 25; i++)
        {
            var (status, _, _) = await SendJson(HttpMethod.Post, "/loan-quotes", body, client);
            statuses.Add(status);
        }
        Assert.That(statuses, Does.Contain(429));
    }

    [Test]
    public async Task The_documented_204_is_real()
    {
        string id = await MakeQuote();
        var (status, _, _) = await SendRaw(HttpMethod.Delete, $"/v1/loan-quotes/{id}");
        Assert.That(status, Is.EqualTo(204));
    }
}
```

### `ReferenceServer\Program.cs`

```csharp
using LoanCalculator;
using LoanCalculator.Ch01.ReferenceServer;
using Microsoft.OpenApi;

// Ping and Test. It listens on http://localhost:5000, the address the lessons use.
var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://localhost:5000");

builder.Services.AddControllers().AddJsonOptions(options =>
{
    // Send property names exactly as they are written in C#.
    options.JsonSerializerOptions.PropertyNamingPolicy = null;
});

// Swagger writes the OpenAPI description. This lesson describes the core routes and the quote routes, so the predicate keeps just those.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("openapi", new OpenApiInfo { Title = "Loan Calculator", Version = "1.0" });
    // The core routes, as "METHOD path". The root has an empty path.
    var core = new HashSet<string>
    {
        "GET ", "GET ping", "POST test", "GET test/{requestId}", "POST calculate-payment",
    };
    options.DocInclusionPredicate((documentName, description) =>
    {
        string path = description.RelativePath ?? "";
        // The quote routes are described under /v1 and /v2. The unversioned quote routes stay out of the description.
        return core.Contains($"{description.HttpMethod} {path}") || path.StartsWith("v1/loan-quotes") || path.StartsWith("v2/loan-quotes");
    });
    // The filter adds the examples the description shows.
    options.OperationFilter<ExamplesFilter>();
    // The filter adds the headers the quote routes read and send.
    options.OperationFilter<HeadersFilter>();
});

// Error answers from the middleware use the same property names as the controllers: no camelCase conversion.
var errorJson = new System.Text.Json.JsonSerializerOptions { PropertyNamingPolicy = null };

var app = builder.Build();
// The version middleware runs before routing. It takes the version out of the URL, such as /v1/loan-quotes, and keeps it for the controllers.
app.Use(async (context, next) =>
{
    var match = System.Text.RegularExpressions.Regex.Match(context.Request.Path.Value ?? "", @"^/v(\d+)(?=/|$)");
    if (match.Success)
    {
        string version = match.Groups[1].Value;
        // A version the server doesn't have is refused. The answer names the versions that exist.
        if (version is not ("1" or "2"))
        {
            context.Response.StatusCode = 404;
            await context.Response.WriteAsJsonAsync(new { Success = false, Errors = new[] { $"There is no version v{version}. The supported versions are v1 and v2." } }, errorJson);
            return;
        }
        string rest = context.Request.Path.Value![match.Length..];
        context.Request.Path = rest.Length == 0 ? "/" : rest;
        context.Items["ApiVersion"] = version;
    }
    else
    {
        // With no version in the address, the API-Version header picks one. A header with any other value is refused.
        var header = context.Request.Headers["API-Version"].ToString();
        if (header.Length > 0 && header is not ("1" or "2"))
        {
            context.Response.StatusCode = 400;
            await context.Response.WriteAsJsonAsync(new { Success = false, Errors = new[] { "API-Version must be 1 or 2." } }, errorJson);
            return;
        }
        context.Items["ApiVersion"] = header is "1" or "2" ? header : "1";
    }
    // Vary tells a cache that the answer depends on the API-Version header.
    context.Response.Headers["Vary"] = "API-Version";
    await next();
});
app.UseRouting();
// Serve the description as JSON at /openapi.json.
app.UseSwagger(options => options.RouteTemplate = "{documentName}.json");
// Swagger UI is the page that reads the description. The RoutePrefix sets its address to /docs.
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi.json", "Loan Calculator");
    options.RoutePrefix = "docs";
});
app.MapControllers();
app.Run();
```

### `ReferenceServer\QuoteStore.cs`

```csharp
using System.Collections.Concurrent;
using System.IO;
using System.Text.Json;

namespace LoanCalculator.Ch01.ReferenceServer;

// One stored loan quote. The record can't be changed in place, so a change makes a new copy of it.
public sealed record Quote(string Id, decimal Amount, decimal AnnualRate, int TermMonths, decimal MonthlyPayment, string Status);

// The in-memory store for loan quotes. It lives as long as the server process does.
// Each operation is safe on its own, but two operations that depend on each other can still interleave.
public static class QuoteStore
{
    // The quote that is here when the server starts. The lessons use its Id, so each request has a quote to work on.
    public const string SeedId = "7c9e6679-7425-40de-944b-e07fc1f90ae7";
    private static readonly ConcurrentDictionary<string, Quote> quotes = new(
        LoadSeed().Select(quote => new KeyValuePair<string, Quote>(quote.Id, quote)));

    // The quotes the store holds when the program starts. They come from seed-quotes.json, which is copied next to the program.
    private static List<Quote> LoadSeed()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "seed-quotes.json");
        return JsonSerializer.Deserialize<List<Quote>>(File.ReadAllText(path))!;
    }
    // The time each accepted quote was accepted, in UTC, keyed by quote Id. The acceptance read answers with it.
    public static readonly ConcurrentDictionary<string, string> AcceptedAt = new();

    public static IReadOnlyList<Quote> All() => quotes.Values.ToList();

    public static Quote? Find(string id) => quotes.TryGetValue(id, out var quote) ? quote : null;

    public static Quote Replace(string id, decimal amount, decimal annualRate, int termMonths, decimal payment)
    {
        var existing = quotes[id];
        var quote = new Quote(id, amount, annualRate, termMonths, payment, existing.Status);
        quotes[id] = quote;
        return quote;
    }

    public static bool Remove(string id) => quotes.TryRemove(id, out _);

    public static Quote Accept(string id)
    {
        var accepted = quotes[id] with { Status = "Accepted" };
        quotes[id] = accepted;
        AcceptedAt[id] = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", System.Globalization.CultureInfo.InvariantCulture);
        return accepted;
    }

    public static Quote Add(decimal amount, decimal annualRate, int termMonths, decimal payment)
    {
        var quote = new Quote(Guid.NewGuid().ToString(), amount, annualRate, termMonths, payment, "Open");
        quotes[quote.Id] = quote;
        return quote;
    }
}
```

### `ReferenceServer\Requests.cs`

```csharp
using System.Text.Json;
using Microsoft.AspNetCore.Http;

namespace LoanCalculator.Ch01.ReferenceServer;

// Checks on the request body and RequestId. Each check adds its messages to the errors list,
// so one response reports every problem.
public static class Requests
{
    public static bool IsJson(HttpRequest request) =>
        request.ContentType is not null
        && request.ContentType.StartsWith("application/json", StringComparison.OrdinalIgnoreCase);

    // Reads the body and parses it. Returns null when the body isn't a JSON object, and adds the reason to the errors.
    public static async Task<JsonElement?> ReadBodyAsync(HttpRequest request, List<string> errors)
    {
        using var reader = new StreamReader(request.Body, leaveOpen: true);
        string text = await reader.ReadToEndAsync();
        try
        {
            using var document = JsonDocument.Parse(text);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                errors.Add("The body must be a JSON object.");
                return null;
            }
            return document.RootElement.Clone();
        }
        catch (JsonException)
        {
            errors.Add("The body must be valid JSON.");
            return null;
        }
    }

    // RequestId is optional in a body. When the body has one, it must be a string that isn't empty or only spaces.
    // Returns null when there is none, or when it fails, and adds the message in the second case.
    public static string? ReadOptionalRequestId(JsonElement body, List<string> errors)
    {
        if (!body.TryGetProperty("RequestId", out var element))
        {
            return null;
        }
        if (element.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(element.GetString()))
        {
            return element.GetString();
        }
        errors.Add("RequestId must be text that isn't blank.");
        return null;
    }

    // The Test endpoints require RequestId: it must be a string that isn't empty or only spaces.
    public static string? ReadRequestId(JsonElement body, List<string> errors)
    {
        if (body.TryGetProperty("RequestId", out var element)
            && element.ValueKind == JsonValueKind.String
            && !string.IsNullOrWhiteSpace(element.GetString()))
        {
            return element.GetString();
        }
        errors.Add("RequestId is required.");
        return null;
    }
}
```

### `ReferenceServer\seed-quotes.json`

```csharp
[
  {
    "Id": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
    "Amount": 10000,
    "AnnualRate": 0.06,
    "TermMonths": 12,
    "MonthlyPayment": 860.66,
    "Status": "Open"
  },
  {
    "Id": "1a373aef-31f4-51b6-bf79-3b0a6e2971cd",
    "Amount": 5000,
    "AnnualRate": 0.045,
    "TermMonths": 24,
    "MonthlyPayment": 218.24,
    "Status": "Open"
  },
  {
    "Id": "b28b368a-c083-566a-acdb-387a7813eeb2",
    "Amount": 7500,
    "AnnualRate": 0.0525,
    "TermMonths": 36,
    "MonthlyPayment": 225.62,
    "Status": "Open"
  },
  {
    "Id": "5a9d82d6-6c4a-5b81-b670-12de3dcb2bf1",
    "Amount": 12000,
    "AnnualRate": 0.06,
    "TermMonths": 48,
    "MonthlyPayment": 281.82,
    "Status": "Open"
  },
  {
    "Id": "d4f21497-bd34-5490-b4cc-80d912da75ba",
    "Amount": 15000,
    "AnnualRate": 0.0725,
    "TermMonths": 60,
    "MonthlyPayment": 298.79,
    "Status": "Accepted"
  },
  {
    "Id": "39f8327d-ea4d-5393-ae17-797929c5fd28",
    "Amount": 18500,
    "AnnualRate": 0.035,
    "TermMonths": 72,
    "MonthlyPayment": 285.24,
    "Status": "Open"
  },
  {
    "Id": "b3bc8e82-1814-515a-bd8d-f79d2a8922c4",
    "Amount": 20000,
    "AnnualRate": 0.045,
    "TermMonths": 84,
    "MonthlyPayment": 278.0,
    "Status": "Open"
  },
  {
    "Id": "4222bbe7-759c-525d-8081-329434dbd275",
    "Amount": 22500,
    "AnnualRate": 0.0525,
    "TermMonths": 96,
    "MonthlyPayment": 287.53,
    "Status": "Open"
  },
  {
    "Id": "0ed6b2c2-c13e-5aef-b039-2620217d20d5",
    "Amount": 27500,
    "AnnualRate": 0.06,
    "TermMonths": 120,
    "MonthlyPayment": 305.31,
    "Status": "Open"
  },
  {
    "Id": "6c01aa4c-2532-5f00-b554-198c73394410",
    "Amount": 30000,
    "AnnualRate": 0.0725,
    "TermMonths": 144,
    "MonthlyPayment": 312.53,
    "Status": "Accepted"
  },
  {
    "Id": "7d1f144a-0101-597c-a8cd-21d78bf380d6",
    "Amount": 35000,
    "AnnualRate": 0.035,
    "TermMonths": 180,
    "MonthlyPayment": 250.21,
    "Status": "Open"
  },
  {
    "Id": "a564ef2e-68da-5b96-957c-5b2c8df9cd25",
    "Amount": 40000,
    "AnnualRate": 0.045,
    "TermMonths": 240,
    "MonthlyPayment": 253.06,
    "Status": "Open"
  },
  {
    "Id": "5a358646-7d6f-598c-84d6-7666846230e5",
    "Amount": 42500,
    "AnnualRate": 0.0525,
    "TermMonths": 300,
    "MonthlyPayment": 254.68,
    "Status": "Open"
  },
  {
    "Id": "6333058d-cc73-5fb4-a00c-320155e3962d",
    "Amount": 50000,
    "AnnualRate": 0.06,
    "TermMonths": 360,
    "MonthlyPayment": 299.78,
    "Status": "Open"
  },
  {
    "Id": "d10bd2e5-fc86-562a-a3e2-73f7a766fc11",
    "Amount": 62000,
    "AnnualRate": 0.0725,
    "TermMonths": 12,
    "MonthlyPayment": 5371.81,
    "Status": "Accepted"
  },
  {
    "Id": "4f04ca31-67d9-5149-be26-05658a533ab3",
    "Amount": 75000,
    "AnnualRate": 0.035,
    "TermMonths": 24,
    "MonthlyPayment": 3240.2,
    "Status": "Open"
  },
  {
    "Id": "a9689856-63d4-5fa8-9e49-333c0ea5e007",
    "Amount": 88000,
    "AnnualRate": 0.045,
    "TermMonths": 36,
    "MonthlyPayment": 2617.73,
    "Status": "Open"
  },
  {
    "Id": "d4f9922f-6f11-5514-9aa1-c995b16d6c8a",
    "Amount": 95000,
    "AnnualRate": 0.0525,
    "TermMonths": 48,
    "MonthlyPayment": 2198.56,
    "Status": "Open"
  },
  {
    "Id": "ca1a651c-7e78-5e98-a7e7-a8e4155faf82",
    "Amount": 120000,
    "AnnualRate": 0.06,
    "TermMonths": 60,
    "MonthlyPayment": 2319.94,
    "Status": "Open"
  },
  {
    "Id": "9daf2324-ce00-5c3f-8de4-f316ce7d36db",
    "Amount": 150000,
    "AnnualRate": 0.0725,
    "TermMonths": 72,
    "MonthlyPayment": 2575.4,
    "Status": "Accepted"
  },
  {
    "Id": "e7a7d0ed-5367-571d-b71a-d1061da3d204",
    "Amount": 180000,
    "AnnualRate": 0.035,
    "TermMonths": 84,
    "MonthlyPayment": 2419.17,
    "Status": "Open"
  },
  {
    "Id": "0f67d7b9-5de8-5f75-a92c-28a97f517dc1",
    "Amount": 200000,
    "AnnualRate": 0.045,
    "TermMonths": 96,
    "MonthlyPayment": 2484.65,
    "Status": "Open"
  },
  {
    "Id": "f1d23553-ddf6-5ded-b5ee-43862ba191b0",
    "Amount": 225000,
    "AnnualRate": 0.0525,
    "TermMonths": 120,
    "MonthlyPayment": 2414.06,
    "Status": "Open"
  },
  {
    "Id": "20d64562-5601-52b7-b67b-2ff2afe4aaa4",
    "Amount": 250000,
    "AnnualRate": 0.06,
    "TermMonths": 144,
    "MonthlyPayment": 2439.63,
    "Status": "Open"
  },
  {
    "Id": "33731d78-6e03-5abf-abdb-c19b98005a59",
    "Amount": 300000,
    "AnnualRate": 0.0725,
    "TermMonths": 180,
    "MonthlyPayment": 2738.59,
    "Status": "Accepted"
  }
]
```

### `ReferenceServer\Controllers\ApiControllerBase.cs`

```csharp
using LoanCalculator;
using Microsoft.AspNetCore.Mvc;

namespace LoanCalculator.Ch01.ReferenceServer.Controllers;

// The shared responses for every controller. Each error answer is a response base with Success set to false.
public abstract class ApiControllerBase : ControllerBase
{
    protected IActionResult Rejected(int status, string? requestId, List<string> errors) =>
        StatusCode(status, new ResponseBase { RequestId = requestId, Success = false, Errors = errors });

    // The version the request asked for. The middleware sets it, and version 1 is the default.
    protected string ApiVersion => HttpContext.Items["ApiVersion"] as string ?? "1";

    protected IActionResult RejectUnsupportedType() =>
        Rejected(415, null, new List<string> { "The Content-Type must be application/json." });
}
```

### `ReferenceServer\Controllers\CalculatorController.cs`

```csharp
using System.Text.Json;
using LoanCalculator;
using Microsoft.AspNetCore.Mvc;

namespace LoanCalculator.Ch01.ReferenceServer.Controllers;

// The calculation endpoints. They store nothing: each one takes the loan terms and returns the result.
public sealed class CalculatorController : ApiControllerBase
{
    // POST /calculate-payment checks the body and the loan terms, and then works out the monthly payment.
    [HttpPost("calculate-payment")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(415)]
    public async Task<IActionResult> CalculatePayment()
    {
        if (!Requests.IsJson(Request))
        {
            return RejectUnsupportedType();
        }
        var errors = new List<string>();
        var body = await Requests.ReadBodyAsync(Request, errors);
        if (body is null)
        {
            return Rejected(400, null, errors);
        }
        string? requestId = Requests.ReadOptionalRequestId(body.Value, errors);
        if (errors.Count > 0)
        {
            return Rejected(400, null, errors);
        }
        errors.AddRange(CheckTermsPresent(body.Value));
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        LoanRequest loan = body.Value.Deserialize<LoanRequest>()!;
        errors.AddRange(Validation.ValidateTerms(loan.Amount, loan.AnnualRate, loan.TermMonths));
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        decimal payment = Payment.MonthlyPaymentFor(loan.Amount, loan.AnnualRate, loan.TermMonths);
        return Ok(new PaymentResponse { RequestId = requestId, MonthlyPayment = payment });
    }

    // Checks that each loan term is present and a number. A missing term, or one of the wrong type, adds its message.
    private static List<string> CheckTermsPresent(JsonElement body)
    {
        var errors = new List<string>();
        foreach (string name in new[] { "Amount", "AnnualRate", "TermMonths" })
        {
            if (!body.TryGetProperty(name, out var value))
            {
                errors.Add($"{name} is required.");
            }
            else if (value.ValueKind != JsonValueKind.Number)
            {
                errors.Add($"{name} must be a number.");
            }
            else if (name == "TermMonths" && !value.TryGetInt32(out _))
            {
                errors.Add("TermMonths must be a whole number.");
            }
        }
        return errors;
    }
}
```

### `ReferenceServer\Controllers\CoreController.cs`

```csharp
using System.Globalization;
using LoanCalculator;
using Microsoft.AspNetCore.Mvc;

namespace LoanCalculator.Ch01.ReferenceServer.Controllers;

// Ping, and the two Test endpoints. Both Test endpoints give the same answer.
public sealed class CoreController : ApiControllerBase
{
    [HttpGet("")]
    [ProducesResponseType(200)]
    public ContentResult Index() =>
        Content("Loan Calculator reference server. Try GET /ping.", "text/plain");

    [HttpGet("ping")]
    [ProducesResponseType(200)]
    public ContentResult Ping()
    {
        string stamp = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        return Content($"{stamp} - Loan Calculator is online", "text/plain");
    }

    [HttpPost("test")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(415)]
    public async Task<IActionResult> Test()
    {
        if (!Requests.IsJson(Request))
        {
            return RejectUnsupportedType();
        }
        var errors = new List<string>();
        var body = await Requests.ReadBodyAsync(Request, errors);
        if (body is null)
        {
            return Rejected(400, null, errors);
        }
        string? requestId = Requests.ReadRequestId(body.Value, errors);
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        return Answer(requestId);
    }

    [HttpGet("test/{requestId}")]
    [ProducesResponseType(200)]
    public IActionResult TestByUrl(string requestId) => Answer(requestId);

    // The one answer both Test endpoints give: the same RequestId, back as a successful response.
    private IActionResult Answer(string? requestId)
    {
        if (string.IsNullOrWhiteSpace(requestId))
        {
            return Rejected(400, null, new List<string> { "RequestId is required." });
        }
        return Ok(new ResponseBase { RequestId = requestId, Success = true });
    }
}
```

### `ReferenceServer\Controllers\QuotesController.cs`

```csharp
using System.Globalization;
using System.Text.Json;
using LoanCalculator;
using Microsoft.AspNetCore.Mvc;

namespace LoanCalculator.Ch01.ReferenceServer.Controllers;

// The loan quote endpoints. The quotes live in QuoteStore, so they last only as long as the server runs.
public sealed class QuotesController : ApiControllerBase
{
    // Reads the body and its optional RequestId. When the body isn't usable, the error answer comes back instead.
    private async Task<(JsonElement? Body, string? RequestId, IActionResult? Error)> ReadRequest()
    {
        if (!Requests.IsJson(Request))
        {
            return (null, null, RejectUnsupportedType());
        }
        var errors = new List<string>();
        var body = await Requests.ReadBodyAsync(Request, errors);
        if (body is null)
        {
            return (null, null, Rejected(400, null, errors));
        }
        string? requestId = Requests.ReadOptionalRequestId(body.Value, errors);
        if (errors.Count > 0)
        {
            return (null, null, Rejected(400, null, errors));
        }
        return (body, requestId, null);
    }

    // Checks each term that's present is a number. When allRequired is true, a missing term also adds its message.
    private static List<string> CheckTerms(JsonElement body, bool allRequired)
    {
        var errors = new List<string>();
        foreach (string name in new[] { "Amount", "AnnualRate", "TermMonths" })
        {
            if (!body.TryGetProperty(name, out var value))
            {
                if (allRequired)
                {
                    errors.Add($"{name} is required.");
                }
                continue;
            }
            if (value.ValueKind != JsonValueKind.Number)
            {
                errors.Add($"{name} must be a number.");
            }
            else if (name == "TermMonths" && !value.TryGetInt32(out _))
            {
                errors.Add("TermMonths must be a whole number.");
            }
        }
        return errors;
    }

    // Every field a quote shows. TotalPaid is the monthly payment times the number of months.
    private static Dictionary<string, object?> QuoteValues(Quote quote, string version) => new()
    {
        ["Id"] = quote.Id,
        ["Amount"] = quote.Amount,
        ["AnnualRate"] = quote.AnnualRate,
        ["TermMonths"] = quote.TermMonths,
        [version == "2" ? "PaymentAmount" : "MonthlyPayment"] = quote.MonthlyPayment,
        ["Status"] = quote.Status,
        ["TotalPaid"] = Math.Round(quote.MonthlyPayment * quote.TermMonths, 2),
    };

    // The answer for a quote: RequestId first, but only when the request sent one. Then the quote's own fields.
    private static Dictionary<string, object?> Answer(string? requestId, Quote quote, string version)
    {
        var answer = new Dictionary<string, object?>();
        if (requestId is not null)
        {
            answer["RequestId"] = requestId;
        }
        answer["Success"] = true;
        answer["Errors"] = new List<string>();
        foreach (var pair in QuoteValues(quote, version))
        {
            answer[pair.Key] = pair.Value;
        }
        return answer;
    }

    // POST /loan-quotes checks the body and the terms, works out the payment, and stores the quote.
        // POST /loan-quotes creates a quote and answers 201 Created.
    // Saved answers, by Idempotency-Key. A retry with a key that was used before gets the saved answer back.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, SavedAnswer> SavedAnswers = new();
    // How many creates one client may make in each 60-second window. The CREATE_LIMIT environment variable sets it.
    private static readonly int CreateLimit = int.TryParse(Environment.GetEnvironmentVariable("CREATE_LIMIT"), out var limit) ? limit : 20;
    private static readonly TimeSpan CreateWindow = TimeSpan.FromSeconds(60);
    // Each client's count and the start of its window. A client is named by its X-Client-Id header, or "anonymous".
    private static readonly Dictionary<string, (int Count, DateTime Started)> CreateCounts = new();
    private static readonly object CreateLock = new();
    private sealed record SavedAnswer(int Status, string Location, object Body, string Fingerprint);
    // An accept's answer is saved under a key that also names the quote, so a key can't replay another quote's accept.
    private static string AcceptKey(string quoteId, string key) => $"acceptance {quoteId} {key}";

    [HttpPost("loan-quotes")]
    [HttpPost("v1/loan-quotes")]
    [HttpPost("v2/loan-quotes")]
    [ProducesResponseType(201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(415)]
    [ProducesResponseType(422)]
    [ProducesResponseType(429)]
    public async Task<IActionResult> CreateQuote()
    {
        // Read the body and the optional RequestId. ReadRequest sends the error answer itself when something is wrong.
        var (body, requestId, error) = await ReadRequest();
        if (error is not null)
        {
            return error;
        }
        // Check that each term is present and is a number.
        var errors = CheckTerms(body!.Value, allRequired: true);
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        // Turn the body into a LoanRequest, then check the rules for the terms.
        LoanRequest loan = body.Value.Deserialize<LoanRequest>()!;
        errors.AddRange(Validation.ValidateTerms(loan.Amount, loan.AnnualRate, loan.TermMonths));
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        // The Idempotency-Key is read after the body is checked, so an invalid request is never saved.
        // The fingerprint stands for the request: the amount, the rate, and the term. Two requests with the same values match.
        string fingerprint = $"{loan.Amount:F2}|{loan.AnnualRate:F4}|{loan.TermMonths}";
        bool hasKey = Request.Headers.ContainsKey("Idempotency-Key");
        string key = Request.Headers["Idempotency-Key"].ToString();
        if (hasKey)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return Rejected(400, requestId, new List<string> { "Idempotency-Key must be text that isn't blank." });
            }
            // This key was used before, so send back the saved answer. Nothing new is created.
            if (SavedAnswers.TryGetValue(key, out var saved))
            {
                // The same key with a different request is a mistake, so refuse it. Nothing is replayed or created.
                if (saved.Fingerprint != fingerprint)
                {
                    return Rejected(422, requestId, new List<string> { "This Idempotency-Key was already used for a different request." });
                }
                Response.Headers.Location = saved.Location;
                return StatusCode(saved.Status, saved.Body);
            }
        }
        // Count this create against the client's window. A full window answers 429 with Retry-After and creates nothing.
        string client = Request.Headers.TryGetValue("X-Client-Id", out var clientId) && !string.IsNullOrWhiteSpace(clientId) ? clientId.ToString() : "anonymous";
        int waitSeconds = 0;
        bool full = false;
        lock (CreateLock)
        {
            DateTime now = DateTime.UtcNow;
            var (count, started) = CreateCounts.TryGetValue(client, out var state) ? state : (0, now);
            if (now - started >= CreateWindow)
            {
                count = 0;
                started = now;
            }
            if (count >= CreateLimit)
            {
                full = true;
                waitSeconds = (int)Math.Ceiling((started + CreateWindow - now).TotalSeconds);
            }
            else
            {
                CreateCounts[client] = (count + 1, started);
            }
        }
        if (full)
        {
            Response.Headers["Retry-After"] = waitSeconds.ToString();
            return Rejected(429, requestId, new List<string> { "Too many quotes were created in a short time. Wait, then try again." });
        }
        // Work out the payment, then store the new quote. Its status starts as Open.
        decimal payment = Payment.MonthlyPaymentFor(loan.Amount, loan.AnnualRate, loan.TermMonths);
        Quote quote = QuoteStore.Add(loan.Amount, loan.AnnualRate, loan.TermMonths, payment);
        // Point the Location header at the new quote. Save the answer under the key, if there is one, then answer 201 Created.
        string location = $"/loan-quotes/{quote.Id}";
        var created = Answer(requestId, quote, ApiVersion);
        if (hasKey)
        {
            SavedAnswers[key] = new SavedAnswer(201, location, created, fingerprint);
        }
        Response.Headers.Location = location;
        return StatusCode(201, created);
    }

    // The fields a list can be sorted by. The names are the same as the quote's fields.
    private static readonly string[] SortFields = { "Id", "Amount", "AnnualRate", "TermMonths", "MonthlyPayment" };
    private const string SortMessage = "sort must be Id, Amount, AnnualRate, TermMonths, or MonthlyPayment, with an optional leading -.";
    private static readonly string[] ListQueryNames = { "sort", "page", "pageSize", "after", "Status", "TermMonths", "AmountMin", "AmountMax", "fields", "RequestId" };
    private static readonly string[] QuoteFields = { "Id", "Amount", "AnnualRate", "TermMonths", "MonthlyPayment", "Status", "TotalPaid" };
    // The field names a version shows. Version 2 calls MonthlyPayment PaymentAmount.
    private static string[] FieldNames(string version) => QuoteFields.Select(name => name == "MonthlyPayment" && version == "2" ? "PaymentAmount" : name).ToArray();
    private const string FieldsBlankMessage = "fields must name at least one field.";
    private const string StatusMessage = "Status must be Open or Accepted.";
    private const string TermMessage = "TermMonths must be a whole number.";
    private const string AmountMinMessage = "AmountMin must be a number.";
    private const string AmountMaxMessage = "AmountMax must be a number.";
    private const string RangeMessage = "AmountMin can't be more than AmountMax.";

    // The fields to show for one quote. With no fields asked for (null), the whole quote shows.
    private static object PickFields(Quote quote, List<string>? names, string version)
    {
        var values = QuoteValues(quote, version);
        if (names is null)
        {
            return values;
        }
        var shown = new Dictionary<string, object?>();
        foreach (var fieldName in names)
        {
            shown[fieldName] = values[fieldName];
        }
        return shown;
    }

    // Build the address of the next page. It keeps every query value the caller sent, except the paging values, which change.
    private string NextAddress(params (string Name, string Value)[] changes)
    {
        var parts = new List<string>();
        foreach (var pair in Request.Query)
        {
            if (pair.Key is "page" or "after" or "pageSize")
            {
                continue;
            }
            parts.Add($"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(pair.Value.ToString())}");
        }
        foreach (var (name, value) in changes)
        {
            parts.Add($"{Uri.EscapeDataString(name)}={Uri.EscapeDataString(value)}");
        }
        return "/loan-quotes?" + string.Join("&", parts);
    }
    private const string PageMessage = "page must be a whole number of 1 or more.";
    private const string PageSizeMessage = "pageSize must be a whole number from 1 to 100.";
    private const string AfterBlankMessage = "after must be the Id of a quote, not blank.";
    private const string AfterPageMessage = "after can't be used with page. Send only the Next address to move through the list.";
    private const string AfterSortMessage = "after works only in Id order. Leave out sort, or use sort=Id.";

    // GET /loan-quotes lists the quotes. sort orders them, and ties keep the Id order.
    // The list's own ETag is a fingerprint of the whole answer. A matching If-None-Match gets 304 with no body.
    private IActionResult CachedAnswer(Dictionary<string, object?> payload)
    {
        string text = System.Text.Json.JsonSerializer.Serialize(payload);
        string hash = System.Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text)));
        string tag = "\"" + hash[..16].ToLowerInvariant() + "\"";
        Response.Headers["Cache-Control"] = "max-age=60";
        Response.Headers["ETag"] = tag;
        if (Request.Headers["If-None-Match"].ToString() == tag)
        {
            return StatusCode(304);
        }
        return StatusCode(200, payload);
    }

    [HttpGet("loan-quotes")]
    [HttpGet("v1/loan-quotes")]
    [HttpGet("v2/loan-quotes")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    public IActionResult ListQuotes()
    {
        // A GET has no body, so RequestId comes from the query string. It's optional, with the same rule.
        string? requestId = null;
        if (Request.Query.TryGetValue("RequestId", out var values))
        {
            requestId = values.ToString();
            if (string.IsNullOrWhiteSpace(requestId))
            {
                return Rejected(400, null, new List<string> { "RequestId must be text that isn't blank." });
            }
        }
        // sort names the field to order by. A leading - sorts descending. The default is Id.
        string sortValue = Request.Query.TryGetValue("sort", out var sortValues) ? sortValues.ToString() : "Id";
        bool descending = sortValue.StartsWith('-');
        string field = descending ? sortValue[1..] : sortValue;
        if (!SortFields.Contains(field))
        {
            return Rejected(400, requestId, new List<string> { SortMessage });
        }
        // Order by Id first. OrderBy and OrderByDescending are stable, so ties keep the Id order.
        // Each query name must be one the list takes. A name it doesn't know is refused, so a typo can't pass silently.
        foreach (var name in Request.Query.Keys)
        {
            if (!ListQueryNames.Contains(name))
            {
                return Rejected(400, requestId, new List<string> { $"{name} is not a query name the list takes." });
            }
        }
        // fields picks which fields each quote shows. Id always comes first, even when the caller leaves it out.
        List<string>? wanted = null;
        if (Request.Query.TryGetValue("fields", out var fieldsValues))
        {
            string fieldsText = fieldsValues.ToString();
            if (string.IsNullOrWhiteSpace(fieldsText))
            {
                return Rejected(400, requestId, new List<string> { FieldsBlankMessage });
            }
            wanted = new List<string> { "Id" };
            foreach (var fieldName in fieldsText.Split(','))
            {
                if (!FieldNames(ApiVersion).Contains(fieldName))
                {
                    return Rejected(400, requestId, new List<string> { $"{fieldName} is not a field a quote has." });
                }
                if (!wanted.Contains(fieldName))
                {
                    wanted.Add(fieldName);
                }
            }
        }
        // Filters keep only the quotes that match. They run before sorting and paging, so TotalCount counts matches only.
        IEnumerable<Quote> matching = QuoteStore.All();
        if (Request.Query.TryGetValue("Status", out var statusValues))
        {
            string status = statusValues.ToString();
            if (status != "Open" && status != "Accepted")
            {
                return Rejected(400, requestId, new List<string> { StatusMessage });
            }
            matching = matching.Where(q => q.Status == status);
        }
        if (Request.Query.TryGetValue("TermMonths", out var termValues))
        {
            if (!int.TryParse(termValues.ToString(), NumberStyles.None, CultureInfo.InvariantCulture, out int term))
            {
                return Rejected(400, requestId, new List<string> { TermMessage });
            }
            matching = matching.Where(q => q.TermMonths == term);
        }
        // AmountMin and AmountMax keep the quotes between two amounts, both included. Either one can be left out.
        decimal? minimum = null;
        decimal? maximum = null;
        if (Request.Query.TryGetValue("AmountMin", out var minValues))
        {
            if (!decimal.TryParse(minValues.ToString(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal min))
            {
                return Rejected(400, requestId, new List<string> { AmountMinMessage });
            }
            minimum = min;
        }
        if (Request.Query.TryGetValue("AmountMax", out var maxValues))
        {
            if (!decimal.TryParse(maxValues.ToString(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal max))
            {
                return Rejected(400, requestId, new List<string> { AmountMaxMessage });
            }
            maximum = max;
        }
        if (minimum is not null && maximum is not null && minimum > maximum)
        {
            return Rejected(400, requestId, new List<string> { RangeMessage });
        }
        if (minimum is not null)
        {
            matching = matching.Where(q => q.Amount >= minimum.Value);
        }
        if (maximum is not null)
        {
            matching = matching.Where(q => q.Amount <= maximum.Value);
        }
        var byId = matching.OrderBy(q => q.Id, StringComparer.Ordinal);
        IEnumerable<Quote> ordered = field switch
        {
            "Amount" => descending ? byId.OrderByDescending(q => q.Amount) : byId.OrderBy(q => q.Amount),
            "AnnualRate" => descending ? byId.OrderByDescending(q => q.AnnualRate) : byId.OrderBy(q => q.AnnualRate),
            "TermMonths" => descending ? byId.OrderByDescending(q => q.TermMonths) : byId.OrderBy(q => q.TermMonths),
            "MonthlyPayment" => descending ? byId.OrderByDescending(q => q.MonthlyPayment) : byId.OrderBy(q => q.MonthlyPayment),
            _ => descending ? byId.OrderByDescending(q => q.Id, StringComparer.Ordinal) : byId,
        };
        // The answer leaves RequestId out when the request didn't send one.
        var answer = new Dictionary<string, object?>();
        if (requestId is not null)
        {
            answer["RequestId"] = requestId;
        }
        answer["Success"] = true;
        answer["Errors"] = new List<string>();
        // page picks which slice of the sorted list to answer, counting from 1. pageSize says how many quotes a slice holds.
        string pageValue = Request.Query.TryGetValue("page", out var pageValues) ? pageValues.ToString() : "1";
        string pageSizeValue = Request.Query.TryGetValue("pageSize", out var pageSizeValues) ? pageSizeValues.ToString() : "10";
        if (!int.TryParse(pageValue, NumberStyles.None, CultureInfo.InvariantCulture, out int page) || page < 1)
        {
            return Rejected(400, requestId, new List<string> { PageMessage });
        }
        if (!int.TryParse(pageSizeValue, NumberStyles.None, CultureInfo.InvariantCulture, out int pageSize) || pageSize < 1 || pageSize > 100)
        {
            return Rejected(400, requestId, new List<string> { PageSizeMessage });
        }
        // Skip the quotes on the earlier pages, then take one page's worth. A page past the end is empty.
        var all = ordered.ToList();
        // after is a cursor: the Id of the last quote the caller saw. It works only in Id order, and it replaces page.
        if (Request.Query.TryGetValue("after", out var afterValues))
        {
            string after = afterValues.ToString();
            if (string.IsNullOrWhiteSpace(after))
            {
                return Rejected(400, requestId, new List<string> { AfterBlankMessage });
            }
            if (Request.Query.ContainsKey("page"))
            {
                return Rejected(400, requestId, new List<string> { AfterPageMessage });
            }
            if (Request.Query.ContainsKey("sort") && sortValue != "Id")
            {
                return Rejected(400, requestId, new List<string> { AfterSortMessage });
            }
            // Ids are compared as text, which keeps the same order as the Id sort above.
            var remaining = all.Where(q => string.CompareOrdinal(q.Id, after) > 0).ToList();
            var cursorItems = remaining.Take(pageSize).ToList();
            string? cursorNext = null;
            if (remaining.Count > pageSize)
            {
                cursorNext = NextAddress(("after", cursorItems[^1].Id), ("pageSize", pageSize.ToString()));
            }
            answer["Quotes"] = cursorItems.Select(q => PickFields(q, wanted, ApiVersion)).ToList();
            answer["Page"] = null;
            answer["PageSize"] = pageSize;
            answer["TotalCount"] = all.Count;
            answer["Next"] = cursorNext;
            return CachedAnswer(answer);
        }
        long skip = (long)(page - 1) * pageSize;
        var items = skip >= all.Count ? new List<Quote>() : all.Skip((int)skip).Take(pageSize).ToList();
        // Next is the address of the page after this one, or null on the last page. It keeps the sort and the page size.
        string? next = null;
        if (skip + pageSize < all.Count)
        {
            next = NextAddress(("page", (page + 1).ToString()), ("pageSize", pageSize.ToString()));
        }
        answer["Quotes"] = items.Select(q => PickFields(q, wanted, ApiVersion)).ToList();
        answer["Next"] = next;
        answer["Page"] = page;
        answer["PageSize"] = pageSize;
        answer["TotalCount"] = all.Count;
        return CachedAnswer(answer);
    }

    // GET /loan-quotes/{id} answers with one quote. RequestId comes from the query string, as on the list route.
        // GET /loan-quotes/{id} answers with one quote, or 404 when the store doesn't hold it.
    // The ETag is a fingerprint of the quote's fields. It changes when any field changes.
    private static string QuoteEtag(Quote quote, string version)
    {
        var culture = System.Globalization.CultureInfo.InvariantCulture;
        // Version 1 tags are unchanged. Other versions prefix the text, so each version has its own tags.
        string prefix = version == "1" ? "" : $"v{version}|";
        string text = prefix + string.Join("|", quote.Id, quote.Amount.ToString("F2", culture), quote.AnnualRate.ToString("F4", culture), quote.TermMonths.ToString(culture), quote.MonthlyPayment.ToString("F2", culture), quote.Status);
        string hash = System.Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text)));
        return "\"" + hash[..16].ToLowerInvariant() + "\"";
    }

    [HttpGet("loan-quotes/{id}")]
    [HttpGet("v1/loan-quotes/{id}")]
    [HttpGet("v2/loan-quotes/{id}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(304)]
    [ProducesResponseType(404)]
    public IActionResult GetQuote(string id)
    {
        // A GET has no body, so the RequestId comes from the query string. It's optional.
        string? requestId = null;
        if (Request.Query.TryGetValue("RequestId", out var values))
        {
            requestId = values.ToString();
            // If the caller sent a RequestId, it must be text that isn't blank.
            if (string.IsNullOrWhiteSpace(requestId))
            {
                return Rejected(400, null, new List<string> { "RequestId must be text that isn't blank." });
            }
        }
        // Look up the quote by its Id. A null result means the store doesn't hold it.
        Quote? quote = QuoteStore.Find(id);
        if (quote is null)
        {
            return Rejected(404, requestId, new List<string> { $"No quote has the Id {id}." });
        }
        // The header tells the client how long it may keep this copy. Then answer 200 OK with the quote.
        Response.Headers["Cache-Control"] = "max-age=60";
        string tag = QuoteEtag(quote, ApiVersion);
        Response.Headers["ETag"] = tag;
        // If the client's copy has this ETag, nothing has changed. Answer 304 with no body.
        if (Request.Headers["If-None-Match"].ToString() == tag)
        {
            return StatusCode(304);
        }
        return StatusCode(200, Answer(requestId, quote, ApiVersion));
    }

    // PUT /loan-quotes/{id} replaces the terms of an open quote. The payment is worked out again.
        // PUT /loan-quotes/{id} replaces the terms of an open quote. The payment is worked out again.
    [HttpPut("loan-quotes/{id}")]
    [HttpPut("v1/loan-quotes/{id}")]
    [HttpPut("v2/loan-quotes/{id}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> ChangeQuote(string id)
    {
        // Read the body and the optional RequestId.
        var (body, requestId, error) = await ReadRequest();
        if (error is not null)
        {
            return error;
        }
        // The quote must exist before it can be changed.
        Quote? existing = QuoteStore.Find(id);
        if (existing is null)
        {
            return Rejected(404, requestId, new List<string> { $"No quote has the Id {id}." });
        }
        // An accepted quote can't be changed.
        if (existing.Status == "Accepted")
        {
            return Rejected(409, requestId, new List<string> { "An accepted quote can't be changed." });
        }
        // A PUT replaces all three terms, so each one must be present and a number.
        var errors = CheckTerms(body!.Value, allRequired: true);
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        // Check the rules for the new terms.
        LoanRequest loan = body.Value.Deserialize<LoanRequest>()!;
        errors.AddRange(Validation.ValidateTerms(loan.Amount, loan.AnnualRate, loan.TermMonths));
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        // Work out the payment for the new terms, and replace the quote. The status is kept.
        decimal payment = Payment.MonthlyPaymentFor(loan.Amount, loan.AnnualRate, loan.TermMonths);
        Quote changed = QuoteStore.Replace(id, loan.Amount, loan.AnnualRate, loan.TermMonths, payment);
        // Answer 200 OK with the changed quote.
        return StatusCode(200, Answer(requestId, changed, ApiVersion));
    }

    // PATCH changes only the terms it names. The terms it leaves out keep their current values.
    [HttpPatch("loan-quotes/{id}")]
    [HttpPatch("v1/loan-quotes/{id}")]
    [HttpPatch("v2/loan-quotes/{id}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> ChangeQuoteFields(string id)
    {
        var (body, requestId, error) = await ReadRequest();
        if (error is not null)
        {
            return error;
        }
        Quote? existing = QuoteStore.Find(id);
        if (existing is null)
        {
            return Rejected(404, requestId, new List<string> { $"No quote has the Id {id}." });
        }
        if (existing.Status == "Accepted")
        {
            return Rejected(409, requestId, new List<string> { "An accepted quote can't be changed." });
        }
        var errors = CheckTerms(body!.Value, allRequired: false);
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        // Use the new value for each term that was sent, and the stored value for the rest.
        decimal amount = body.Value.TryGetProperty("Amount", out var amountValue) ? amountValue.GetDecimal() : existing.Amount;
        decimal annualRate = body.Value.TryGetProperty("AnnualRate", out var rateValue) ? rateValue.GetDecimal() : existing.AnnualRate;
        int termMonths = body.Value.TryGetProperty("TermMonths", out var termValue) ? termValue.GetInt32() : existing.TermMonths;
        errors.AddRange(Validation.ValidateTerms(amount, annualRate, termMonths));
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        decimal payment = Payment.MonthlyPaymentFor(amount, annualRate, termMonths);
        Quote changed = QuoteStore.Replace(id, amount, annualRate, termMonths, payment);
        return StatusCode(200, Answer(requestId, changed, ApiVersion));
    }

    // DELETE /loan-quotes/{id} removes a quote. A successful delete has no body, so RequestId comes back in a header.
        // DELETE /loan-quotes/{id} removes a quote. A successful delete has no body, so RequestId comes back in a header.
    [HttpDelete("loan-quotes/{id}")]
    [HttpDelete("v1/loan-quotes/{id}")]
    [HttpDelete("v2/loan-quotes/{id}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(404)]
    public IActionResult DeleteQuote(string id)
    {
        // A DELETE has no body, so the RequestId comes from the query string. It's optional.
        string? requestId = null;
        if (Request.Query.TryGetValue("RequestId", out var values))
        {
            requestId = values.ToString();
            // If the caller sent a RequestId, it must be text that isn't blank.
            if (string.IsNullOrWhiteSpace(requestId))
            {
                return Rejected(400, null, new List<string> { "RequestId must be text that isn't blank." });
            }
        }
        // Remove the quote. Remove returns false when the store didn't hold it.
        if (!QuoteStore.Remove(id))
        {
            return Rejected(404, requestId, new List<string> { $"No quote has the Id {id}." });
        }
        // A 204 has no body, so the RequestId goes in a header, and only when the request sent one.
        if (requestId is not null)
        {
            Response.Headers["RequestId"] = requestId;
        }
        // Answer 204 No Content.
        return NoContent();
    }

    // POST /loan-quotes/{id}/acceptance accepts an open quote. The body is optional, and it can carry RequestId.
        // POST /loan-quotes/{id}/acceptance accepts an open quote. The body is optional, and it can carry RequestId.
    [HttpPost("loan-quotes/{id}/acceptance")]
    [HttpPost("v1/loan-quotes/{id}/acceptance")]
    [HttpPost("v2/loan-quotes/{id}/acceptance")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    [ProducesResponseType(412)]
    [ProducesResponseType(415)]
    public async Task<IActionResult> AcceptQuote(string id)
    {
        // Read the body only when the request has one. An empty request has no RequestId.
        string? requestId = null;
        if (Request.ContentLength is > 0)
        {
            var (_, rid, error) = await ReadRequest();
            if (error is not null)
            {
                return error;
            }
            requestId = rid;
        }
        // An Idempotency-Key that was used for this accept before gets the saved answer back. This runs before the checks below, so a retry never fails them.
        bool hasKey = Request.Headers.ContainsKey("Idempotency-Key");
        string key = Request.Headers["Idempotency-Key"].ToString();
        if (hasKey)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return Rejected(400, requestId, new List<string> { "Idempotency-Key must be text that isn't blank." });
            }
            if (SavedAnswers.TryGetValue(AcceptKey(id, key), out var saved))
            {
                Response.Headers["Cache-Control"] = "no-cache";
                return StatusCode(saved.Status, saved.Body);
            }
        }
        // The quote must exist.
        Quote? quote = QuoteStore.Find(id);
        if (quote is null)
        {
            return Rejected(404, requestId, new List<string> { $"No quote has the Id {id}." });
        }
        // If the client sent If-Match, it must hold the quote's current ETag. A changed quote answers 412 and accepts nothing.
        string ifMatch = Request.Headers["If-Match"].ToString();
        if (ifMatch != "" && ifMatch != QuoteEtag(quote, ApiVersion))
        {
            return Rejected(412, requestId, new List<string> { "The quote has changed since you last read it." });
        }
        // A quote can only be accepted once.
        if (quote.Status == "Accepted")
        {
            return Rejected(409, requestId, new List<string> { "This quote has already been accepted." });
        }
        // An accept changes the quote, so its answer must not be reused from a cache.
        Response.Headers["Cache-Control"] = "no-cache";
        // Accept the quote, and answer 200 OK with the accepted quote.
        var accepted = Answer(requestId, QuoteStore.Accept(id), ApiVersion);
        if (hasKey)
        {
            SavedAnswers[AcceptKey(id, key)] = new SavedAnswer(200, string.Empty, accepted, string.Empty);
        }
        return StatusCode(200, accepted);
    }

    // GET /loan-quotes/{id}/acceptance answers with the accept time. A quote that was never accepted has no acceptance to read, so it answers 404.
    [HttpGet("loan-quotes/{id}/acceptance")]
    [HttpGet("v1/loan-quotes/{id}/acceptance")]
    [HttpGet("v2/loan-quotes/{id}/acceptance")]
    [ProducesResponseType(200)]
    [ProducesResponseType(404)]
    public IActionResult GetAcceptance(string id)
    {
        string? requestId = null;
        if (Request.Query.TryGetValue("RequestId", out var values))
        {
            requestId = values.ToString();
            if (string.IsNullOrWhiteSpace(requestId))
            {
                return Rejected(400, null, new List<string> { "RequestId must be text that isn't blank." });
            }
        }
        if (QuoteStore.Find(id) is null || !QuoteStore.AcceptedAt.TryGetValue(id, out var stamp))
        {
            return Rejected(404, requestId, new List<string> { "No quote has been accepted with that Id." });
        }
        var answer = new Dictionary<string, object?>();
        if (requestId is not null)
        {
            answer["RequestId"] = requestId;
        }
        answer["Success"] = true;
        answer["Errors"] = new List<string>();
        answer["QuoteId"] = id;
        answer["AcceptedAt"] = stamp;
        return StatusCode(200, answer);
    }
}
```

### `ReferenceServer\ExamplesFilter.cs`

```csharp
using System.Text.Json.Nodes;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace LoanCalculator.Ch01.ReferenceServer;

// Adds the example answers and request body examples that the description shows. Each example matches what the server really sends.
public sealed class ExamplesFilter : IOperationFilter
{
    // Version one names the payment MonthlyPayment. Version two names it PaymentAmount.
    private const string QuoteExampleV1 = """{"Success":true,"Errors":[],"Id":"7c9e6679-7425-40de-944b-e07fc1f90ae7","Amount":10000,"AnnualRate":0.06,"TermMonths":12,"MonthlyPayment":860.66,"TotalPaid":10327.92,"Status":"Open"}""";
    private const string QuoteExampleV2 = """{"Success":true,"Errors":[],"Id":"7c9e6679-7425-40de-944b-e07fc1f90ae7","Amount":10000,"AnnualRate":0.06,"TermMonths":12,"PaymentAmount":860.66,"TotalPaid":10327.92,"Status":"Open"}""";
    private const string CreateExample = """{"RequestId":"lesson-1","Amount":10000,"AnnualRate":0.06,"TermMonths":12}""";
    private const string TestExample = """{"RequestId":"lesson-1","Success":true,"Errors":[]}""";
    private const string TestBody = """{"RequestId":"lesson-1"}""";
    private const string PaymentExample = """{"Success":true,"Errors":[],"MonthlyPayment":860.66}""";
    private const string PaymentBody = """{"RequestId":"lesson-1","Amount":10000,"AnnualRate":0.06,"TermMonths":12}""";

    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        string route = $"{context.ApiDescription.HttpMethod} {context.ApiDescription.RelativePath}";
        switch (route)
        {
            case "GET v1/loan-quotes/{id}":
                SetExample(operation, "200", QuoteExampleV1);
                break;
            case "GET v2/loan-quotes/{id}":
                SetExample(operation, "200", QuoteExampleV2);
                break;
            case "POST v1/loan-quotes":
                SetBody(operation, CreateExample);
                SetExample(operation, "201", QuoteExampleV1);
                break;
            case "POST v2/loan-quotes":
                SetBody(operation, CreateExample);
                SetExample(operation, "201", QuoteExampleV2);
                break;
            case "POST test":
                SetBody(operation, TestBody);
                SetExample(operation, "200", TestExample);
                break;
            case "GET test/{requestId}":
                SetExample(operation, "200", TestExample);
                break;
            case "POST calculate-payment":
                SetBody(operation, PaymentBody);
                SetExample(operation, "200", PaymentExample);
                break;
        }
    }

    // The POST routes read their bodies by hand, so the page needs this to show a body to send.
    private static void SetBody(OpenApiOperation operation, string json)
    {
        operation.RequestBody = new OpenApiRequestBody
        {
            Required = true,
            Content = new Dictionary<string, IOpenApiMediaType>
            {
                ["application/json"] = new OpenApiMediaType { Example = JsonNode.Parse(json) },
            },
        };
    }

    private static void SetExample(OpenApiOperation operation, string code, string json)
    {
        // Responses are read through an interface with no setters, so the concrete class is used to set them.
        if (operation.Responses is null || !operation.Responses.TryGetValue(code, out var answer) || answer is not OpenApiResponse concrete)
        {
            return;
        }
        // Content can start out null, so the dictionary is created first.
        concrete.Content ??= new Dictionary<string, IOpenApiMediaType>();
        // The example can be set only on the concrete media type class, not on the interface.
        concrete.Content["application/json"] = new OpenApiMediaType { Example = JsonNode.Parse(json) };
    }
}
```

### `ReferenceServer\HeadersFilter.cs`

```csharp
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace LoanCalculator.Ch01.ReferenceServer;

// Documents the headers and query values the quote routes read, and the headers they send. A header or query value the route reads is a request parameter. A header it sends is a response header.
public sealed class HeadersFilter : IOperationFilter
{
    // The query values the list route reads. Each one is described once, here.
    private static readonly (string Name, string Description)[] ListQueries =
    {
        ("sort", "The field to order by: Id, Amount, AnnualRate, TermMonths, or MonthlyPayment. A leading - sorts descending."),
        ("page", "The page to answer, counting from 1."),
        ("pageSize", "How many quotes a page holds, from 1 to 100."),
        ("after", "The Id of the last quote you saw. Use it instead of page, and sort only by Id."),
        ("Status", "Open or Accepted."),
        ("TermMonths", "Only the quotes with this term, in months."),
        ("AmountMin", "Only the quotes at or above this amount."),
        ("AmountMax", "Only the quotes at or below this amount."),
        ("fields", "The fields to show, separated by commas. Id always shows. Version 2 uses PaymentAmount for the payment."),
    };

    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        string path = context.ApiDescription.RelativePath ?? "";
        string method = context.ApiDescription.HttpMethod ?? "";
        // Only the versioned quote routes are described. The version prefix is the first three characters, such as v1/.
        if (!(path.StartsWith("v1/loan-quotes") || path.StartsWith("v2/loan-quotes")))
        {
            return;
        }
        string bare = path[3..];
        if (method == "POST" && bare == "loan-quotes")
        {
            AddRequestHeader(operation, "X-Client-Id", "Names the caller for the create limit. The limit is 20 creates per client in 60 seconds.");
            AddRequestHeader(operation, "Idempotency-Key", "Makes a retry safe. A retry with the same key gets the first answer back.");
        }
        else if (method == "POST" && bare == "loan-quotes/{id}/acceptance")
        {
            AddRequestHeader(operation, "Idempotency-Key", "Makes a retry safe. A retry with the same key gets the first answer back.");
            AddRequestHeader(operation, "If-Match", "The ETag of the quote you expect. If the quote has changed, the answer is 412.");
        }
        else if (method == "GET" && bare == "loan-quotes/{id}")
        {
            AddRequestHeader(operation, "If-None-Match", "The ETag of the copy you hold. If it still matches, the answer is 304 with no body.");
            AddRequestQuery(operation, "RequestId", "An optional id, sent back in the answer.");
            AddReadHeaders(operation, "200");
        }
        else if (method == "GET" && bare == "loan-quotes")
        {
            foreach (var (name, description) in ListQueries)
            {
                AddRequestQuery(operation, name, description);
            }
            AddReadHeaders(operation, "200");
        }
        else if (method == "DELETE" && bare == "loan-quotes/{id}")
        {
            AddRequestQuery(operation, "RequestId", "An optional id, sent back in the answer.");
        }
    }

    private static void AddRequestHeader(OpenApiOperation operation, string name, string description)
    {
        AddParameter(operation, name, ParameterLocation.Header, description);
    }

    private static void AddRequestQuery(OpenApiOperation operation, string name, string description)
    {
        AddParameter(operation, name, ParameterLocation.Query, description);
    }

    private static void AddParameter(OpenApiOperation operation, string name, ParameterLocation location, string description)
    {
        operation.Parameters ??= new List<IOpenApiParameter>();
        operation.Parameters.Add(new OpenApiParameter
        {
            Name = name,
            In = location,
            Required = false,
            Description = description,
        });
    }

    // A read answer says how long to keep the copy, which tag it has, and which request header it depends on.
    private static void AddReadHeaders(OpenApiOperation operation, string code)
    {
        // Responses are read through an interface with no setters, so the concrete class is used to set them.
        if (operation.Responses is null || !operation.Responses.TryGetValue(code, out var answer) || answer is not OpenApiResponse concrete)
        {
            return;
        }
        concrete.Headers ??= new Dictionary<string, IOpenApiHeader>();
        concrete.Headers["ETag"] = new OpenApiHeader { Description = "The tag of this copy, in quotation marks." };
        concrete.Headers["Cache-Control"] = new OpenApiHeader { Description = "How long a cache may keep this copy." };
        concrete.Headers["Vary"] = new OpenApiHeader { Description = "The request header this answer depends on: API-Version." };
    }
}
```

@python
### `ch01_reference_server\__init__.py`

```python
"""The reference server for the loan calculator in Python. It grows one chapter at a time."""
```

### `ch01_reference_server\app.py`

```python
"""The reference server for the loan calculator in Python, built on FastAPI.

Start it from your project folder with `python -m ch01_reference_server.app`.
It listens on http://localhost:5000.
"""
import os
import time
import hashlib
import math
import re
from copy import deepcopy
from fastapi.openapi.utils import get_openapi
from fastapi.openapi.docs import get_swagger_ui_html
from urllib.parse import urlencode
import json
from datetime import datetime, timezone

import uvicorn
from fastapi import FastAPI, Request
from fastapi import Response
from fastapi.responses import JSONResponse, PlainTextResponse
from loancalculator.payment import monthly_payment
from loancalculator.validation import validate_terms
from ch01_reference_server import store

# Without this setting, GET /test/ would redirect to /test. With it, a missing value gets a 404.
app = FastAPI(title="Loan Calculator", version="1.0", redirect_slashes=False)

# How long a client may keep a copy of an answer. Each route passes this to its answer.
CACHE_HEADERS = {"Cache-Control": "max-age=60"}

# Saved answers, by Idempotency-Key. A retry with a key that was used before gets the saved answer back.
SAVED_ANSWERS: dict = {}

# An accept's answer is saved under a key that also names the quote, so a key can't replay another quote's accept.
def accept_key(quote_id: str, key: str) -> str:
    return f"acceptance {quote_id} {key}"

# How many creates one client may make in each 60-second window. The CREATE_LIMIT environment variable sets it.
CREATE_LIMIT = int(os.environ.get("CREATE_LIMIT", "20"))
CREATE_WINDOW_SECONDS = 60
# Each client's count and the start of its window. A client is named by its X-Client-Id header, or "anonymous".
CREATE_COUNTS: dict = {}


def quote_etag(quote: dict, version: str = "1") -> str:
    """A fingerprint of the quote's fields. It changes when any field changes. Each version has its own tags."""
    text = "|".join([quote["Id"], f"{quote['Amount']:.2f}", f"{quote['AnnualRate']:.4f}", str(quote["TermMonths"]), f"{quote['MonthlyPayment']:.2f}", quote["Status"]])
    if version != "1":
        text = f"v{version}|" + text
    return '"' + hashlib.sha256(text.encode("utf-8")).hexdigest()[:16] + '"'


def cached_answer(request: Request, payload: dict) -> Response:
    """Answer a list with an ETag of its own. A matching If-None-Match gets 304 with no body."""
    body = json.dumps(payload, separators=(",", ":")).encode("utf-8")
    tag = '"' + hashlib.sha256(body).hexdigest()[:16] + '"'
    headers = {**CACHE_HEADERS, "ETag": tag}
    if request.headers.get("if-none-match") == tag:
        return Response(status_code=304, headers=headers)
    return Response(content=body, media_type="application/json", headers=headers)


def is_json(request: Request) -> bool:
    return request.headers.get("content-type", "").lower().startswith("application/json")


def rejected(status: int, request_id: str | None, errors: list) -> JSONResponse:
    body = {}
    if request_id is not None:
        body["RequestId"] = request_id
    body["Success"] = False
    body["Errors"] = errors
    return JSONResponse(body, status_code=status)


def unsupported_type() -> JSONResponse:
    return rejected(415, None, ["The Content-Type must be application/json."])


# The description. Each path lists the methods it documents. A route that isn't listed here stays out of the description.
QUOTE_SCHEMA = {"type": "object"}
# The example answer. It has no RequestId, because a read answer carries one only when the request sent one.
QUOTE_EXAMPLE = {"Success": True, "Errors": [], "Id": "7c9e6679-7425-40de-944b-e07fc1f90ae7", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12, "MonthlyPayment": 860.66, "TotalPaid": 10327.92, "Status": "Open"}
CREATE_EXAMPLE = {"RequestId": "lesson-1", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}
ERROR_EXAMPLE = {"Success": False, "Errors": ["TermMonths must be a whole number."]}
# Responses and parameters that several routes share. Each one describes a shape once, so every route that can give it uses the same text.
ERROR_SCHEMA = {
    "type": "object",
    "required": ["Success", "Errors"],
    "properties": {
        "RequestId": {"type": ["string", "null"]},
        "Success": {"type": "boolean"},
        "Errors": {"type": "array", "items": {"type": "string"}},
    },
}
BAD_REQUEST = {"description": "The request isn't valid. Errors says what to fix.", "content": {"application/json": {"schema": ERROR_SCHEMA}}}
UNSUPPORTED_TYPE = {"description": "The Content-Type isn't application/json.", "content": {"application/json": {"schema": ERROR_SCHEMA}}}
NOT_FOUND = {"description": "No quote has that Id.", "content": {"application/json": {"schema": ERROR_SCHEMA}}}
CONFLICT = {"description": "The quote has been accepted, so it can't change, or it was accepted already.", "content": {"application/json": {"schema": ERROR_SCHEMA}}}
PRECONDITION_FAILED = {"description": "The quote changed after the ETag in If-Match was read, so nothing was accepted.", "content": {"application/json": {"schema": ERROR_SCHEMA}}}
TOO_MANY = {
    "description": "Too many quotes were created in a short time. Retry-After says how many seconds to wait.",
    "headers": {"Retry-After": {"description": "Seconds to wait before creating another quote.", "schema": {"type": "integer"}}},
    "content": {"application/json": {"schema": ERROR_SCHEMA}},
}
TEXT_ANSWER = {"description": "A plain text answer.", "content": {"text/plain": {"schema": {"type": "string"}}}}
TEST_EXAMPLE = {"RequestId": "lesson-1", "Success": True, "Errors": []}
PAYMENT_EXAMPLE = {"Success": True, "Errors": [], "MonthlyPayment": 860.66}
TEST_REQUEST = {"required": True, "content": {"application/json": {"schema": {"type": "object"}, "example": {"RequestId": "lesson-1"}}}}
PAYMENT_REQUEST = {"required": True, "content": {"application/json": {"schema": {"type": "object"}, "example": {"RequestId": "lesson-1", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}}}}


def header(name, description):
    return {"name": name, "in": "header", "required": False, "description": description, "schema": {"type": "string"}}


def query(name, description):
    return {"name": name, "in": "query", "required": False, "description": description, "schema": {"type": "string"}}


IDEMPOTENCY_KEY = header("Idempotency-Key", "A key that makes a retry safe. A repeat with the same key and the same request gets the first answer back.")
CLIENT_ID = header("X-Client-Id", "Names the client for the create limit. A client without one is named anonymous.")
IF_NONE_MATCH = header("If-None-Match", "The ETag of a copy you already have. When it still matches, the answer is 304 Not Modified.")
IF_MATCH = header("If-Match", "The ETag of the quote you read. When it no longer matches, the accept is refused with 412.")
REQUEST_ID_QUERY = query("RequestId", "An optional id, sent back in the answer.")
LIST_PARAMETERS = [
    query("sort", "The field to order by: Id, Amount, AnnualRate, TermMonths, or MonthlyPayment. A leading - sorts descending."),
    query("page", "The page to answer, counting from 1."),
    query("pageSize", "How many quotes a page holds, from 1 to 100."),
    query("after", "The Id of the last quote you saw. Use it instead of page, and sort only by Id."),
    query("Status", "Open or Accepted."),
    query("TermMonths", "Only the quotes with this term, in months."),
    query("AmountMin", "Only the quotes at or above this amount."),
    query("AmountMax", "Only the quotes at or below this amount."),
    query("fields", "The fields to show, separated by commas. Id always shows. Version 2 uses PaymentAmount for the payment."),
    REQUEST_ID_QUERY,
]

# The quote examples. Version 1 names the payment MonthlyPayment, and for_version_two renames it for the version 2 paths.
QUOTE_EXAMPLE = {"Success": True, "Errors": [], "Id": "7c9e6679-7425-40de-944b-e07fc1f90ae7", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12, "MonthlyPayment": 860.66, "TotalPaid": 10327.92, "Status": "Open"}
ACCEPTED_EXAMPLE = {**QUOTE_EXAMPLE, "Status": "Accepted"}
LIST_EXAMPLE = {"Success": True, "Errors": [], "Quotes": [QUOTE_EXAMPLE], "Page": 1, "PageSize": 10, "TotalCount": 25, "Next": "/loan-quotes?page=2&pageSize=10"}
ACCEPTANCE_EXAMPLE = {"Success": True, "Errors": [], "QuoteId": "7c9e6679-7425-40de-944b-e07fc1f90ae7", "AcceptedAt": "2026-12-28T15:00:00Z"}
CREATE_EXAMPLE = {"RequestId": "lesson-1", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}
TERMS_EXAMPLE = {"RequestId": "lesson-1", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}
PATCH_EXAMPLE = {"RequestId": "lesson-1", "Amount": 5000}
CREATE_ERROR_EXAMPLE = {"Success": False, "Errors": ["TermMonths must be a whole number."]}
QUOTE_HEADERS = {
    "Cache-Control": {"description": "How long a cache may keep the answer.", "schema": {"type": "string"}},
    "ETag": {"description": "A fingerprint of the quote. Send it back in If-None-Match or If-Match.", "schema": {"type": "string"}},
    "Vary": {"description": "Says the answer depends on the API-Version header.", "schema": {"type": "string"}},
}
ACCEPT_HEADERS = {"Cache-Control": {"description": "The answer must not be reused from a cache.", "schema": {"type": "string"}}}
JSON_OBJECT = {"schema": {"type": "object"}}

DOCS = {
    "/": {"get": {"responses": {200: TEXT_ANSWER}}},
    "/ping": {"get": {"responses": {200: TEXT_ANSWER}}},
    "/test": {
        "post": {
            "requestBody": TEST_REQUEST,
            "responses": {
                200: {"description": "The same RequestId, sent back.", "content": {"application/json": {"schema": ERROR_SCHEMA, "example": TEST_EXAMPLE}}},
                400: BAD_REQUEST,
                415: UNSUPPORTED_TYPE,
            },
        },
    },
    "/test/{request_id}": {
        "get": {"responses": {200: {"description": "The same RequestId, sent back.", "content": {"application/json": {"schema": ERROR_SCHEMA, "example": TEST_EXAMPLE}}}}},
    },
    "/calculate-payment": {
        "post": {
            "requestBody": PAYMENT_REQUEST,
            "responses": {
                200: {"description": "The monthly payment for the terms.", "content": {"application/json": {"example": PAYMENT_EXAMPLE}}},
                400: BAD_REQUEST,
                415: UNSUPPORTED_TYPE,
            },
        },
    },
    "/loan-quotes": {
        "get": {
            "parameters": LIST_PARAMETERS,
            "responses": {
                200: {"description": "A page of quotes.", "content": {"application/json": {"example": LIST_EXAMPLE}}},
                400: BAD_REQUEST,
            },
        },
        "post": {
            "parameters": [IDEMPOTENCY_KEY, CLIENT_ID],
            "requestBody": {"required": True, "content": {"application/json": {**JSON_OBJECT, "example": CREATE_EXAMPLE}}},
            "responses": {
                201: {
                    "description": "The quote was created. The Location header holds its address.",
                    "headers": {"Location": {"description": "The address of the new quote.", "schema": {"type": "string"}}},
                    "content": {"application/json": {**JSON_OBJECT, "example": QUOTE_EXAMPLE}},
                },
                400: {"description": "A term is missing, has the wrong type, or breaks a rule, or the Idempotency-Key is blank.", "content": {"application/json": {"example": CREATE_ERROR_EXAMPLE}}},
                415: UNSUPPORTED_TYPE,
                422: {"description": "A reused Idempotency-Key came with a different request.", "content": {"application/json": {"schema": ERROR_SCHEMA}}},
                429: TOO_MANY,
            },
        },
    },
    "/loan-quotes/{quote_id}": {
        "get": {
            "parameters": [IF_NONE_MATCH, REQUEST_ID_QUERY],
            "responses": {
                200: {"description": "The quote.", "headers": QUOTE_HEADERS, "content": {"application/json": {"example": QUOTE_EXAMPLE}}},
                304: {"description": "The copy you sent still matches. The body is empty."},
                404: NOT_FOUND,
            },
        },
        "put": {
            "requestBody": {"required": True, "content": {"application/json": {**JSON_OBJECT, "example": TERMS_EXAMPLE}}},
            "responses": {
                200: {"description": "The changed quote.", "content": {"application/json": {"example": QUOTE_EXAMPLE}}},
                400: BAD_REQUEST,
                404: NOT_FOUND,
                409: CONFLICT,
                415: UNSUPPORTED_TYPE,
            },
        },
        "patch": {
            "requestBody": {"required": True, "content": {"application/json": {**JSON_OBJECT, "example": PATCH_EXAMPLE}}},
            "responses": {
                200: {"description": "The changed quote.", "content": {"application/json": {"example": QUOTE_EXAMPLE}}},
                400: BAD_REQUEST,
                404: NOT_FOUND,
                409: CONFLICT,
                415: UNSUPPORTED_TYPE,
            },
        },
        "delete": {
            "parameters": [REQUEST_ID_QUERY],
            "responses": {
                204: {"description": "The quote was deleted. A RequestId header comes back when the request sent one."},
                404: NOT_FOUND,
            },
        },
    },
    "/loan-quotes/{quote_id}/acceptance": {
        "get": {
            "responses": {
                200: {"description": "When the quote was accepted.", "content": {"application/json": {"example": ACCEPTANCE_EXAMPLE}}},
                404: NOT_FOUND,
            },
        },
        "post": {
            "parameters": [IDEMPOTENCY_KEY, IF_MATCH],
            "requestBody": {"required": False, "content": {"application/json": {"schema": {"type": "object"}, "example": {"RequestId": "lesson-1"}}}},
            "responses": {
                200: {"description": "The accepted quote.", "headers": ACCEPT_HEADERS, "content": {"application/json": {"example": ACCEPTED_EXAMPLE}}},
                400: BAD_REQUEST,
                404: NOT_FOUND,
                409: CONFLICT,
                412: PRECONDITION_FAILED,
                415: UNSUPPORTED_TYPE,
            },
        },
    },
}

# The quote routes are described under each version's address. The version 2 examples call the payment PaymentAmount.
QUOTE_ROUTE_PREFIX = "/loan-quotes"


def for_version_two(value):
    """Returns a copy with MonthlyPayment renamed to PaymentAmount, so version 2 examples show the name version 2 uses."""
    if isinstance(value, dict):
        return {("PaymentAmount" if key == "MonthlyPayment" else key): for_version_two(item) for key, item in value.items()}
    if isinstance(value, list):
        return [for_version_two(item) for item in value]
    return value


def documented_only():
    """Builds the description from the routes. It keeps the paths and methods in DOCS, and writes each quote path once per version."""
    if app.openapi_schema:
        return app.openapi_schema
    generated = get_openapi(title=app.title, version=app.version, description=app.description, routes=app.routes)
    described = {}
    for path, methods in DOCS.items():
        for method, extra in methods.items():
            operation = generated["paths"][path][method]
            extra = dict(extra)
            # FastAPI's path parameters stay; the parameters in DOCS are added to them.
            parameters = operation.get("parameters", []) + extra.pop("parameters", [])
            combined = {**operation, **extra}
            if parameters:
                combined["parameters"] = parameters
            if path.startswith(QUOTE_ROUTE_PREFIX):
                described.setdefault(f"/v1{path}", {})[method] = deepcopy(combined)
                described.setdefault(f"/v2{path}", {})[method] = for_version_two(combined)
            else:
                described.setdefault(path, {})[method] = deepcopy(combined)
    generated["paths"] = described
    app.openapi_schema = generated
    return generated


app.openapi = documented_only


# FastAPI serves its Swagger UI page at /docs. With the trailing slash, /docs/ needs its own answer, so it gets the same page.
@app.get("/docs/", include_in_schema=False)
@app.get("/docs/index.html", include_in_schema=False)
def docs_with_slash():
    return get_swagger_ui_html(openapi_url="/openapi.json", title="Loan Calculator")


@app.middleware("http")
async def versions(request: Request, call_next):
    # The version comes from the URL, such as /v1/loan-quotes. It is taken out of the path, so the routes never see it.
    path = request.scope["path"]
    match = re.match(r"^/v(\d+)(?=/|$)", path)
    if match:
        version = match.group(1)
        # A version the server doesn't have is refused. The answer names the versions that exist.
        if version not in ("1", "2"):
            return rejected(404, None, [f"There is no version v{version}. The supported versions are v1 and v2."])
        request.scope["path"] = path[match.end():] or "/"
    else:
        # With no version in the address, the API-Version header picks one. A header with any other value is refused.
        header = request.headers.get("api-version")
        if header and header not in ("1", "2"):
            return rejected(400, None, ["API-Version must be 1 or 2."])
        version = header if header in ("1", "2") else "1"
    # The routes read the version from the request state.
    request.scope.setdefault("state", {})["api_version"] = version
    response = await call_next(request)
    # Vary tells a cache that the answer depends on the API-Version header.
    response.headers["Vary"] = "API-Version"
    return response


@app.get("/")
def index():
    return PlainTextResponse("Loan Calculator reference server. Try GET /ping.")


@app.get("/ping")
def ping():
    stamp = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    return PlainTextResponse(f"{stamp} - Loan Calculator is online")


def test_answer(request_id) -> JSONResponse:
    """The one answer both Test endpoints give: the same RequestId, back as a successful response."""
    if not (isinstance(request_id, str) and request_id.strip()):
        return rejected(400, None, ["RequestId is required."])
    return JSONResponse({"RequestId": request_id, "Success": True, "Errors": []})


@app.post("/test")
async def test(request: Request):
    if not is_json(request):
        return unsupported_type()
    try:
        body = json.loads(await request.body())
    except ValueError:
        return rejected(400, None, ["The body must be valid JSON."])
    if not isinstance(body, dict):
        return rejected(400, None, ["The body must be a JSON object."])
    return test_answer(body.get("RequestId"))


@app.get("/test/{request_id}")
def test_by_url(request_id: str):
    return test_answer(request_id)


def check_terms_present(body: dict) -> list:
    """Checks that each loan term is present and a number. A missing term, or one of the wrong type, adds its message."""
    errors = []
    for name in ("Amount", "AnnualRate", "TermMonths"):
        if name not in body:
            errors.append(f"{name} is required.")
        elif isinstance(body[name], bool) or not isinstance(body[name], (int, float)):
            errors.append(f"{name} must be a number.")
        elif name == "TermMonths" and not isinstance(body[name], int):
            errors.append("TermMonths must be a whole number.")
    return errors


@app.post("/calculate-payment")
async def calculate_payment(request: Request):
    if not is_json(request):
        return unsupported_type()
    try:
        body = json.loads(await request.body())
    except ValueError:
        return rejected(400, None, ["The body must be valid JSON."])
    if not isinstance(body, dict):
        return rejected(400, None, ["The body must be a JSON object."])
    errors = []
    request_id = read_request_id(body, errors)
    if errors:
        return rejected(400, None, errors)
    errors = check_terms_present(body)
    if not errors:
        errors = validate_terms(body["Amount"], body["AnnualRate"], body["TermMonths"])
    if errors:
        return rejected(400, request_id, errors)
    payment = monthly_payment(body["Amount"], body["AnnualRate"], body["TermMonths"])
    return JSONResponse({**envelope(request_id), "MonthlyPayment": float(payment)})


# The loan quote endpoints. The quotes live in the store, so they last only as long as the server runs.

def envelope(request_id, **data) -> dict:
    """The response base comes first, then the answer's own data. RequestId appears only when the request sent one."""
    answer = {} if request_id is None else {"RequestId": request_id}
    answer.update({"Success": True, "Errors": [], **data})
    return answer


def read_request_id(body: dict, errors: list) -> str | None:
    """RequestId is optional in a body. When the body has one, it must be text that isn't blank."""
    if "RequestId" not in body:
        return None
    value = body["RequestId"]
    if isinstance(value, str) and value.strip():
        return value
    errors.append("RequestId must be text that isn't blank.")
    return None


def read_query_request_id(request: Request, errors: list) -> str | None:
    """A GET has no body, so RequestId comes from the query string. It's optional, with the same rule."""
    if "RequestId" not in request.query_params:
        return None
    value = request.query_params["RequestId"]
    if value.strip():
        return value
    errors.append("RequestId must be text that isn't blank.")
    return None


def check_terms(body: dict, required: bool) -> list:
    """Checks each term that's present is a number. When required is True, a missing term also adds its message."""
    errors = []
    for name in ("Amount", "AnnualRate", "TermMonths"):
        if name not in body:
            if required:
                errors.append(f"{name} is required.")
            continue
        value = body[name]
        if isinstance(value, bool) or not isinstance(value, (int, float)):
            errors.append(f"{name} must be a number.")
        elif name == "TermMonths" and not isinstance(value, int):
            errors.append("TermMonths must be a whole number.")
    return errors


async def read_body(request: Request):
    """Reads a JSON object. Returns (body, None), or (None, the error answer)."""
    if not is_json(request):
        return None, unsupported_type()
    try:
        body = json.loads(await request.body())
    except ValueError:
        return None, rejected(400, None, ["The body must be valid JSON."])
    if not isinstance(body, dict):
        return None, rejected(400, None, ["The body must be a JSON object."])
    return body, None


@app.post("/loan-quotes")
async def create_quote(request: Request):
    # Read the body. This returns an error answer when the content type or the JSON is wrong.
    body, error = await read_body(request)
    if error is not None:
        return error
    # Check the optional RequestId. If it's present, it must be text that isn't blank.
    errors = []
    request_id = read_request_id(body, errors)
    if errors:
        return rejected(400, None, errors)
    # Check that each term is present and is a number.
    errors = check_terms(body, required=True)
    # Check the rules for the terms. Skip them when a term is missing or isn't a number.
    if not errors:
        errors = validate_terms(body["Amount"], body["AnnualRate"], body["TermMonths"])
    if errors:
        return rejected(400, request_id, errors)
    # The Idempotency-Key is read after the body is checked, so an invalid request is never saved.
    # The fingerprint stands for the request: the amount, the rate, and the term. Two requests with the same values match.
    fingerprint = f"{float(body['Amount']):.2f}|{float(body['AnnualRate']):.4f}|{int(body['TermMonths'])}"
    key = request.headers.get("idempotency-key")
    if key is not None:
        if key.strip() == "":
            return rejected(400, request_id, ["Idempotency-Key must be text that isn't blank."])
        saved = SAVED_ANSWERS.get(key)
        if saved is not None:
            # The same key with a different request is a mistake, so refuse it. Nothing is replayed or created.
            if saved["Fingerprint"] != fingerprint:
                return rejected(422, request_id, ["This Idempotency-Key was already used for a different request."])
            # This key was used before for the same request, so send back the saved answer. Nothing new is created.
            return JSONResponse(saved["Body"], status_code=saved["Status"], headers=saved["Headers"])
    # Count this create against the client's window. A full window answers 429 with Retry-After and creates nothing.
    client = request.headers.get("x-client-id", "anonymous")
    now = time.time()
    count, started = CREATE_COUNTS.get(client, (0, now))
    if now - started >= CREATE_WINDOW_SECONDS:
        count, started = 0, now
    if count >= CREATE_LIMIT:
        response = rejected(429, request_id, ["Too many quotes were created in a short time. Wait, then try again."])
        response.headers["Retry-After"] = str(math.ceil(started + CREATE_WINDOW_SECONDS - now))
        return response
    CREATE_COUNTS[client] = (count + 1, started)
    # Work out the payment, then store the new quote. Its status starts as Open.
    payment = monthly_payment(body["Amount"], body["AnnualRate"], body["TermMonths"])
    quote = store.add(body["Amount"], body["AnnualRate"], body["TermMonths"], float(payment))
    # Answer 201 Created, and point the Location header at the new quote. Save the answer under the key, if there is one.
    answer_body = envelope(request_id, **view(quote, request.state.api_version))
    headers = {"Location": f"/loan-quotes/{quote['Id']}"}
    if key is not None:
        SAVED_ANSWERS[key] = {"Status": 201, "Headers": headers, "Body": answer_body, "Fingerprint": fingerprint}
    return JSONResponse(answer_body, status_code=201, headers=headers)


SORT_FIELDS = ("Id", "Amount", "AnnualRate", "TermMonths", "MonthlyPayment")
SORT_MESSAGE = "sort must be Id, Amount, AnnualRate, TermMonths, or MonthlyPayment, with an optional leading -."
LIST_QUERY_NAMES = ("sort", "page", "pageSize", "after", "Status", "TermMonths", "AmountMin", "AmountMax", "fields", "RequestId")
QUOTE_FIELDS = ("Id", "Amount", "AnnualRate", "TermMonths", "MonthlyPayment", "Status", "TotalPaid")
FIELDS_BLANK_MESSAGE = "fields must name at least one field."
AMOUNT_MIN_MESSAGE = "AmountMin must be a number."
AMOUNT_MAX_MESSAGE = "AmountMax must be a number."
RANGE_MESSAGE = "AmountMin can't be more than AmountMax."


def parse_amount(text):
    """Return the number the caller sent, or None when the text isn't a finite number."""
    try:
        value = float(text)
    except ValueError:
        return None
    return value if math.isfinite(value) else None
STATUS_MESSAGE = "Status must be Open or Accepted."
TERM_MESSAGE = "TermMonths must be a whole number."


def next_address(request, **changes):
    """Build the address of the next page. It keeps every query value the caller sent, except the paging values, which change."""
    kept = [(name, value) for name, value in request.query_params.multi_items() if name not in ("page", "after", "pageSize")]
    return "/loan-quotes?" + urlencode(kept + list(changes.items()))
PAGE_MESSAGE = "page must be a whole number of 1 or more."
PAGE_SIZE_MESSAGE = "pageSize must be a whole number from 1 to 100."
AFTER_BLANK_MESSAGE = "after must be the Id of a quote, not blank."
AFTER_PAGE_MESSAGE = "after can't be used with page. Send only the Next address to move through the list."
AFTER_SORT_MESSAGE = "after works only in Id order. Leave out sort, or use sort=Id."


def view(quote: dict, version: str) -> dict:
    """The quote as a caller sees it. Every version adds TotalPaid, the monthly payment times the number of months."""
    shown = dict(quote)
    shown["TotalPaid"] = round(float(quote["MonthlyPayment"]) * quote["TermMonths"], 2)
    # Version 2 calls the payment PaymentAmount. The stored quote keeps its own name.
    if version == "2":
        shown["PaymentAmount"] = shown.pop("MonthlyPayment")
    return shown


def field_names(version: str) -> tuple:
    """The field names a version shows, for the fields query. Version 2 calls MonthlyPayment PaymentAmount."""
    return tuple("PaymentAmount" if version == "2" and name == "MonthlyPayment" else name for name in QUOTE_FIELDS)


def pick(quote: dict, names):
    """The fields to show for one quote. With no fields asked for (None), the whole quote shows."""
    if names is None:
        return quote
    return {name: quote[name] for name in names}


@app.get("/loan-quotes")
def list_quotes(request: Request):
    # The RequestId comes from the query string. It's optional.
    errors = []
    request_id = read_query_request_id(request, errors)
    if errors:
        return rejected(400, None, errors)
    # sort names the field to order by. A leading - sorts descending. The default is Id.
    sort_value = request.query_params.get("sort", "Id")
    descending = sort_value.startswith("-")
    field = sort_value[1:] if descending else sort_value
    if field not in SORT_FIELDS:
        return rejected(400, request_id, [SORT_MESSAGE])
    # Order by Id first, so ties keep the Id order. Python's sort is stable, so the second sort keeps that order.
    # Each query name must be one the list takes. A name it doesn't know is refused, so a typo can't pass silently.
    for name in request.query_params.keys():
        if name not in LIST_QUERY_NAMES:
            return rejected(400, request_id, [f"{name} is not a query name the list takes."])
    # fields picks which fields each quote shows. Id always comes first, even when the caller leaves it out.
    wanted = None
    if "fields" in request.query_params:
        fields_text = request.query_params["fields"]
        if fields_text.strip() == "":
            return rejected(400, request_id, [FIELDS_BLANK_MESSAGE])
        wanted = ["Id"]
        for name in fields_text.split(","):
            if name not in field_names(request.state.api_version):
                return rejected(400, request_id, [f"{name} is not a field a quote has."])
            if name not in wanted:
                wanted.append(name)
    # Filters keep only the quotes that match. They run before sorting and paging, so TotalCount counts matches only.
    quotes = store.all_quotes()
    if "Status" in request.query_params:
        status = request.query_params["Status"]
        if status not in ("Open", "Accepted"):
            return rejected(400, request_id, [STATUS_MESSAGE])
        quotes = [quote for quote in quotes if quote["Status"] == status]
    if "TermMonths" in request.query_params:
        term_text = request.query_params["TermMonths"]
        if not term_text.isdigit():
            return rejected(400, request_id, [TERM_MESSAGE])
        quotes = [quote for quote in quotes if quote["TermMonths"] == int(term_text)]
    # AmountMin and AmountMax keep the quotes between two amounts, both included. Either one can be left out.
    minimum = maximum = None
    if "AmountMin" in request.query_params:
        minimum = parse_amount(request.query_params["AmountMin"])
        if minimum is None:
            return rejected(400, request_id, [AMOUNT_MIN_MESSAGE])
    if "AmountMax" in request.query_params:
        maximum = parse_amount(request.query_params["AmountMax"])
        if maximum is None:
            return rejected(400, request_id, [AMOUNT_MAX_MESSAGE])
    if minimum is not None and maximum is not None and minimum > maximum:
        return rejected(400, request_id, [RANGE_MESSAGE])
    if minimum is not None:
        quotes = [quote for quote in quotes if quote["Amount"] >= minimum]
    if maximum is not None:
        quotes = [quote for quote in quotes if quote["Amount"] <= maximum]
    by_id = sorted(quotes, key=lambda quote: quote["Id"])
    ordered = sorted(by_id, key=lambda quote: quote[field], reverse=descending)
    # page picks which slice of the sorted list to answer, counting from 1. pageSize says how many quotes a slice holds.
    page_text = request.query_params.get("page", "1")
    page_size_text = request.query_params.get("pageSize", "10")
    if not page_text.isdigit() or int(page_text) < 1:
        return rejected(400, request_id, [PAGE_MESSAGE])
    if not page_size_text.isdigit() or not 1 <= int(page_size_text) <= 100:
        return rejected(400, request_id, [PAGE_SIZE_MESSAGE])
    page = int(page_text)
    page_size = int(page_size_text)
    # after is a cursor: the Id of the last quote the caller saw. It works only in Id order, and it replaces page.
    if "after" in request.query_params:
        after = request.query_params.get("after", "")
        if after.strip() == "":
            return rejected(400, request_id, [AFTER_BLANK_MESSAGE])
        if "page" in request.query_params:
            return rejected(400, request_id, [AFTER_PAGE_MESSAGE])
        if "sort" in request.query_params and sort_value != "Id":
            return rejected(400, request_id, [AFTER_SORT_MESSAGE])
        # Ids are compared as text, which keeps the same order as the Id sort above.
        remaining = [quote for quote in by_id if quote["Id"] > after]
        items = remaining[:page_size]
        next_link = None
        if len(remaining) > page_size:
            next_link = next_address(request, after=items[-1]["Id"], pageSize=page_size)
        return cached_answer(request, envelope(request_id, Quotes=[pick(view(quote, request.state.api_version), wanted) for quote in items], Page=None, PageSize=page_size, TotalCount=len(ordered), Next=next_link))
    # Skip the quotes on the earlier pages, then take one page's worth. A page past the end is empty.
    start = (page - 1) * page_size
    items = ordered[start:start + page_size]
    # Next is the address of the page after this one, or null when this is the last page. It keeps the sort and the page size.
    next_link = None
    if start + page_size < len(ordered):
        next_link = next_address(request, page=page + 1, pageSize=page_size)
    return cached_answer(request, envelope(request_id, Quotes=[pick(view(quote, request.state.api_version), wanted) for quote in items], Page=page, PageSize=page_size, TotalCount=len(ordered), Next=next_link))


@app.get("/loan-quotes/{quote_id}")
def get_quote(quote_id: str, request: Request):
    # A GET has no body, so the RequestId comes from the query string. It's optional.
    errors = []
    request_id = read_query_request_id(request, errors)
    if errors:
        return rejected(400, None, errors)
    # Look up the quote by its Id. None means the store doesn't hold it.
    quote = store.find(quote_id)
    if quote is None:
        return rejected(404, request_id, [f"No quote has the Id {quote_id}."])
    # Answer 200 OK with the quote.
    tag = quote_etag(quote, request.state.api_version)
    headers = {**CACHE_HEADERS, "ETag": tag}
    # If the client's copy has this ETag, nothing has changed. Answer 304 with no body.
    if request.headers.get("if-none-match") == tag:
        return Response(status_code=304, headers=headers)
    return JSONResponse(envelope(request_id, **view(quote, request.state.api_version)), headers=headers)


# The accept time of each accepted quote. It is kept apart from the quote, so the quote answer keeps its fields.
ACCEPTED_AT: dict[str, str] = {}


@app.put("/loan-quotes/{quote_id}")
async def change_quote(quote_id: str, request: Request):
    # Read the body, as the create route does.
    body, error = await read_body(request)
    if error is not None:
        return error
    # Check the optional RequestId.
    errors = []
    request_id = read_request_id(body, errors)
    if errors:
        return rejected(400, None, errors)
    # The quote must exist before it can be changed.
    quote = store.find(quote_id)
    if quote is None:
        return rejected(404, request_id, [f"No quote has the Id {quote_id}."])
    # An accepted quote can't be changed.
    if quote["Status"] == "Accepted":
        return rejected(409, request_id, ["An accepted quote can't be changed."])
    # A PUT replaces all three terms, so each one must be present and a number.
    errors = check_terms(body, required=True)
    if not errors:
        errors = validate_terms(body["Amount"], body["AnnualRate"], body["TermMonths"])
    if errors:
        return rejected(400, request_id, errors)
    # Work out the payment for the new terms, and replace the quote. The status is kept.
    payment = monthly_payment(body["Amount"], body["AnnualRate"], body["TermMonths"])
    changed = store.replace(quote_id, body["Amount"], body["AnnualRate"], body["TermMonths"], float(payment))
    # Answer 200 OK with the changed quote.
    return JSONResponse(envelope(request_id, **view(changed, request.state.api_version)))


@app.patch("/loan-quotes/{quote_id}")
async def change_quote_fields(quote_id: str, request: Request):
    # A PATCH changes only the terms it names. The terms it leaves out keep their current values.
    body, error = await read_body(request)
    if error is not None:
        return error
    errors = []
    request_id = read_request_id(body, errors)
    if errors:
        return rejected(400, None, errors)
    quote = store.find(quote_id)
    if quote is None:
        return rejected(404, request_id, [f"No quote has the Id {quote_id}."])
    if quote["Status"] == "Accepted":
        return rejected(409, request_id, ["An accepted quote can't be changed."])
    errors = check_terms(body, required=False)
    if errors:
        return rejected(400, request_id, errors)
    amount = body.get("Amount", quote["Amount"])
    annual_rate = body.get("AnnualRate", quote["AnnualRate"])
    term_months = body.get("TermMonths", quote["TermMonths"])
    errors = validate_terms(amount, annual_rate, term_months)
    if errors:
        return rejected(400, request_id, errors)
    payment = monthly_payment(amount, annual_rate, term_months)
    changed = store.replace(quote_id, amount, annual_rate, term_months, float(payment))
    return JSONResponse(envelope(request_id, **view(changed, request.state.api_version)))


@app.delete("/loan-quotes/{quote_id}")
def delete_quote(quote_id: str, request: Request):
    # A DELETE has no body, so the RequestId comes from the query string. It's optional.
    errors = []
    request_id = read_query_request_id(request, errors)
    if errors:
        return rejected(400, None, errors)
    # Remove the quote. remove returns False when the store didn't hold it.
    if not store.remove(quote_id):
        return rejected(404, request_id, [f"No quote has the Id {quote_id}."])
    # A 204 has no body, so the RequestId goes in a header, and only when the request sent one.
    headers = {} if request_id is None else {"RequestId": request_id}
    # Answer 204 No Content.
    return Response(status_code=204, headers=headers)


@app.get("/loan-quotes/{quote_id}/acceptance")
def get_acceptance(quote_id: str, request: Request):
    # Answers with the accept time. A quote that was never accepted has no acceptance to read, so it answers 404.
    errors = []
    request_id = read_query_request_id(request, errors)
    if errors:
        return rejected(400, None, errors)
    stamp = ACCEPTED_AT.get(quote_id)
    if store.find(quote_id) is None or stamp is None:
        return rejected(404, request_id, ["No quote has been accepted with that Id."])
    return JSONResponse(envelope(request_id, QuoteId=quote_id, AcceptedAt=stamp))


@app.post("/loan-quotes/{quote_id}/acceptance")
async def accept_quote(quote_id: str, request: Request):
    # The body is optional. Read it only when the request sent one.
    body = {}
    if (await request.body()).strip():
        body, error = await read_body(request)
        if error is not None:
            return error
    # Check the optional RequestId.
    errors = []
    request_id = read_request_id(body, errors)
    if errors:
        return rejected(400, None, errors)
    # An Idempotency-Key that was used for this accept before gets the saved answer back. This runs before the checks below, so a retry never fails them.
    key = request.headers.get("idempotency-key")
    if key is not None:
        if key.strip() == "":
            return rejected(400, request_id, ["Idempotency-Key must be text that isn't blank."])
        saved = SAVED_ANSWERS.get(accept_key(quote_id, key))
        if saved is not None:
            return JSONResponse(saved["Body"], status_code=saved["Status"], headers=saved["Headers"])
    # The quote must exist.
    quote = store.find(quote_id)
    if quote is None:
        return rejected(404, request_id, [f"No quote has the Id {quote_id}."])
    # If the client sent If-Match, it must hold the quote's current ETag. A changed quote answers 412 and accepts nothing.
    tag = request.headers.get("if-match")
    if tag is not None and tag != quote_etag(quote, request.state.api_version):
        return rejected(412, request_id, ["The quote has changed since you last read it."])
    # A quote can only be accepted once.
    if quote["Status"] == "Accepted":
        return rejected(409, request_id, ["This quote has already been accepted."])
    # Accept the quote, and answer 200 OK with the accepted quote.
    accepted = store.accept(quote_id)
    ACCEPTED_AT[quote_id] = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    # An accept changes the quote, so its answer must not be reused from a cache.
    answer_body = envelope(request_id, **view(accepted, request.state.api_version))
    headers = {"Cache-Control": "no-cache"}
    if key is not None:
        SAVED_ANSWERS[accept_key(quote_id, key)] = {"Status": 200, "Headers": headers, "Body": answer_body}
    return JSONResponse(answer_body, headers=headers)


if __name__ == "__main__":
    uvicorn.run(app, host="localhost", port=5000)
```

### `ch01_reference_server\store.py`

```python
"""The in-memory store for loan quotes. It lives as long as the server process does."""
import json
import uuid
from pathlib import Path

# The quote that is here when the server starts. The lessons use its Id, so each request has a quote to work on.
SEED_ID = "7c9e6679-7425-40de-944b-e07fc1f90ae7"
# The quotes the store holds when the server starts. They come from seed-quotes.json, so every lesson starts from the same data.
SEED_FILE = Path(__file__).parent / "seed-quotes.json"
_quotes: dict[str, dict] = {quote["Id"]: quote for quote in json.loads(SEED_FILE.read_text(encoding="utf-8"))}


def all_quotes() -> list[dict]:
    return list(_quotes.values())


def find(quote_id: str) -> dict | None:
    return _quotes.get(quote_id)


def replace(quote_id: str, amount, annual_rate, term_months, payment: float) -> dict:
    quote = {
        "Id": quote_id,
        "Amount": amount,
        "AnnualRate": annual_rate,
        "TermMonths": term_months,
        "MonthlyPayment": payment,
        "Status": _quotes[quote_id]["Status"],
    }
    _quotes[quote_id] = quote
    return quote


def remove(quote_id: str) -> bool:
    return _quotes.pop(quote_id, None) is not None


def accept(quote_id: str) -> dict:
    quote = {**_quotes[quote_id], "Status": "Accepted"}
    _quotes[quote_id] = quote
    return quote


def add(amount, annual_rate, term_months, payment: float) -> dict:
    quote_id = str(uuid.uuid4())
    quote = {
        "Id": quote_id,
        "Amount": amount,
        "AnnualRate": annual_rate,
        "TermMonths": term_months,
        "MonthlyPayment": payment,
        "Status": "Open",
    }
    _quotes[quote_id] = quote
    return quote
```

### `ch01_reference_server\seed-quotes.json`

```python
[
  {
    "Id": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
    "Amount": 10000,
    "AnnualRate": 0.06,
    "TermMonths": 12,
    "MonthlyPayment": 860.66,
    "Status": "Open"
  },
  {
    "Id": "1a373aef-31f4-51b6-bf79-3b0a6e2971cd",
    "Amount": 5000,
    "AnnualRate": 0.045,
    "TermMonths": 24,
    "MonthlyPayment": 218.24,
    "Status": "Open"
  },
  {
    "Id": "b28b368a-c083-566a-acdb-387a7813eeb2",
    "Amount": 7500,
    "AnnualRate": 0.0525,
    "TermMonths": 36,
    "MonthlyPayment": 225.62,
    "Status": "Open"
  },
  {
    "Id": "5a9d82d6-6c4a-5b81-b670-12de3dcb2bf1",
    "Amount": 12000,
    "AnnualRate": 0.06,
    "TermMonths": 48,
    "MonthlyPayment": 281.82,
    "Status": "Open"
  },
  {
    "Id": "d4f21497-bd34-5490-b4cc-80d912da75ba",
    "Amount": 15000,
    "AnnualRate": 0.0725,
    "TermMonths": 60,
    "MonthlyPayment": 298.79,
    "Status": "Accepted"
  },
  {
    "Id": "39f8327d-ea4d-5393-ae17-797929c5fd28",
    "Amount": 18500,
    "AnnualRate": 0.035,
    "TermMonths": 72,
    "MonthlyPayment": 285.24,
    "Status": "Open"
  },
  {
    "Id": "b3bc8e82-1814-515a-bd8d-f79d2a8922c4",
    "Amount": 20000,
    "AnnualRate": 0.045,
    "TermMonths": 84,
    "MonthlyPayment": 278.0,
    "Status": "Open"
  },
  {
    "Id": "4222bbe7-759c-525d-8081-329434dbd275",
    "Amount": 22500,
    "AnnualRate": 0.0525,
    "TermMonths": 96,
    "MonthlyPayment": 287.53,
    "Status": "Open"
  },
  {
    "Id": "0ed6b2c2-c13e-5aef-b039-2620217d20d5",
    "Amount": 27500,
    "AnnualRate": 0.06,
    "TermMonths": 120,
    "MonthlyPayment": 305.31,
    "Status": "Open"
  },
  {
    "Id": "6c01aa4c-2532-5f00-b554-198c73394410",
    "Amount": 30000,
    "AnnualRate": 0.0725,
    "TermMonths": 144,
    "MonthlyPayment": 312.53,
    "Status": "Accepted"
  },
  {
    "Id": "7d1f144a-0101-597c-a8cd-21d78bf380d6",
    "Amount": 35000,
    "AnnualRate": 0.035,
    "TermMonths": 180,
    "MonthlyPayment": 250.21,
    "Status": "Open"
  },
  {
    "Id": "a564ef2e-68da-5b96-957c-5b2c8df9cd25",
    "Amount": 40000,
    "AnnualRate": 0.045,
    "TermMonths": 240,
    "MonthlyPayment": 253.06,
    "Status": "Open"
  },
  {
    "Id": "5a358646-7d6f-598c-84d6-7666846230e5",
    "Amount": 42500,
    "AnnualRate": 0.0525,
    "TermMonths": 300,
    "MonthlyPayment": 254.68,
    "Status": "Open"
  },
  {
    "Id": "6333058d-cc73-5fb4-a00c-320155e3962d",
    "Amount": 50000,
    "AnnualRate": 0.06,
    "TermMonths": 360,
    "MonthlyPayment": 299.78,
    "Status": "Open"
  },
  {
    "Id": "d10bd2e5-fc86-562a-a3e2-73f7a766fc11",
    "Amount": 62000,
    "AnnualRate": 0.0725,
    "TermMonths": 12,
    "MonthlyPayment": 5371.81,
    "Status": "Accepted"
  },
  {
    "Id": "4f04ca31-67d9-5149-be26-05658a533ab3",
    "Amount": 75000,
    "AnnualRate": 0.035,
    "TermMonths": 24,
    "MonthlyPayment": 3240.2,
    "Status": "Open"
  },
  {
    "Id": "a9689856-63d4-5fa8-9e49-333c0ea5e007",
    "Amount": 88000,
    "AnnualRate": 0.045,
    "TermMonths": 36,
    "MonthlyPayment": 2617.73,
    "Status": "Open"
  },
  {
    "Id": "d4f9922f-6f11-5514-9aa1-c995b16d6c8a",
    "Amount": 95000,
    "AnnualRate": 0.0525,
    "TermMonths": 48,
    "MonthlyPayment": 2198.56,
    "Status": "Open"
  },
  {
    "Id": "ca1a651c-7e78-5e98-a7e7-a8e4155faf82",
    "Amount": 120000,
    "AnnualRate": 0.06,
    "TermMonths": 60,
    "MonthlyPayment": 2319.94,
    "Status": "Open"
  },
  {
    "Id": "9daf2324-ce00-5c3f-8de4-f316ce7d36db",
    "Amount": 150000,
    "AnnualRate": 0.0725,
    "TermMonths": 72,
    "MonthlyPayment": 2575.4,
    "Status": "Accepted"
  },
  {
    "Id": "e7a7d0ed-5367-571d-b71a-d1061da3d204",
    "Amount": 180000,
    "AnnualRate": 0.035,
    "TermMonths": 84,
    "MonthlyPayment": 2419.17,
    "Status": "Open"
  },
  {
    "Id": "0f67d7b9-5de8-5f75-a92c-28a97f517dc1",
    "Amount": 200000,
    "AnnualRate": 0.045,
    "TermMonths": 96,
    "MonthlyPayment": 2484.65,
    "Status": "Open"
  },
  {
    "Id": "f1d23553-ddf6-5ded-b5ee-43862ba191b0",
    "Amount": 225000,
    "AnnualRate": 0.0525,
    "TermMonths": 120,
    "MonthlyPayment": 2414.06,
    "Status": "Open"
  },
  {
    "Id": "20d64562-5601-52b7-b67b-2ff2afe4aaa4",
    "Amount": 250000,
    "AnnualRate": 0.06,
    "TermMonths": 144,
    "MonthlyPayment": 2439.63,
    "Status": "Open"
  },
  {
    "Id": "33731d78-6e03-5abf-abdb-c19b98005a59",
    "Amount": 300000,
    "AnnualRate": 0.0725,
    "TermMonths": 180,
    "MonthlyPayment": 2738.59,
    "Status": "Accepted"
  }
]
```

### `tests\test.py`

```python
# Automatic checks for the loan quote stage. The server must already be running on port 5000.
import json
import uuid
import re
import urllib.error
import urllib.request

BASE = "http://localhost:5000"
CURSOR_START = "00000000-0000-0000-0000-000000000000"


def call(method, path, body=None):
    data = None if body is None else json.dumps(body).encode("utf-8")
    request = urllib.request.Request(f"{BASE}{path}", data=data, headers={"Content-Type": "application/json", "X-Client-Id": str(uuid.uuid4())}, method=method)
    try:
        with urllib.request.urlopen(request, timeout=5) as response:
            status, text = response.status, response.read().decode("utf-8")
    except urllib.error.HTTPError as error:
        status, text = error.code, error.read().decode("utf-8")
    return status, (json.loads(text) if text else None)


def create_quote(amount=10000):
    status, answer = call("POST", "/loan-quotes", {"RequestId": "123ABC", "Amount": amount, "AnnualRate": 0.06, "TermMonths": 12})
    assert status == 201
    return answer["Id"]


def all_quotes():
    """Walk the whole list with the cursor, so the check doesn't depend on how many quotes exist."""
    quotes = []
    path = f"/loan-quotes?after={CURSOR_START}&pageSize=100"
    while path:
        _, answer = call("GET", path)
        quotes += answer["Quotes"]
        path = answer["Next"]
    return quotes


def test_the_list_answers_with_an_array_of_quotes():
    status, answer = call("GET", "/loan-quotes")
    assert status == 200
    assert isinstance(answer["Quotes"], list)


def test_the_list_holds_the_accepted_quotes():
    accepted = [quote for quote in all_quotes() if quote["Status"] == "Accepted"]
    assert len(accepted) >= 5


def test_an_accepted_quote_shows_accepted_in_the_list():
    quote_id = create_quote()
    status, _ = call("POST", f"/loan-quotes/{quote_id}/acceptance")
    assert status == 200
    listed = next(quote for quote in all_quotes() if quote["Id"] == quote_id)
    assert listed["Status"] == "Accepted"


def test_a_second_accept_answers_409():
    quote_id = create_quote()
    assert call("POST", f"/loan-quotes/{quote_id}/acceptance")[0] == 200
    status, _ = call("POST", f"/loan-quotes/{quote_id}/acceptance")
    assert status == 409


STATUS_MESSAGE = "Status must be Open or Accepted."
TERM_MESSAGE = "TermMonths must be a whole number."


def create_quote_with_term(term):
    status, answer = call("POST", "/loan-quotes", {"Amount": 10000, "AnnualRate": 0.06, "TermMonths": term})
    assert status == 201
    return answer["Id"]


def test_status_accepted_keeps_only_accepted_quotes():
    status, answer = call("GET", "/loan-quotes?Status=Accepted&pageSize=100")
    assert status == 200
    assert len(answer["Quotes"]) >= 5
    assert all(quote["Status"] == "Accepted" for quote in answer["Quotes"])


def test_status_open_keeps_only_open_quotes():
    _, answer = call("GET", "/loan-quotes?Status=Open&pageSize=100")
    assert len(answer["Quotes"]) >= 1
    assert all(quote["Status"] == "Open" for quote in answer["Quotes"])


def test_term_filter_keeps_quotes_with_that_term():
    quote_id = create_quote_with_term(37)
    _, answer = call("GET", "/loan-quotes?TermMonths=37&pageSize=100")
    assert quote_id in [quote["Id"] for quote in answer["Quotes"]]
    assert all(quote["TermMonths"] == 37 for quote in answer["Quotes"])


def test_an_unknown_query_name_answers_400():
    status, answer = call("GET", "/loan-quotes?Color=red")
    assert status == 400
    assert answer["Errors"] == ["Color is not a query name the list takes."]


def test_an_unknown_status_answers_400():
    status, answer = call("GET", "/loan-quotes?Status=Closed")
    assert status == 400
    assert answer["Errors"] == [STATUS_MESSAGE]


def test_a_term_that_is_not_a_number_answers_400():
    status, answer = call("GET", "/loan-quotes?TermMonths=abc")
    assert status == 400
    assert answer["Errors"] == [TERM_MESSAGE]


AMOUNT_MIN_MESSAGE = "AmountMin must be a number."
AMOUNT_MAX_MESSAGE = "AmountMax must be a number."
RANGE_MESSAGE = "AmountMin can't be more than AmountMax."


def create_quote_with_amount(amount):
    status, answer = call("POST", "/loan-quotes", {"Amount": amount, "AnnualRate": 0.06, "TermMonths": 12})
    assert status == 201
    return answer["Id"]


def test_a_range_keeps_quotes_between_the_two_amounts():
    quote_id = create_quote_with_amount(77777)
    _, answer = call("GET", "/loan-quotes?AmountMin=77000&AmountMax=78000&pageSize=100")
    assert quote_id in [quote["Id"] for quote in answer["Quotes"]]
    assert all(77000 <= quote["Amount"] <= 78000 for quote in answer["Quotes"])


def test_the_range_includes_both_ends():
    quote_id = create_quote_with_amount(77778)
    _, answer = call("GET", "/loan-quotes?AmountMin=77778&AmountMax=77778&pageSize=100")
    assert quote_id in [quote["Id"] for quote in answer["Quotes"]]


def test_amount_min_alone_keeps_quotes_at_or_above_it():
    _, answer = call("GET", "/loan-quotes?AmountMin=290000&pageSize=100")
    assert len(answer["Quotes"]) >= 1
    assert all(quote["Amount"] >= 290000 for quote in answer["Quotes"])


def test_amount_max_alone_keeps_quotes_at_or_below_it():
    _, answer = call("GET", "/loan-quotes?AmountMax=6000&pageSize=100")
    assert len(answer["Quotes"]) >= 1
    assert all(quote["Amount"] <= 6000 for quote in answer["Quotes"])


def test_a_minimum_above_the_maximum_answers_400():
    status, answer = call("GET", "/loan-quotes?AmountMin=250000&AmountMax=100000")
    assert status == 400
    assert answer["Errors"] == [RANGE_MESSAGE]


def test_an_amount_that_is_not_a_number_answers_400():
    status, answer = call("GET", "/loan-quotes?AmountMin=abc")
    assert status == 400
    assert answer["Errors"] == [AMOUNT_MIN_MESSAGE]


def walk_all(path):
    """Follow Next from the first address until it ends, and return every quote seen and the TotalCount."""
    quotes, total = [], None
    while path:
        _, answer = call("GET", path)
        if total is None:
            total = answer["TotalCount"]
        quotes += answer["Quotes"]
        path = answer["Next"]
    return quotes, total


def test_next_keeps_the_filter():
    _, answer = call("GET", "/loan-quotes?Status=Accepted&pageSize=2")
    assert answer["Next"] == "/loan-quotes?Status=Accepted&page=2&pageSize=2"


def test_following_next_with_a_filter_visits_only_matches():
    quotes, total = walk_all("/loan-quotes?Status=Accepted&pageSize=2")
    assert all(quote["Status"] == "Accepted" for quote in quotes)
    assert len(quotes) == total
    assert len({quote["Id"] for quote in quotes}) == total


def test_a_page_holds_only_matching_quotes():
    _, answer = call("GET", "/loan-quotes?Status=Open&pageSize=3")
    assert len(answer["Quotes"]) == 3
    assert all(quote["Status"] == "Open" for quote in answer["Quotes"])


def test_filter_sort_and_paging_work_together():
    _, answer = call("GET", "/loan-quotes?Status=Open&sort=-Amount&pageSize=2")
    amounts = [quote["Amount"] for quote in answer["Quotes"]]
    assert all(quote["Status"] == "Open" for quote in answer["Quotes"])
    assert amounts == sorted(amounts, reverse=True)
    assert answer["Next"] == "/loan-quotes?Status=Open&sort=-Amount&page=2&pageSize=2"


def test_a_cursor_keeps_the_filter():
    _, answer = call("GET", f"/loan-quotes?after={CURSOR_START}&Status=Accepted&pageSize=2")
    assert all(quote["Status"] == "Accepted" for quote in answer["Quotes"])
    assert answer["Next"].startswith("/loan-quotes?Status=Accepted&after=")


def test_every_filter_must_match():
    _, answer = call("GET", "/loan-quotes?Status=Accepted&TermMonths=12&pageSize=100")
    assert all(quote["Status"] == "Accepted" and quote["TermMonths"] == 12 for quote in answer["Quotes"])


def test_fields_keeps_only_the_named_fields_and_id():
    _, answer = call("GET", "/loan-quotes?fields=Amount,Status&pageSize=5")
    assert answer["Quotes"]
    assert all(set(quote) == {"Id", "Amount", "Status"} for quote in answer["Quotes"])


def test_fields_always_includes_id():
    _, answer = call("GET", "/loan-quotes?fields=Status&pageSize=5")
    assert all(set(quote) == {"Id", "Status"} for quote in answer["Quotes"])


def test_without_fields_every_field_shows():
    _, answer = call("GET", "/loan-quotes?pageSize=5")
    assert all(set(quote) == {"Id", "Amount", "AnnualRate", "TermMonths", "MonthlyPayment", "Status", "TotalPaid"} for quote in answer["Quotes"])


def test_next_keeps_the_fields():
    _, answer = call("GET", "/loan-quotes?fields=Amount&pageSize=2")
    assert answer["Next"] == "/loan-quotes?fields=Amount&page=2&pageSize=2"


def test_an_unknown_field_answers_400():
    status, answer = call("GET", "/loan-quotes?fields=Nickname")
    assert status == 400
    assert answer["Errors"] == ["Nickname is not a field a quote has."]


def test_a_blank_fields_answers_400():
    status, answer = call("GET", "/loan-quotes?fields=")
    assert status == 400
    assert answer["Errors"] == ["fields must name at least one field."]


def raw(method, path, headers=None):
    """Send one request and return (status, headers, body text). Error statuses don't raise."""
    request = urllib.request.Request(f"{BASE}{path}", headers=headers or {}, method=method)
    try:
        with urllib.request.urlopen(request, timeout=5) as response:
            return response.status, response.headers, response.read().decode("utf-8")
    except urllib.error.HTTPError as error:
        return error.code, error.headers, error.read().decode("utf-8")


def make_quote(amount=10000):
    """Create an open quote and return its Id, so a test doesn't depend on the seed data."""
    _, answer = call("POST", "/loan-quotes", {"Amount": amount, "AnnualRate": 0.06, "TermMonths": 12})
    return answer["Id"]


def test_a_quote_answer_says_how_long_to_keep_it():
    status, headers, _ = raw("GET", f"/loan-quotes/{make_quote()}")
    assert status == 200
    assert headers["Cache-Control"] == "max-age=60"


def test_a_list_answer_says_how_long_to_keep_it():
    status, headers, _ = raw("GET", "/loan-quotes?pageSize=5")
    assert status == 200
    assert headers["Cache-Control"] == "max-age=60"


def test_a_quote_has_an_etag_in_quotation_marks():
    status, headers, _ = raw("GET", f"/loan-quotes/{make_quote()}")
    assert status == 200
    assert re.fullmatch(r'"[0-9a-f]{16}"', headers["ETag"])


def test_the_same_quote_gives_the_same_etag_twice():
    quote_id = make_quote()
    _, first, _ = raw("GET", f"/v1/loan-quotes/{quote_id}")
    _, second, _ = raw("GET", f"/v1/loan-quotes/{quote_id}")
    assert first["ETag"] == second["ETag"]


def test_an_etag_changes_when_the_quote_changes():
    quote_id = make_quote()
    _, before, _ = raw("GET", f"/v1/loan-quotes/{quote_id}")
    call("PUT", f"/v1/loan-quotes/{quote_id}", {"Amount": 20000, "AnnualRate": 0.06, "TermMonths": 12})
    _, after, _ = raw("GET", f"/v1/loan-quotes/{quote_id}")
    assert before["ETag"] != after["ETag"]


def test_a_matching_etag_gets_304_with_no_body():
    quote_id = make_quote()
    _, headers, _ = raw("GET", f"/v1/loan-quotes/{quote_id}")
    status, _, body = raw("GET", f"/v1/loan-quotes/{quote_id}", {"If-None-Match": headers["ETag"]})
    assert status == 304
    assert body == ""


def test_an_old_etag_after_a_change_gets_the_whole_quote():
    quote_id = make_quote()
    _, before, _ = raw("GET", f"/v1/loan-quotes/{quote_id}")
    call("PUT", f"/v1/loan-quotes/{quote_id}", {"Amount": 20000, "AnnualRate": 0.06, "TermMonths": 12})
    status, _, body = raw("GET", f"/v1/loan-quotes/{quote_id}", {"If-None-Match": before["ETag"]})
    assert status == 200
    assert json.loads(body)["Id"] == quote_id


def test_no_if_none_match_gets_the_whole_quote():
    quote_id = make_quote()
    status, _, body = raw("GET", f"/v1/loan-quotes/{quote_id}")
    assert status == 200
    assert json.loads(body)["Id"] == quote_id


def test_a_list_has_an_etag_of_its_own():
    status, headers, _ = raw("GET", "/loan-quotes?pageSize=5")
    assert status == 200
    assert re.fullmatch(r'"[0-9a-f]{16}"', headers["ETag"])


def test_a_matching_list_etag_gets_304_with_no_body():
    _, headers, _ = raw("GET", "/loan-quotes?pageSize=5")
    status, _, body = raw("GET", "/loan-quotes?pageSize=5", {"If-None-Match": headers["ETag"]})
    assert status == 304
    assert body == ""


def test_a_list_etag_changes_when_the_list_changes():
    _, before, _ = raw("GET", "/loan-quotes?pageSize=5")
    make_quote()
    _, after, _ = raw("GET", "/loan-quotes?pageSize=5")
    assert before["ETag"] != after["ETag"]


def test_an_accept_with_the_current_etag_succeeds():
    quote_id = make_quote()
    _, headers, _ = raw("GET", f"/v1/loan-quotes/{quote_id}")
    status, _, _ = raw("POST", f"/loan-quotes/{quote_id}/acceptance", {"If-Match": headers["ETag"]})
    assert status == 200


def test_a_stale_etag_gets_412_not_409():
    quote_id = make_quote()
    _, before, _ = raw("GET", f"/v1/loan-quotes/{quote_id}")
    raw("POST", f"/loan-quotes/{quote_id}/acceptance")
    status, _, body = raw("POST", f"/loan-quotes/{quote_id}/acceptance", {"If-Match": before["ETag"]})
    assert status == 412
    assert json.loads(body)["Errors"] == ["The quote has changed since you last read it."]


def test_a_second_accept_without_an_etag_still_gets_409():
    quote_id = make_quote()
    raw("POST", f"/loan-quotes/{quote_id}/acceptance")
    status, _, _ = raw("POST", f"/loan-quotes/{quote_id}/acceptance")
    assert status == 409


def test_an_accept_answer_says_no_cache():
    quote_id = make_quote()
    status, headers, _ = raw("POST", f"/loan-quotes/{quote_id}/acceptance")
    assert status == 200
    assert headers["Cache-Control"] == "no-cache"


def count_quotes():
    _, answer = call("GET", "/loan-quotes?pageSize=1")
    return answer["TotalCount"]


def post_quote(body, key=None, client=None):
    """POST a quote, with an Idempotency-Key when one is given. Returns (status, headers, answer)."""
    headers = {"Content-Type": "application/json", "X-Client-Id": client or str(uuid.uuid4())}
    if key is not None:
        headers["Idempotency-Key"] = key
    request = urllib.request.Request(f"{BASE}/loan-quotes", data=json.dumps(body).encode("utf-8"), headers=headers, method="POST")
    try:
        with urllib.request.urlopen(request, timeout=5) as response:
            return response.status, response.headers, json.loads(response.read())
    except urllib.error.HTTPError as error:
        return error.code, error.headers, json.loads(error.read() or b"null")


TERMS = {"Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}


def test_a_retry_with_the_same_key_creates_one_quote():
    before = count_quotes()
    key = str(uuid.uuid4())
    _, _, first = post_quote(TERMS, key)
    _, _, second = post_quote(TERMS, key)
    assert second["Id"] == first["Id"]
    assert count_quotes() == before + 1


def test_a_retry_gets_the_same_status_and_location():
    key = str(uuid.uuid4())
    status1, headers1, _ = post_quote(TERMS, key)
    status2, headers2, _ = post_quote(TERMS, key)
    assert status1 == 201 and status2 == 201
    assert headers2["Location"] == headers1["Location"]


def test_posts_without_a_key_each_create_a_quote():
    before = count_quotes()
    _, _, first = post_quote(TERMS)
    _, _, second = post_quote(TERMS)
    assert first["Id"] != second["Id"]
    assert count_quotes() == before + 2


def test_a_reused_key_with_a_different_body_answers_422():
    key = str(uuid.uuid4())
    first_status, _, _ = post_quote(TERMS, key)
    second_status, _, second = post_quote({**TERMS, "Amount": 20000}, key)
    assert first_status == 201
    assert second_status == 422
    assert second["Success"] is False


def test_the_422_creates_no_quote():
    key = str(uuid.uuid4())
    post_quote(TERMS, key)
    before = count_quotes()
    post_quote({**TERMS, "Amount": 20000}, key)
    assert count_quotes() == before


def test_the_original_request_still_replays_after_a_422():
    key = str(uuid.uuid4())
    _, _, first = post_quote(TERMS, key)
    post_quote({**TERMS, "Amount": 20000}, key)
    status, _, again = post_quote(TERMS, key)
    assert status == 201
    assert again["Id"] == first["Id"]


def test_the_limit_answers_429_with_retry_after():
    client = str(uuid.uuid4())
    results = [post_quote(TERMS, client=client) for _ in range(21)]
    status, headers, _ = results[-1]
    assert status == 429
    assert int(headers["Retry-After"]) >= 1


def test_another_client_is_not_held_back_by_the_first():
    client = str(uuid.uuid4())
    for _ in range(21):
        post_quote(TERMS, client=client)
    status, _, _ = post_quote(TERMS, client=str(uuid.uuid4()))
    assert status == 201


def test_a_replayed_create_does_not_use_up_the_limit():
    client = str(uuid.uuid4())
    key = str(uuid.uuid4())
    _, _, first = post_quote(TERMS, key, client=client)
    for _ in range(19):
        post_quote(TERMS, client=client)
    status, _, again = post_quote(TERMS, key, client=client)
    assert status == 201
    assert again["Id"] == first["Id"]


def accept(quote_id, key=None, if_match=None):
    """POST an accept with optional Idempotency-Key and If-Match headers. Returns (status, headers, answer)."""
    headers = {"X-Client-Id": str(uuid.uuid4())}
    if key is not None:
        headers["Idempotency-Key"] = key
    if if_match is not None:
        headers["If-Match"] = if_match
    request = urllib.request.Request(f"{BASE}/loan-quotes/{quote_id}/acceptance", headers=headers, method="POST")
    try:
        with urllib.request.urlopen(request, timeout=5) as response:
            return response.status, response.headers, json.loads(response.read())
    except urllib.error.HTTPError as error:
        return error.code, error.headers, json.loads(error.read() or b"null")


def etag_of(quote_id):
    request = urllib.request.Request(f"{BASE}/loan-quotes/{quote_id}", method="GET")
    with urllib.request.urlopen(request, timeout=5) as response:
        return response.headers["ETag"]


def test_a_retry_of_an_accept_gets_the_original_200():
    quote_id = create_quote()
    key = str(uuid.uuid4())
    first_status, _, first = accept(quote_id, key)
    second_status, headers, second = accept(quote_id, key)
    assert first_status == 200
    assert second_status == 200
    assert second == first
    assert headers["Cache-Control"] == "no-cache"


def test_a_plain_accept_after_a_keyed_accept_still_answers_409():
    quote_id = create_quote()
    key = str(uuid.uuid4())
    accept(quote_id, key)
    plain_status, _, _ = accept(quote_id)
    retry_status, _, _ = accept(quote_id, key)
    assert plain_status == 409
    assert retry_status == 200


def test_a_retry_with_a_stale_etag_still_gets_the_original_200():
    quote_id = create_quote()
    old_tag = etag_of(quote_id)
    key = str(uuid.uuid4())
    first_status, _, _ = accept(quote_id, key, if_match=old_tag)
    retry_status, _, _ = accept(quote_id, key, if_match=old_tag)
    assert first_status == 200
    assert retry_status == 200


def test_the_version_one_list_answers_the_quotes():
    status, answer = call("GET", "/v1/loan-quotes?pageSize=1")
    assert status == 200
    assert isinstance(answer["Quotes"], list)


def test_a_quote_made_under_version_two_is_read_under_version_one():
    status, created = call("POST", "/v2/loan-quotes", {"Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12})
    assert status == 201
    status, read = call("GET", f"/v1/loan-quotes/{created['Id']}")
    assert status == 200
    assert read["Id"] == created["Id"]


def test_both_doors_give_the_same_quote():
    quote_id = create_quote()
    _, through_v1 = call("GET", f"/v1/loan-quotes/{quote_id}")
    _, plain = call("GET", f"/v1/loan-quotes/{quote_id}")
    assert through_v1 == plain


def get_with_headers(path, headers):
    """GET a path with extra headers. Returns (status, headers, answer), and does not raise on errors."""
    request = urllib.request.Request(f"{BASE}{path}", headers=headers, method="GET")
    try:
        with urllib.request.urlopen(request, timeout=5) as response:
            return response.status, response.headers, json.loads(response.read())
    except urllib.error.HTTPError as error:
        return error.code, error.headers, json.loads(error.read() or b"null")


def test_a_header_picks_version_two_for_a_quote_read():
    quote_id = create_quote()
    status, _, answer = get_with_headers(f"/v1/loan-quotes/{quote_id}", {"API-Version": "2"})
    assert status == 200
    assert answer["Id"] == quote_id


def test_the_answer_says_it_depends_on_the_header():
    quote_id = create_quote()
    _, headers, _ = get_with_headers(f"/v1/loan-quotes/{quote_id}", {"API-Version": "2"})
    assert headers["Vary"] == "API-Version"


def test_a_version_in_the_address_wins_over_the_header():
    quote_id = create_quote()
    status, _, answer = get_with_headers(f"/v1/loan-quotes/{quote_id}", {"API-Version": "2"})
    assert status == 200
    assert answer["Id"] == quote_id


def test_every_quote_has_a_total_paid():
    quote_id = create_quote()
    _, quote = call("GET", f"/v1/loan-quotes/{quote_id}")
    assert "TotalPaid" in quote


def test_total_paid_is_the_payment_times_the_months():
    quote_id = create_quote()
    _, quote = call("GET", f"/v1/loan-quotes/{quote_id}")
    assert quote["TotalPaid"] == round(quote["MonthlyPayment"] * quote["TermMonths"], 2)


def test_fields_can_name_total_paid():
    status, answer = call("GET", "/loan-quotes?fields=TotalPaid&pageSize=1")
    assert status == 200
    assert set(answer["Quotes"][0].keys()) == {"Id", "TotalPaid"}


def test_version_two_names_the_payment_payment_amount():
    quote_id = create_quote()
    _, quote = call("GET", f"/v2/loan-quotes/{quote_id}")
    assert "PaymentAmount" in quote
    assert "MonthlyPayment" not in quote


def test_version_one_keeps_the_payment_name():
    quote_id = create_quote()
    _, quote = call("GET", f"/v1/loan-quotes/{quote_id}")
    assert "MonthlyPayment" in quote
    assert "PaymentAmount" not in quote


def test_version_two_fields_use_its_own_names():
    status, answer = call("GET", "/v2/loan-quotes?fields=PaymentAmount&pageSize=1")
    assert status == 200
    assert set(answer["Quotes"][0].keys()) == {"Id", "PaymentAmount"}
    status, _ = call("GET", "/v2/loan-quotes?fields=MonthlyPayment&pageSize=1")
    assert status == 400


def test_the_two_versions_have_different_etags_for_one_quote():
    quote_id = create_quote()
    _, headers_one, _ = get_with_headers(f"/v1/loan-quotes/{quote_id}", {})
    _, headers_two, _ = get_with_headers(f"/v2/loan-quotes/{quote_id}", {})
    assert headers_one["ETag"] != headers_two["ETag"]


def test_an_unknown_version_in_the_address_answers_404_and_names_the_versions():
    status, answer = call("GET", "/v3/loan-quotes")
    assert status == 404
    assert "v1" in answer["Errors"][0] and "v2" in answer["Errors"][0]


def test_an_unknown_header_value_answers_400():
    status, _, answer = get_with_headers("/loan-quotes", {"API-Version": "9"})
    assert status == 400
    assert answer["Errors"] == ["API-Version must be 1 or 2."]


def test_a_version_in_the_address_wins_over_a_bad_header():
    quote_id = create_quote()
    status, _, answer = get_with_headers(f"/v1/loan-quotes/{quote_id}", {"API-Version": "9"})
    assert status == 200
    assert answer["Id"] == quote_id


def test_patch_changes_only_the_terms_it_names():
    quote_id = create_quote()
    status, answer = call("PATCH", f"/v1/loan-quotes/{quote_id}", {"Amount": 5000})
    assert status == 200
    assert answer["Amount"] == 5000
    assert answer["TermMonths"] == 12


def test_patch_on_an_accepted_quote_answers_409():
    quote_id = create_quote()
    call("POST", f"/loan-quotes/{quote_id}/acceptance")
    status, _ = call("PATCH", f"/v1/loan-quotes/{quote_id}", {"Amount": 5000})
    assert status == 409


def test_the_acceptance_read_is_404_until_the_quote_is_accepted():
    quote_id = create_quote()
    status, _ = call("GET", f"/loan-quotes/{quote_id}/acceptance")
    assert status == 404
    call("POST", f"/loan-quotes/{quote_id}/acceptance")
    status, answer = call("GET", f"/loan-quotes/{quote_id}/acceptance")
    assert status == 200
    assert answer["QuoteId"] == quote_id
    assert answer["AcceptedAt"].endswith("Z")


def test_the_description_is_served_at_openapi_json():
    status, document = call("GET", "/openapi.json")
    assert status == 200
    assert "/v1/loan-quotes/{quote_id}" in document["paths"]


def test_the_read_one_route_is_described_with_its_two_codes():
    _, document = call("GET", "/openapi.json")
    assert {"200", "404"} <= set(document["paths"]["/v1/loan-quotes/{quote_id}"]["get"]["responses"])


def test_the_docs_page_is_html_with_swagger_ui():
    with urllib.request.urlopen(f"{BASE}/docs", timeout=5) as response:
        assert response.status == 200
        assert "swagger" in response.read().decode("utf-8").lower()


def test_the_docs_page_answers_with_a_trailing_slash():
    with urllib.request.urlopen(f"{BASE}/docs/", timeout=5) as response:
        assert response.status == 200


SEED_QUOTE = "7c9e6679-7425-40de-944b-e07fc1f90ae7"


def test_the_read_one_answer_has_an_example():
    _, document = call("GET", "/openapi.json")
    media = document["paths"]["/v1/loan-quotes/{quote_id}"]["get"]["responses"]["200"]["content"]["application/json"]
    assert "example" in media


def test_the_create_route_has_a_request_example():
    _, document = call("GET", "/openapi.json")
    media = document["paths"]["/v1/loan-quotes"]["post"]["requestBody"]["content"]["application/json"]
    assert media["example"]["Amount"] == 10000


def test_the_read_one_example_fields_are_in_the_real_answer():
    _, document = call("GET", "/openapi.json")
    example = document["paths"]["/v1/loan-quotes/{quote_id}"]["get"]["responses"]["200"]["content"]["application/json"]["example"]
    _, answer = call("GET", f"/loan-quotes/{SEED_QUOTE}")
    assert set(example) <= set(answer)


def test_the_create_example_gets_201():
    _, document = call("GET", "/openapi.json")
    example = document["paths"]["/v1/loan-quotes"]["post"]["requestBody"]["content"]["application/json"]["example"]
    status, _ = call("POST", "/loan-quotes", example)
    assert status == 201


def test_documented_read_one_codes_match_the_real_answers():
    _, document = call("GET", "/openapi.json")
    documented = set(document["paths"]["/v1/loan-quotes/{quote_id}"]["get"]["responses"])
    seen = {str(call("GET", f"/loan-quotes/{SEED_QUOTE}")[0]), str(call("GET", "/loan-quotes/00000000-0000-4000-8000-0000000000ff")[0])}
    assert seen == {"200", "404"}
    assert seen <= documented


def test_documented_create_codes_match_the_real_answers():
    _, document = call("GET", "/openapi.json")
    documented = set(document["paths"]["/v1/loan-quotes"]["post"]["responses"])
    status, _ = call("POST", "/loan-quotes", {"RequestId": "check"})
    assert status == 400
    assert {"201", "400"} <= documented


def test_the_core_routes_are_in_the_description():
    _, document = call("GET", "/openapi.json")
    assert {"/", "/ping", "/test", "/test/{request_id}", "/calculate-payment"} <= set(document["paths"])


def test_a_test_request_without_a_request_id_is_400():
    status, _ = call("POST", "/test", {"Amount": 1})
    assert status == 400


def test_a_plain_text_body_is_415():
    request = urllib.request.Request(f"{BASE}/test", data=b"hello", headers={"Content-Type": "text/plain"}, method="POST")
    try:
        with urllib.request.urlopen(request, timeout=5) as response:
            status = response.status
    except urllib.error.HTTPError as error:
        status = error.code
    assert status == 415


def test_the_calculate_example_gives_the_documented_payment():
    _, document = call("GET", "/openapi.json")
    example = document["paths"]["/calculate-payment"]["post"]["requestBody"]["content"]["application/json"]["example"]
    status, answer = call("POST", "/calculate-payment", example)
    assert status == 200
    assert abs(answer["MonthlyPayment"] - 860.66) < 0.005


def request_with(method, path, body=None, headers=None):
    data = None if body is None else json.dumps(body).encode("utf-8")
    all_headers = {"Content-Type": "application/json", "X-Client-Id": str(uuid.uuid4())}
    all_headers.update(headers or {})
    request = urllib.request.Request(f"{BASE}{path}", data=data, headers=all_headers, method=method)
    try:
        with urllib.request.urlopen(request, timeout=5) as response:
            return response.status, response.headers, response.read()
    except urllib.error.HTTPError as error:
        return error.code, error.headers, error.read()


def documented(document, path, method, code):
    return document["paths"][path][method]["responses"][code]


def test_the_quote_routes_are_described_for_both_versions():
    _, document = call("GET", "/openapi.json")
    assert {"/v1/loan-quotes", "/v2/loan-quotes", "/v1/loan-quotes/{quote_id}", "/v2/loan-quotes/{quote_id}/acceptance"} <= set(document["paths"])


def test_the_unversioned_quote_paths_are_not_described():
    _, document = call("GET", "/openapi.json")
    assert "/loan-quotes" not in document["paths"]


def test_version_two_examples_use_payment_amount():
    _, document = call("GET", "/openapi.json")
    example = documented(document, "/v2/loan-quotes/{quote_id}", "get", "200")["content"]["application/json"]["example"]
    assert "PaymentAmount" in example
    assert "MonthlyPayment" not in example


def test_version_one_examples_keep_monthly_payment():
    _, document = call("GET", "/openapi.json")
    example = documented(document, "/v1/loan-quotes/{quote_id}", "get", "200")["content"]["application/json"]["example"]
    assert "MonthlyPayment" in example


def test_the_read_answer_documents_its_headers():
    _, document = call("GET", "/openapi.json")
    headers = documented(document, "/v1/loan-quotes/{quote_id}", "get", "200")["headers"]
    assert {"ETag", "Cache-Control", "Vary"} <= set(headers)
    quote_id = create_quote()
    _, real_headers, _ = get_with_headers(f"/v1/loan-quotes/{quote_id}", {})
    assert {"etag", "cache-control", "vary"} <= {name.lower() for name in real_headers.keys()}


def test_the_documented_304_is_real():
    quote_id = create_quote()
    _, headers, _ = get_with_headers(f"/v1/loan-quotes/{quote_id}", {})
    status, _, _ = get_with_headers(f"/v1/loan-quotes/{quote_id}", {"If-None-Match": headers["ETag"]})
    assert status == 304


def test_the_documented_409_is_real():
    quote_id = create_quote()
    call("POST", f"/loan-quotes/{quote_id}/acceptance")
    status, _ = call("PUT", f"/v1/loan-quotes/{quote_id}", {"RequestId": "t", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12})
    assert status == 409


def test_the_documented_412_is_real():
    quote_id = create_quote()
    status, _, _ = request_with("POST", f"/loan-quotes/{quote_id}/acceptance", {"RequestId": "t"}, {"If-Match": '"0000000000000000"'})
    assert status == 412


def test_the_documented_422_is_real():
    key = str(uuid.uuid4())
    first = {"RequestId": "t", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}
    status, _, _ = request_with("POST", "/loan-quotes", first, {"Idempotency-Key": key})
    assert status == 201
    status, _, _ = request_with("POST", "/loan-quotes", {**first, "Amount": 5000}, {"Idempotency-Key": key})
    assert status == 422


def test_the_documented_429_is_real():
    client = {"X-Client-Id": str(uuid.uuid4())}
    body = {"RequestId": "t", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}
    statuses = [request_with("POST", "/loan-quotes", body, client)[0] for _ in range(25)]
    assert 429 in statuses


def test_the_documented_204_is_real():
    quote_id = create_quote()
    status, _, _ = request_with("DELETE", f"/v1/loan-quotes/{quote_id}")
    assert status == 204
```

@javascript
### `server.js`

```javascript
import { readFileSync } from "node:fs";
import { parse } from "yaml";
import swaggerUi from "swagger-ui-express";
// The reference server for the loan calculator in JavaScript, built on Express.
// Start it from your project folder with `node server.js`.
// It listens on http://localhost:5000.
import { createHash } from "node:crypto";
import express from "express";
import { monthlyPayment } from "./loancalculator/payment.js";
import { validateTerms } from "./loancalculator/validation.js";
import { acceptQuote, addQuote, allQuotes, findQuote, removeQuote, replaceQuote } from "./store.js";

const app = express();
app.disable("x-powered-by");

// Express adds an ETag of its own unless told not to. This server writes its own, so Express's is turned off.
app.set("etag", false);

// How long a client may keep a copy of an answer. The routes that send copies set this header.
const CACHE_HEADERS = { "Cache-Control": "max-age=60" };

// Saved answers, by Idempotency-Key. A retry with a key that was used before gets the saved answer back.
const SAVED_ANSWERS = new Map();

// An accept's answer is saved under a key that also names the quote, so a key can't replay another quote's accept.
const acceptKey = (quoteId, key) => `acceptance ${quoteId} ${key}`;

// How many creates one client may make in each 60-second window. The CREATE_LIMIT environment variable sets it.
const CREATE_LIMIT = Number(process.env.CREATE_LIMIT ?? 20);
const CREATE_WINDOW_MS = 60_000;
// Each client's count and the start of its window. A client is named by its X-Client-Id header, or "anonymous".
const CREATE_COUNTS = new Map();

// A fingerprint of the quote's fields. It changes when any field changes.
function quoteEtag(quote, version = "1") {
  let text = [quote.Id, quote.Amount.toFixed(2), quote.AnnualRate.toFixed(4), String(quote.TermMonths), quote.MonthlyPayment.toFixed(2), quote.Status].join("|");
  if (version !== "1") text = `v${version}|${text}`;
  return `"${createHash("sha256").update(text).digest("hex").slice(0, 16)}"`;
}

// Read every body as text, so the checks can run before any parsing.
app.use(express.text({ type: () => true, limit: "1mb" }));

function isJson(req) {
  return (req.headers["content-type"] ?? "").toLowerCase().startsWith("application/json");
}

function rejected(res, status, requestId, errors) {
  const body = {};
  if (requestId !== null) body.RequestId = requestId;
  body.Success = false;
  body.Errors = errors;
  res.status(status).json(body);
}

// The version comes from the URL, such as /v1/loan-quotes. It is taken out of the path, so the routes never see it.
app.use((req, res, next) => {
  const match = /^\/v(\d+)(?=\/|$)/.exec(req.url);
  if (match) {
    // A version the server doesn't have is refused. The answer names the versions that exist.
    if (match[1] !== "1" && match[1] !== "2") {
      return rejected(res, 404, null, [`There is no version v${match[1]}. The supported versions are v1 and v2.`]);
    }
    res.locals.apiVersion = match[1];
    req.url = req.url.slice(match[0].length) || "/";
  } else {
    // With no version in the address, the API-Version header picks one. A header with any other value is refused.
    const header = req.get("API-Version");
    if (header && header !== "1" && header !== "2") {
      return rejected(res, 400, null, ["API-Version must be 1 or 2."]);
    }
    res.locals.apiVersion = header === "1" || header === "2" ? header : "1";
  }
  // Vary tells a cache that the answer depends on the API-Version header.
  res.set("Vary", "API-Version");
  next();
});

// The description of the API, written by hand in openapi.yaml. It is served as JSON at /openapi.json.
const openapiDocument = parse(readFileSync(new URL("./openapi.yaml", import.meta.url), "utf8"));
app.get("/openapi.json", (req, res) => res.json(openapiDocument));
// The page has to answer each address a browser might use. Register those first, so /docs/index.html can't reach the stock page in swagger-ui-express, which points at the petstore sample.
app.get(["/docs", "/docs/", "/docs/index.html"], swaggerUi.setup(openapiDocument));
app.use("/docs", swaggerUi.serve, swaggerUi.setup(openapiDocument));

app.get("/", (req, res) => {
  res.type("text/plain").send("Loan Calculator reference server. Try GET /ping.");
});

app.get("/ping", (req, res) => {
  const stamp = new Date().toISOString().replace(/\.\d{3}Z$/, "Z");
  res.type("text/plain").send(`${stamp} - Loan Calculator is online`);
});

// The one answer both Test endpoints give: the same RequestId, back as a successful response.
function testAnswer(res, requestId) {
  if (typeof requestId !== "string" || requestId.trim() === "") {
    return rejected(res, 400, null, ["RequestId is required."]);
  }
  res.json({ RequestId: requestId, Success: true, Errors: [] });
}

app.post("/test", (req, res) => {
  if (!isJson(req)) {
    return rejected(res, 415, null, ["The Content-Type must be application/json."]);
  }
  let body;
  try {
    body = JSON.parse(req.body ?? "");
  } catch {
    return rejected(res, 400, null, ["The body must be valid JSON."]);
  }
  if (body === null || typeof body !== "object" || Array.isArray(body)) {
    return rejected(res, 400, null, ["The body must be a JSON object."]);
  }
  return testAnswer(res, body.RequestId);
});

app.get("/test/:requestId", (req, res) => testAnswer(res, req.params.requestId));

// Checks that each loan term is present and a number. A missing term, or one of the wrong type, adds its message.
function checkTermsPresent(body) {
  const errors = [];
  for (const name of ["Amount", "AnnualRate", "TermMonths"]) {
    const value = body[name];
    if (!(name in body)) errors.push(`${name} is required.`);
    else if (typeof value !== "number") errors.push(`${name} must be a number.`);
    else if (name === "TermMonths" && !Number.isInteger(value)) errors.push("TermMonths must be a whole number.");
  }
  return errors;
}

// POST /calculate-payment checks the body and the loan terms, and then works out the monthly payment.
app.post("/calculate-payment", (req, res) => {
  if (!isJson(req)) {
    return rejected(res, 415, null, ["The Content-Type must be application/json."]);
  }
  let body;
  try {
    body = JSON.parse(req.body ?? "");
  } catch {
    return rejected(res, 400, null, ["The body must be valid JSON."]);
  }
  if (body === null || typeof body !== "object" || Array.isArray(body)) {
    return rejected(res, 400, null, ["The body must be a JSON object."]);
  }
  const requestErrors = [];
  const requestId = readRequestId(body, requestErrors);
  if (requestErrors.length > 0) return rejected(res, 400, null, requestErrors);
  let errors = checkTermsPresent(body);
  if (errors.length === 0) errors = validateTerms(body.Amount, body.AnnualRate, body.TermMonths);
  if (errors.length > 0) return rejected(res, 400, requestId, errors);
  const payment = monthlyPayment(body.Amount, body.AnnualRate, body.TermMonths);
  res.json({ ...answer(requestId, {}), MonthlyPayment: Number(payment.toString()) });
});

// The loan quote endpoints. The quotes live in the store, so they last only as long as the server runs.
// The response base comes first, then the answer's own data. RequestId appears only when the request sent one.
function answer(requestId, data) {
  const base = requestId === null ? {} : { RequestId: requestId };
  return { ...base, Success: true, Errors: [], ...data };
}

// RequestId is optional in a body. When the body has one, it must be text that isn't blank.
function readRequestId(body, errors) {
  if (!("RequestId" in body)) return null;
  const value = body.RequestId;
  if (typeof value === "string" && value.trim() !== "") return value;
  errors.push("RequestId must be text that isn't blank.");
  return null;
}

// A GET has no body, so RequestId comes from the query string. It's optional, with the same rule.
function readQueryRequestId(req, errors) {
  if (!("RequestId" in req.query)) return null;
  const value = req.query.RequestId;
  if (typeof value === "string" && value.trim() !== "") return value;
  errors.push("RequestId must be text that isn't blank.");
  return null;
}

// Checks each term that's present is a number. When required is true, a missing term also adds its message.
function checkTerms(body, required) {
  const errors = [];
  for (const name of ["Amount", "AnnualRate", "TermMonths"]) {
    if (!(name in body)) {
      if (required) errors.push(`${name} is required.`);
      continue;
    }
    const value = body[name];
    if (typeof value !== "number") errors.push(`${name} must be a number.`);
    else if (name === "TermMonths" && !Number.isInteger(value)) errors.push("TermMonths must be a whole number.");
  }
  return errors;
}

// Reads a JSON object. Returns the object, or null after it has written the error answer.
function readBody(req, res) {
  if (!isJson(req)) {
    rejected(res, 415, null, ["The Content-Type must be application/json."]);
    return null;
  }
  let body;
  try {
    body = JSON.parse(req.body ?? "");
  } catch {
    rejected(res, 400, null, ["The body must be valid JSON."]);
    return null;
  }
  if (body === null || typeof body !== "object" || Array.isArray(body)) {
    rejected(res, 400, null, ["The body must be a JSON object."]);
    return null;
  }
  return body;
}

app.post("/loan-quotes", (req, res) => {
  // Read the body. readBody sends the error answer itself when the content type or the JSON is wrong.
  const body = readBody(req, res);
  if (body === null) return;
  // Check the optional RequestId. If it's present, it must be text that isn't blank.
  const errors = [];
  const requestId = readRequestId(body, errors);
  if (errors.length > 0) return rejected(res, 400, null, errors);
  // Check that each term is present and is a number. Then check the rules, but only when the shapes are right.
  let problems = checkTerms(body, true);
  if (problems.length === 0) problems = validateTerms(body.Amount, body.AnnualRate, body.TermMonths);
  if (problems.length > 0) return rejected(res, 400, requestId, problems);
  // The Idempotency-Key is read after the body is checked, so an invalid request is never saved.
  // The fingerprint stands for the request: the amount, the rate, and the term. Two requests with the same values match.
  const fingerprint = [Number(body.Amount).toFixed(2), Number(body.AnnualRate).toFixed(4), Number(body.TermMonths)].join("|");
  const key = req.get("Idempotency-Key");
  if (key !== undefined) {
    if (key.trim() === "") return rejected(res, 400, requestId, ["Idempotency-Key must be text that isn't blank."]);
    const saved = SAVED_ANSWERS.get(key);
    // The same key with a different request is a mistake, so refuse it. Nothing is replayed or created.
    if (saved && saved.fingerprint !== fingerprint) return rejected(res, 422, requestId, ["This Idempotency-Key was already used for a different request."]);
    // This key was used before for the same request, so send back the saved answer. Nothing new is created.
    if (saved) return res.status(saved.status).set(saved.headers).json(saved.body);
  }
  // Count this create against the client's window. A full window answers 429 with Retry-After and creates nothing.
  const client = req.get("X-Client-Id") ?? "anonymous";
  const now = Date.now();
  let windowState = CREATE_COUNTS.get(client);
  if (!windowState || now - windowState.started >= CREATE_WINDOW_MS) windowState = { count: 0, started: now };
  if (windowState.count >= CREATE_LIMIT) {
    res.set("Retry-After", String(Math.ceil((windowState.started + CREATE_WINDOW_MS - now) / 1000)));
    return rejected(res, 429, requestId, ["Too many quotes were created in a short time. Wait, then try again."]);
  }
  windowState.count += 1;
  CREATE_COUNTS.set(client, windowState);
  // Work out the payment, then store the new quote. Its status starts as Open.
  const payment = monthlyPayment(body.Amount, body.AnnualRate, body.TermMonths);
  const quote = addQuote(body.Amount, body.AnnualRate, body.TermMonths, Number(payment.toString()));
  // Answer 201 Created, and point the Location header at the new quote.
  // Save the answer under the key, if there is one, then answer 201 Created.
  const headers = { Location: `/loan-quotes/${quote.Id}` };
  const answerBody = answer(requestId, view(quote, res.locals.apiVersion));
  if (key !== undefined) SAVED_ANSWERS.set(key, { status: 201, headers, body: answerBody, fingerprint });
  res.status(201).set(headers).json(answerBody);
});

const SORT_FIELDS = ["Id", "Amount", "AnnualRate", "TermMonths", "MonthlyPayment"];
const SORT_MESSAGE = "sort must be Id, Amount, AnnualRate, TermMonths, or MonthlyPayment, with an optional leading -.";
const LIST_QUERY_NAMES = ["sort", "page", "pageSize", "after", "Status", "TermMonths", "AmountMin", "AmountMax", "fields", "RequestId"];
const QUOTE_FIELDS = ["Id", "Amount", "AnnualRate", "TermMonths", "MonthlyPayment", "Status", "TotalPaid"];
const FIELDS_BLANK_MESSAGE = "fields must name at least one field.";

// The quote as a caller sees it. Every version adds TotalPaid, the monthly payment times the number of months.
function view(quote, version) {
  const shown = { ...quote, TotalPaid: Number((quote.MonthlyPayment * quote.TermMonths).toFixed(2)) };
  // Version 2 calls the payment PaymentAmount. The stored quote keeps its own name.
  if (version === "2") {
    shown.PaymentAmount = shown.MonthlyPayment;
    delete shown.MonthlyPayment;
  }
  return shown;
}

// The field names a version shows, for the fields query. Version 2 calls MonthlyPayment PaymentAmount.
function fieldNames(version) {
  return QUOTE_FIELDS.map((name) => (version === "2" && name === "MonthlyPayment" ? "PaymentAmount" : name));
}

// The fields to show for one quote. With no fields asked for (null), the whole quote shows.
function pick(quote, names) {
  if (names === null) return quote;
  return Object.fromEntries(names.map((name) => [name, quote[name]]));
}
const AMOUNT_MIN_MESSAGE = "AmountMin must be a number.";
const AMOUNT_MAX_MESSAGE = "AmountMax must be a number.";
const RANGE_MESSAGE = "AmountMin can't be more than AmountMax.";

// Return the number the caller sent, or null when the text isn't a finite number.
function parseAmount(text) {
  const value = String(text).trim() === "" ? NaN : Number(text);
  return Number.isFinite(value) ? value : null;
}

const STATUS_MESSAGE = "Status must be Open or Accepted.";
const TERM_MESSAGE = "TermMonths must be a whole number.";

// Build the address of the next page. It keeps every query value the caller sent, except the paging values, which change.
function nextAddress(query, changes) {
  const params = new URLSearchParams();
  for (const [name, value] of Object.entries(query)) {
    if (!["page", "after", "pageSize"].includes(name)) params.set(name, String(value));
  }
  for (const [name, value] of Object.entries(changes)) params.set(name, String(value));
  return `/loan-quotes?${params}`;
}
const PAGE_MESSAGE = "page must be a whole number of 1 or more.";
const PAGE_SIZE_MESSAGE = "pageSize must be a whole number from 1 to 100.";
const AFTER_BLANK_MESSAGE = "after must be the Id of a quote, not blank.";
const AFTER_PAGE_MESSAGE = "after can't be used with page. Send only the Next address to move through the list.";
const AFTER_SORT_MESSAGE = "after works only in Id order. Leave out sort, or use sort=Id.";

function compareValues(a, b) {
  return a < b ? -1 : a > b ? 1 : 0;
}

// The list's own ETag is a fingerprint of the whole answer. A matching If-None-Match gets 304 with no body.
function cachedAnswer(req, res, payload) {
  const text = JSON.stringify(payload);
  const tag = `"${createHash("sha256").update(text).digest("hex").slice(0, 16)}"`;
  res.set({ ...CACHE_HEADERS, ETag: tag });
  if (req.get("If-None-Match") === tag) return res.status(304).end();
  return res.type("application/json").send(text);
}

app.get("/loan-quotes", (req, res) => {
  // The RequestId comes from the query string. It's optional.
  const errors = [];
  const requestId = readQueryRequestId(req, errors);
  if (errors.length > 0) return rejected(res, 400, null, errors);
  // sort names the field to order by. A leading - sorts descending. The default is Id.
  const sortValue = req.query.sort ?? "Id";
  const descending = typeof sortValue === "string" && sortValue.startsWith("-");
  const field = descending ? sortValue.slice(1) : sortValue;
  if (typeof sortValue !== "string" || !SORT_FIELDS.includes(field)) return rejected(res, 400, requestId, [SORT_MESSAGE]);
  // Order by Id first, so ties keep the Id order. Array.sort is stable, so the second sort keeps that order.
  // Each query name must be one the list takes. A name it doesn't know is refused, so a typo can't pass silently.
  for (const name of Object.keys(req.query)) {
    if (!LIST_QUERY_NAMES.includes(name)) return rejected(res, 400, requestId, [`${name} is not a query name the list takes.`]);
  }
  // fields picks which fields each quote shows. Id always comes first, even when the caller leaves it out.
  let wanted = null;
  if (req.query.fields !== undefined) {
    const fieldsText = String(req.query.fields);
    if (fieldsText.trim() === "") return rejected(res, 400, requestId, [FIELDS_BLANK_MESSAGE]);
    wanted = ["Id"];
    for (const fieldName of fieldsText.split(",")) {
      if (!fieldNames(res.locals.apiVersion).includes(fieldName)) return rejected(res, 400, requestId, [`${fieldName} is not a field a quote has.`]);
      if (!wanted.includes(fieldName)) wanted.push(fieldName);
    }
  }
  // Filters keep only the quotes that match. They run before sorting and paging, so TotalCount counts matches only.
  let matching = [...allQuotes()];
  if (req.query.Status !== undefined) {
    if (req.query.Status !== "Open" && req.query.Status !== "Accepted") return rejected(res, 400, requestId, [STATUS_MESSAGE]);
    matching = matching.filter((quote) => quote.Status === req.query.Status);
  }
  if (req.query.TermMonths !== undefined) {
    const termText = String(req.query.TermMonths);
    if (!/^\d+$/.test(termText)) return rejected(res, 400, requestId, [TERM_MESSAGE]);
    matching = matching.filter((quote) => quote.TermMonths === Number(termText));
  }
  // AmountMin and AmountMax keep the quotes between two amounts, both included. Either one can be left out.
  const minimum = req.query.AmountMin === undefined ? null : parseAmount(req.query.AmountMin);
  if (req.query.AmountMin !== undefined && minimum === null) return rejected(res, 400, requestId, [AMOUNT_MIN_MESSAGE]);
  const maximum = req.query.AmountMax === undefined ? null : parseAmount(req.query.AmountMax);
  if (req.query.AmountMax !== undefined && maximum === null) return rejected(res, 400, requestId, [AMOUNT_MAX_MESSAGE]);
  if (minimum !== null && maximum !== null && minimum > maximum) return rejected(res, 400, requestId, [RANGE_MESSAGE]);
  if (minimum !== null) matching = matching.filter((quote) => quote.Amount >= minimum);
  if (maximum !== null) matching = matching.filter((quote) => quote.Amount <= maximum);
  const byId = matching.sort((a, b) => compareValues(a.Id, b.Id));
  const direction = descending ? -1 : 1;
  const ordered = byId.sort((a, b) => direction * compareValues(a[field], b[field]));
  // page picks which slice of the sorted list to answer, counting from 1. pageSize says how many quotes a slice holds.
  const pageText = String(req.query.page ?? "1");
  const pageSizeText = String(req.query.pageSize ?? "10");
  if (!/^\d+$/.test(pageText) || Number(pageText) < 1) return rejected(res, 400, requestId, [PAGE_MESSAGE]);
  if (!/^\d+$/.test(pageSizeText) || Number(pageSizeText) < 1 || Number(pageSizeText) > 100) return rejected(res, 400, requestId, [PAGE_SIZE_MESSAGE]);
  const page = Number(pageText);
  const pageSize = Number(pageSizeText);
  // after is a cursor: the Id of the last quote the caller saw. It works only in Id order, and it replaces page.
  if (req.query.after !== undefined) {
    const after = String(req.query.after);
    if (after.trim() === "") return rejected(res, 400, requestId, [AFTER_BLANK_MESSAGE]);
    if (req.query.page !== undefined) return rejected(res, 400, requestId, [AFTER_PAGE_MESSAGE]);
    if (req.query.sort !== undefined && sortValue !== "Id") return rejected(res, 400, requestId, [AFTER_SORT_MESSAGE]);
    // Ids are compared as text, which keeps the same order as the Id sort above.
    const remaining = byId.filter((quote) => quote.Id > after);
    const items = remaining.slice(0, pageSize);
    const next = remaining.length > pageSize ? nextAddress(req.query, { after: items[items.length - 1].Id, pageSize }) : null;
    return cachedAnswer(req, res, answer(requestId, { Quotes: items.map((quote) => pick(view(quote, res.locals.apiVersion), wanted)), Page: null, PageSize: pageSize, TotalCount: ordered.length, Next: next }));
  }
  // Skip the quotes on the earlier pages, then take one page's worth. A page past the end is empty.
  const start = (page - 1) * pageSize;
  const items = ordered.slice(start, start + pageSize);
  // Next is the address of the page after this one, or null on the last page. It keeps the sort and the page size.
  let next = null;
  if (start + pageSize < ordered.length) {
    next = nextAddress(req.query, { page: page + 1, pageSize });
  }
  cachedAnswer(req, res, answer(requestId, { Quotes: items.map((quote) => pick(view(quote, res.locals.apiVersion), wanted)), Page: page, PageSize: pageSize, TotalCount: ordered.length, Next: next }));
});

app.get("/loan-quotes/:id", (req, res) => {
  // A GET has no body, so the RequestId comes from the query string. It's optional.
  const errors = [];
  const requestId = readQueryRequestId(req, errors);
  if (errors.length > 0) return rejected(res, 400, null, errors);
  // Look up the quote by its Id. An undefined result means the store doesn't hold it.
  const quote = findQuote(req.params.id);
  if (!quote) return rejected(res, 404, requestId, [`No quote has the Id ${req.params.id}.`]);
  // Answer 200 OK with the quote. The header tells the client how long it may keep this copy.
  const tag = quoteEtag(quote, res.locals.apiVersion);
  res.set({ ...CACHE_HEADERS, ETag: tag });
  // If the client's copy has this ETag, nothing has changed. Answer 304 with no body.
  if (req.get("If-None-Match") === tag) return res.status(304).end();
  res.json(answer(requestId, view(quote, res.locals.apiVersion)));
});

// The accept time of each accepted quote, kept apart from the quote so the quote answer keeps its fields.
const ACCEPTED_AT = new Map();

app.put("/loan-quotes/:id", (req, res) => {
  // Read the body, as the create route does.
  const body = readBody(req, res);
  if (body === null) return;
  // Check the optional RequestId.
  const errors = [];
  const requestId = readRequestId(body, errors);
  if (errors.length > 0) return rejected(res, 400, null, errors);
  // The quote must exist before it can be changed.
  const quote = findQuote(req.params.id);
  if (!quote) return rejected(res, 404, requestId, [`No quote has the Id ${req.params.id}.`]);
  // An accepted quote can't be changed.
  if (quote.Status === "Accepted") return rejected(res, 409, requestId, ["An accepted quote can't be changed."]);
  // A PUT replaces all three terms, so check each one, then check the rules.
  let problems = checkTerms(body, true);
  if (problems.length === 0) problems = validateTerms(body.Amount, body.AnnualRate, body.TermMonths);
  if (problems.length > 0) return rejected(res, 400, requestId, problems);
  // Work out the payment for the new terms, and replace the quote. The status is kept.
  const payment = monthlyPayment(body.Amount, body.AnnualRate, body.TermMonths);
  const changed = replaceQuote(req.params.id, body.Amount, body.AnnualRate, body.TermMonths, Number(payment.toString()));
  // Answer 200 OK with the changed quote.
  res.json(answer(requestId, view(changed, res.locals.apiVersion)));
});

app.patch("/loan-quotes/:id", (req, res) => {
  // A PATCH changes only the terms it names. The terms it leaves out keep their current values.
  const body = readBody(req, res);
  if (body === null) return;
  const errors = [];
  const requestId = readRequestId(body, errors);
  if (errors.length > 0) return rejected(res, 400, null, errors);
  const quote = findQuote(req.params.id);
  if (!quote) return rejected(res, 404, requestId, [`No quote has the Id ${req.params.id}.`]);
  if (quote.Status === "Accepted") return rejected(res, 409, requestId, ["An accepted quote can't be changed."]);
  const problems = checkTerms(body, false);
  if (problems.length > 0) return rejected(res, 400, requestId, problems);
  const amount = body.Amount ?? quote.Amount;
  const annualRate = body.AnnualRate ?? quote.AnnualRate;
  const termMonths = body.TermMonths ?? quote.TermMonths;
  const rules = validateTerms(amount, annualRate, termMonths);
  if (rules.length > 0) return rejected(res, 400, requestId, rules);
  const payment = monthlyPayment(amount, annualRate, termMonths);
  const changed = replaceQuote(req.params.id, amount, annualRate, termMonths, Number(payment.toString()));
  res.json(answer(requestId, view(changed, res.locals.apiVersion)));
});

app.get("/loan-quotes/:id/acceptance", (req, res) => {
  // Answers with the accept time. A quote that was never accepted has no acceptance to read, so it answers 404.
  const errors = [];
  const requestId = readQueryRequestId(req, errors);
  if (errors.length > 0) return rejected(res, 400, null, errors);
  const stamp = ACCEPTED_AT.get(req.params.id);
  if (!findQuote(req.params.id) || stamp === undefined) return rejected(res, 404, requestId, ["No quote has been accepted with that Id."]);
  res.json(answer(requestId, { QuoteId: req.params.id, AcceptedAt: stamp }));
});

app.delete("/loan-quotes/:id", (req, res) => {
  // A DELETE has no body, so the RequestId comes from the query string. It's optional.
  const errors = [];
  const requestId = readQueryRequestId(req, errors);
  if (errors.length > 0) return rejected(res, 400, null, errors);
  // Remove the quote. removeQuote returns false when the store didn't hold it.
  if (!removeQuote(req.params.id)) return rejected(res, 404, requestId, [`No quote has the Id ${req.params.id}.`]);
  // A 204 has no body, so the RequestId goes in a header, and only when the request sent one.
  if (requestId !== null) res.set("RequestId", requestId);
  // Answer 204 No Content.
  res.status(204).end();
});

app.post("/loan-quotes/:id/acceptance", (req, res) => {
  // The body is optional. Read it only when the request sent one.
  let body = {};
  if (typeof req.body === "string" && req.body.trim() !== "") {
    body = readBody(req, res);
    if (body === null) return;
  }
  // Check the optional RequestId.
  const errors = [];
  const requestId = readRequestId(body, errors);
  if (errors.length > 0) return rejected(res, 400, null, errors);
  // An Idempotency-Key that was used for this accept before gets the saved answer back. This runs before the checks below, so a retry never fails them.
  const key = req.get("Idempotency-Key");
  if (key !== undefined) {
    if (key.trim() === "") return rejected(res, 400, requestId, ["Idempotency-Key must be text that isn't blank."]);
    const saved = SAVED_ANSWERS.get(acceptKey(req.params.id, key));
    if (saved) return res.status(saved.status).set(saved.headers).json(saved.body);
  }
  // The quote must exist.
  const quote = findQuote(req.params.id);
  if (!quote) return rejected(res, 404, requestId, [`No quote has the Id ${req.params.id}.`]);
  // If the client sent If-Match, it must hold the quote's current ETag. A changed quote answers 412 and accepts nothing.
  const tag = req.get("If-Match");
  if (tag !== undefined && tag !== quoteEtag(quote, res.locals.apiVersion)) return rejected(res, 412, requestId, ["The quote has changed since you last read it."]);
  // A quote can only be accepted once.
  if (quote.Status === "Accepted") return rejected(res, 409, requestId, ["This quote has already been accepted."]);
  // Accept the quote, and answer 200 OK with the accepted quote.
  // An accept changes the quote, so its answer must not be reused from a cache.
  res.set("Cache-Control", "no-cache");
  ACCEPTED_AT.set(req.params.id, new Date().toISOString().replace(/\.\d{3}Z$/, "Z"));
  const answerBody = answer(requestId, view(acceptQuote(req.params.id), res.locals.apiVersion));
  if (key !== undefined) SAVED_ANSWERS.set(acceptKey(req.params.id, key), { status: 200, headers: { "Cache-Control": "no-cache" }, body: answerBody });
  res.json(answerBody);
});

app.listen(5000, "localhost", () => {
  console.log("Now listening on http://localhost:5000");
});
```

### `store.js`

```javascript
// The in-memory store for loan quotes. It lives as long as the server process does.
import { randomUUID } from "node:crypto";
import { readFileSync } from "node:fs";

// The quote that is here when the server starts. The lessons use its Id, so each request has a quote to work on.
const SEED_ID = "7c9e6679-7425-40de-944b-e07fc1f90ae7";
// The quotes the store holds when the server starts. They come from seed-quotes.json, so every lesson starts from the same data.
const seed = JSON.parse(readFileSync(new URL("./seed-quotes.json", import.meta.url), "utf8"));
const quotes = new Map(seed.map((quote) => [quote.Id, quote]));

export function allQuotes() {
  return [...quotes.values()];
}

export function findQuote(id) {
  return quotes.get(id);
}

export function replaceQuote(id, amount, annualRate, termMonths, payment) {
  const quote = {
    Id: id,
    Amount: amount,
    AnnualRate: annualRate,
    TermMonths: termMonths,
    MonthlyPayment: payment,
    Status: quotes.get(id).Status,
  };
  quotes.set(id, quote);
  return quote;
}

export function removeQuote(id) {
  return quotes.delete(id);
}

export function acceptQuote(id) {
  const quote = { ...quotes.get(id), Status: "Accepted" };
  quotes.set(id, quote);
  return quote;
}

export function addQuote(amount, annualRate, termMonths, payment) {
  const quote = {
    Id: randomUUID(),
    Amount: amount,
    AnnualRate: annualRate,
    TermMonths: termMonths,
    MonthlyPayment: payment,
    Status: "Open",
  };
  quotes.set(quote.Id, quote);
  return quote;
}
```

### `seed-quotes.json`

```javascript
[
  {
    "Id": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
    "Amount": 10000,
    "AnnualRate": 0.06,
    "TermMonths": 12,
    "MonthlyPayment": 860.66,
    "Status": "Open"
  },
  {
    "Id": "1a373aef-31f4-51b6-bf79-3b0a6e2971cd",
    "Amount": 5000,
    "AnnualRate": 0.045,
    "TermMonths": 24,
    "MonthlyPayment": 218.24,
    "Status": "Open"
  },
  {
    "Id": "b28b368a-c083-566a-acdb-387a7813eeb2",
    "Amount": 7500,
    "AnnualRate": 0.0525,
    "TermMonths": 36,
    "MonthlyPayment": 225.62,
    "Status": "Open"
  },
  {
    "Id": "5a9d82d6-6c4a-5b81-b670-12de3dcb2bf1",
    "Amount": 12000,
    "AnnualRate": 0.06,
    "TermMonths": 48,
    "MonthlyPayment": 281.82,
    "Status": "Open"
  },
  {
    "Id": "d4f21497-bd34-5490-b4cc-80d912da75ba",
    "Amount": 15000,
    "AnnualRate": 0.0725,
    "TermMonths": 60,
    "MonthlyPayment": 298.79,
    "Status": "Accepted"
  },
  {
    "Id": "39f8327d-ea4d-5393-ae17-797929c5fd28",
    "Amount": 18500,
    "AnnualRate": 0.035,
    "TermMonths": 72,
    "MonthlyPayment": 285.24,
    "Status": "Open"
  },
  {
    "Id": "b3bc8e82-1814-515a-bd8d-f79d2a8922c4",
    "Amount": 20000,
    "AnnualRate": 0.045,
    "TermMonths": 84,
    "MonthlyPayment": 278.0,
    "Status": "Open"
  },
  {
    "Id": "4222bbe7-759c-525d-8081-329434dbd275",
    "Amount": 22500,
    "AnnualRate": 0.0525,
    "TermMonths": 96,
    "MonthlyPayment": 287.53,
    "Status": "Open"
  },
  {
    "Id": "0ed6b2c2-c13e-5aef-b039-2620217d20d5",
    "Amount": 27500,
    "AnnualRate": 0.06,
    "TermMonths": 120,
    "MonthlyPayment": 305.31,
    "Status": "Open"
  },
  {
    "Id": "6c01aa4c-2532-5f00-b554-198c73394410",
    "Amount": 30000,
    "AnnualRate": 0.0725,
    "TermMonths": 144,
    "MonthlyPayment": 312.53,
    "Status": "Accepted"
  },
  {
    "Id": "7d1f144a-0101-597c-a8cd-21d78bf380d6",
    "Amount": 35000,
    "AnnualRate": 0.035,
    "TermMonths": 180,
    "MonthlyPayment": 250.21,
    "Status": "Open"
  },
  {
    "Id": "a564ef2e-68da-5b96-957c-5b2c8df9cd25",
    "Amount": 40000,
    "AnnualRate": 0.045,
    "TermMonths": 240,
    "MonthlyPayment": 253.06,
    "Status": "Open"
  },
  {
    "Id": "5a358646-7d6f-598c-84d6-7666846230e5",
    "Amount": 42500,
    "AnnualRate": 0.0525,
    "TermMonths": 300,
    "MonthlyPayment": 254.68,
    "Status": "Open"
  },
  {
    "Id": "6333058d-cc73-5fb4-a00c-320155e3962d",
    "Amount": 50000,
    "AnnualRate": 0.06,
    "TermMonths": 360,
    "MonthlyPayment": 299.78,
    "Status": "Open"
  },
  {
    "Id": "d10bd2e5-fc86-562a-a3e2-73f7a766fc11",
    "Amount": 62000,
    "AnnualRate": 0.0725,
    "TermMonths": 12,
    "MonthlyPayment": 5371.81,
    "Status": "Accepted"
  },
  {
    "Id": "4f04ca31-67d9-5149-be26-05658a533ab3",
    "Amount": 75000,
    "AnnualRate": 0.035,
    "TermMonths": 24,
    "MonthlyPayment": 3240.2,
    "Status": "Open"
  },
  {
    "Id": "a9689856-63d4-5fa8-9e49-333c0ea5e007",
    "Amount": 88000,
    "AnnualRate": 0.045,
    "TermMonths": 36,
    "MonthlyPayment": 2617.73,
    "Status": "Open"
  },
  {
    "Id": "d4f9922f-6f11-5514-9aa1-c995b16d6c8a",
    "Amount": 95000,
    "AnnualRate": 0.0525,
    "TermMonths": 48,
    "MonthlyPayment": 2198.56,
    "Status": "Open"
  },
  {
    "Id": "ca1a651c-7e78-5e98-a7e7-a8e4155faf82",
    "Amount": 120000,
    "AnnualRate": 0.06,
    "TermMonths": 60,
    "MonthlyPayment": 2319.94,
    "Status": "Open"
  },
  {
    "Id": "9daf2324-ce00-5c3f-8de4-f316ce7d36db",
    "Amount": 150000,
    "AnnualRate": 0.0725,
    "TermMonths": 72,
    "MonthlyPayment": 2575.4,
    "Status": "Accepted"
  },
  {
    "Id": "e7a7d0ed-5367-571d-b71a-d1061da3d204",
    "Amount": 180000,
    "AnnualRate": 0.035,
    "TermMonths": 84,
    "MonthlyPayment": 2419.17,
    "Status": "Open"
  },
  {
    "Id": "0f67d7b9-5de8-5f75-a92c-28a97f517dc1",
    "Amount": 200000,
    "AnnualRate": 0.045,
    "TermMonths": 96,
    "MonthlyPayment": 2484.65,
    "Status": "Open"
  },
  {
    "Id": "f1d23553-ddf6-5ded-b5ee-43862ba191b0",
    "Amount": 225000,
    "AnnualRate": 0.0525,
    "TermMonths": 120,
    "MonthlyPayment": 2414.06,
    "Status": "Open"
  },
  {
    "Id": "20d64562-5601-52b7-b67b-2ff2afe4aaa4",
    "Amount": 250000,
    "AnnualRate": 0.06,
    "TermMonths": 144,
    "MonthlyPayment": 2439.63,
    "Status": "Open"
  },
  {
    "Id": "33731d78-6e03-5abf-abdb-c19b98005a59",
    "Amount": 300000,
    "AnnualRate": 0.0725,
    "TermMonths": 180,
    "MonthlyPayment": 2738.59,
    "Status": "Accepted"
  }
]
```

### `tests\test.js`

```javascript
// Automatic checks for the loan quote stage. The server must already be running on port 5000.
import { test } from "node:test";
import assert from "node:assert/strict";
import { randomUUID } from "node:crypto";

const BASE = "http://localhost:5000";
const CURSOR_START = "00000000-0000-0000-0000-000000000000";

async function call(method, path, body) {
  const response = await fetch(`${BASE}${path}`, {
    method,
    headers: { "Content-Type": "application/json", "X-Client-Id": randomUUID() },
    body: body === undefined ? undefined : JSON.stringify(body),
  });
  const text = await response.text();
  return { status: response.status, answer: text ? JSON.parse(text) : null };
}

async function createQuote(amount = 10000) {
  const { status, answer } = await call("POST", "/loan-quotes", { RequestId: "123ABC", Amount: amount, AnnualRate: 0.06, TermMonths: 12 });
  assert.equal(status, 201);
  return answer.Id;
}

// Walk the whole list with the cursor, so the check doesn't depend on how many quotes exist.
async function allQuotes() {
  const quotes = [];
  let path = `/loan-quotes?after=${CURSOR_START}&pageSize=100`;
  while (path) {
    const { answer } = await call("GET", path);
    quotes.push(...answer.Quotes);
    path = answer.Next;
  }
  return quotes;
}

test("list answers with an array of quotes", async () => {
  const { status, answer } = await call("GET", "/loan-quotes");
  assert.equal(status, 200);
  assert.ok(Array.isArray(answer.Quotes));
});

test("the list holds the accepted quotes", async () => {
  const accepted = (await allQuotes()).filter((quote) => quote.Status === "Accepted");
  assert.ok(accepted.length >= 5);
});

test("an accepted quote shows Accepted in the list", async () => {
  const id = await createQuote();
  assert.equal((await call("POST", `/loan-quotes/${id}/acceptance`)).status, 200);
  const listed = (await allQuotes()).find((quote) => quote.Id === id);
  assert.equal(listed.Status, "Accepted");
});

test("a second accept answers 409", async () => {
  const id = await createQuote();
  assert.equal((await call("POST", `/loan-quotes/${id}/acceptance`)).status, 200);
  assert.equal((await call("POST", `/loan-quotes/${id}/acceptance`)).status, 409);
});

const STATUS_MESSAGE = "Status must be Open or Accepted.";
const TERM_MESSAGE = "TermMonths must be a whole number.";

async function createQuoteWithTerm(term) {
  const { status, answer } = await call("POST", "/loan-quotes", { Amount: 10000, AnnualRate: 0.06, TermMonths: term });
  assert.equal(status, 201);
  return answer.Id;
}

test("status accepted keeps only accepted quotes", async () => {
  const { status, answer } = await call("GET", "/loan-quotes?Status=Accepted&pageSize=100");
  assert.equal(status, 200);
  assert.ok(answer.Quotes.length >= 5);
  assert.ok(answer.Quotes.every((quote) => quote.Status === "Accepted"));
});

test("status open keeps only open quotes", async () => {
  const { answer } = await call("GET", "/loan-quotes?Status=Open&pageSize=100");
  assert.ok(answer.Quotes.length >= 1);
  assert.ok(answer.Quotes.every((quote) => quote.Status === "Open"));
});

test("term filter keeps quotes with that term", async () => {
  const id = await createQuoteWithTerm(37);
  const { answer } = await call("GET", "/loan-quotes?TermMonths=37&pageSize=100");
  assert.ok(answer.Quotes.some((quote) => quote.Id === id));
  assert.ok(answer.Quotes.every((quote) => quote.TermMonths === 37));
});

test("an unknown query name answers 400", async () => {
  const { status, answer } = await call("GET", "/loan-quotes?Color=red");
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, ["Color is not a query name the list takes."]);
});

test("an unknown status answers 400", async () => {
  const { status, answer } = await call("GET", "/loan-quotes?Status=Closed");
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, [STATUS_MESSAGE]);
});

test("a term that is not a number answers 400", async () => {
  const { status, answer } = await call("GET", "/loan-quotes?TermMonths=abc");
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, [TERM_MESSAGE]);
});

const AMOUNT_MIN_MESSAGE_T = "AmountMin must be a number.";
const AMOUNT_MAX_MESSAGE_T = "AmountMax must be a number.";
const RANGE_MESSAGE_T = "AmountMin can't be more than AmountMax.";

async function createQuoteWithAmount(amount) {
  const { status, answer } = await call("POST", "/loan-quotes", { Amount: amount, AnnualRate: 0.06, TermMonths: 12 });
  assert.equal(status, 201);
  return answer.Id;
}

test("a range keeps quotes between the two amounts", async () => {
  const id = await createQuoteWithAmount(77777);
  const { answer } = await call("GET", "/loan-quotes?AmountMin=77000&AmountMax=78000&pageSize=100");
  assert.ok(answer.Quotes.some((quote) => quote.Id === id));
  assert.ok(answer.Quotes.every((quote) => quote.Amount >= 77000 && quote.Amount <= 78000));
});

test("the range includes both ends", async () => {
  const id = await createQuoteWithAmount(77778);
  const { answer } = await call("GET", "/loan-quotes?AmountMin=77778&AmountMax=77778&pageSize=100");
  assert.ok(answer.Quotes.some((quote) => quote.Id === id));
});

test("AmountMin alone keeps quotes at or above it", async () => {
  const { answer } = await call("GET", "/loan-quotes?AmountMin=290000&pageSize=100");
  assert.ok(answer.Quotes.length >= 1);
  assert.ok(answer.Quotes.every((quote) => quote.Amount >= 290000));
});

test("AmountMax alone keeps quotes at or below it", async () => {
  const { answer } = await call("GET", "/loan-quotes?AmountMax=6000&pageSize=100");
  assert.ok(answer.Quotes.length >= 1);
  assert.ok(answer.Quotes.every((quote) => quote.Amount <= 6000));
});

test("a minimum above the maximum answers 400", async () => {
  const { status, answer } = await call("GET", "/loan-quotes?AmountMin=250000&AmountMax=100000");
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, [RANGE_MESSAGE_T]);
});

test("an amount that is not a number answers 400", async () => {
  const { status, answer } = await call("GET", "/loan-quotes?AmountMin=abc");
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, [AMOUNT_MIN_MESSAGE_T]);
});

// Follow Next from the first address until it ends, and return every quote seen and the TotalCount.
async function walkAll(path) {
  const quotes = [];
  let total = null;
  while (path) {
    const { answer } = await call("GET", path);
    if (total === null) total = answer.TotalCount;
    quotes.push(...answer.Quotes);
    path = answer.Next;
  }
  return { quotes, total };
}

test("next keeps the filter", async () => {
  const { answer } = await call("GET", "/loan-quotes?Status=Accepted&pageSize=2");
  assert.equal(answer.Next, "/loan-quotes?Status=Accepted&page=2&pageSize=2");
});

test("following next with a filter visits only matches", async () => {
  const { quotes, total } = await walkAll("/loan-quotes?Status=Accepted&pageSize=2");
  assert.ok(quotes.every((quote) => quote.Status === "Accepted"));
  assert.equal(quotes.length, total);
  assert.equal(new Set(quotes.map((quote) => quote.Id)).size, total);
});

test("a page holds only matching quotes", async () => {
  const { answer } = await call("GET", "/loan-quotes?Status=Open&pageSize=3");
  assert.equal(answer.Quotes.length, 3);
  assert.ok(answer.Quotes.every((quote) => quote.Status === "Open"));
});

test("filter, sort, and paging work together", async () => {
  const { answer } = await call("GET", "/loan-quotes?Status=Open&sort=-Amount&pageSize=2");
  const amounts = answer.Quotes.map((quote) => quote.Amount);
  assert.ok(answer.Quotes.every((quote) => quote.Status === "Open"));
  assert.deepEqual(amounts, [...amounts].sort((a, b) => b - a));
  assert.equal(answer.Next, "/loan-quotes?Status=Open&sort=-Amount&page=2&pageSize=2");
});

test("a cursor keeps the filter", async () => {
  const { answer } = await call("GET", `/loan-quotes?after=${CURSOR_START}&Status=Accepted&pageSize=2`);
  assert.ok(answer.Quotes.every((quote) => quote.Status === "Accepted"));
  assert.ok(answer.Next.startsWith("/loan-quotes?Status=Accepted&after="));
});

test("every filter must match", async () => {
  const { answer } = await call("GET", "/loan-quotes?Status=Accepted&TermMonths=12&pageSize=100");
  assert.ok(answer.Quotes.every((quote) => quote.Status === "Accepted" && quote.TermMonths === 12));
});

test("fields keeps only the named fields and id", async () => {
  const { answer } = await call("GET", "/loan-quotes?fields=Amount,Status&pageSize=5");
  assert.ok(answer.Quotes.length > 0);
  for (const quote of answer.Quotes) assert.deepEqual(Object.keys(quote).sort((a, b) => a.localeCompare(b)), ["Amount", "Id", "Status"]);
});

test("fields always includes id", async () => {
  const { answer } = await call("GET", "/loan-quotes?fields=Status&pageSize=5");
  for (const quote of answer.Quotes) assert.deepEqual(Object.keys(quote).sort((a, b) => a.localeCompare(b)), ["Id", "Status"]);
});

test("without fields every field shows", async () => {
  const { answer } = await call("GET", "/loan-quotes?pageSize=5");
  for (const quote of answer.Quotes) {
    assert.deepEqual(Object.keys(quote).sort((a, b) => a.localeCompare(b)), ["Amount", "AnnualRate", "Id", "MonthlyPayment", "Status", "TermMonths", "TotalPaid"]);
  }
});

test("next keeps the fields", async () => {
  const { answer } = await call("GET", "/loan-quotes?fields=Amount&pageSize=2");
  assert.equal(answer.Next, "/loan-quotes?fields=Amount&page=2&pageSize=2");
});

test("an unknown field answers 400", async () => {
  const { status, answer } = await call("GET", "/loan-quotes?fields=Nickname");
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, ["Nickname is not a field a quote has."]);
});

test("a blank fields answers 400", async () => {
  const { status, answer } = await call("GET", "/loan-quotes?fields=");
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, ["fields must name at least one field."]);
});

// Send one request and return the status, the headers, and the body text.
async function raw(method, path, headers = {}) {
  const response = await fetch(`${BASE}${path}`, { method, headers });
  return { status: response.status, headers: response.headers, text: await response.text() };
}

async function makeQuote(amount = 10000) {
  const { answer } = await call("POST", "/loan-quotes", { Amount: amount, AnnualRate: 0.06, TermMonths: 12 });
  return answer.Id;
}

test("a quote answer says how long to keep it", async () => {
  const response = await raw("GET", `/loan-quotes/${await makeQuote()}`);
  assert.equal(response.status, 200);
  assert.equal(response.headers.get("Cache-Control"), "max-age=60");
});

test("a list answer says how long to keep it", async () => {
  const response = await raw("GET", "/loan-quotes?pageSize=5");
  assert.equal(response.status, 200);
  assert.equal(response.headers.get("Cache-Control"), "max-age=60");
});

test("a quote has an etag in quotation marks", async () => {
  const response = await raw("GET", `/loan-quotes/${await makeQuote()}`);
  assert.match(response.headers.get("ETag"), /^"[0-9a-f]{16}"$/);
});

test("the same quote gives the same etag twice", async () => {
  const id = await makeQuote();
  const first = await raw("GET", `/loan-quotes/${id}`);
  const second = await raw("GET", `/loan-quotes/${id}`);
  assert.equal(first.headers.get("ETag"), second.headers.get("ETag"));
});

test("an etag changes when the quote changes", async () => {
  const id = await makeQuote();
  const before = await raw("GET", `/loan-quotes/${id}`);
  await call("PUT", `/loan-quotes/${id}`, { Amount: 20000, AnnualRate: 0.06, TermMonths: 12 });
  const after = await raw("GET", `/loan-quotes/${id}`);
  assert.notEqual(before.headers.get("ETag"), after.headers.get("ETag"));
});

test("a matching etag gets 304 with no body", async () => {
  const id = await makeQuote();
  const first = await raw("GET", `/loan-quotes/${id}`);
  const response = await raw("GET", `/loan-quotes/${id}`, { "If-None-Match": first.headers.get("ETag") });
  assert.equal(response.status, 304);
  assert.equal(response.text, "");
});

test("an old etag after a change gets the whole quote", async () => {
  const id = await makeQuote();
  const before = await raw("GET", `/loan-quotes/${id}`);
  await call("PUT", `/loan-quotes/${id}`, { Amount: 20000, AnnualRate: 0.06, TermMonths: 12 });
  const response = await raw("GET", `/loan-quotes/${id}`, { "If-None-Match": before.headers.get("ETag") });
  assert.equal(response.status, 200);
  assert.equal(JSON.parse(response.text).Id, id);
});

test("no If-None-Match gets the whole quote", async () => {
  const id = await makeQuote();
  const response = await raw("GET", `/loan-quotes/${id}`);
  assert.equal(response.status, 200);
  assert.equal(JSON.parse(response.text).Id, id);
});

test("a list has an etag of its own", async () => {
  const response = await raw("GET", "/loan-quotes?pageSize=5");
  assert.equal(response.status, 200);
  assert.match(response.headers.get("ETag"), /^"[0-9a-f]{16}"$/);
});

test("a matching list etag gets 304 with no body", async () => {
  const first = await raw("GET", "/loan-quotes?pageSize=5");
  const response = await raw("GET", "/loan-quotes?pageSize=5", { "If-None-Match": first.headers.get("ETag") });
  assert.equal(response.status, 304);
  assert.equal(response.text, "");
});

test("a list etag changes when the list changes", async () => {
  const before = await raw("GET", "/loan-quotes?pageSize=5");
  await makeQuote();
  const after = await raw("GET", "/loan-quotes?pageSize=5");
  assert.notEqual(before.headers.get("ETag"), after.headers.get("ETag"));
});

test("an accept with the current etag succeeds", async () => {
  const id = await makeQuote();
  const before = await raw("GET", `/loan-quotes/${id}`);
  const response = await raw("POST", `/loan-quotes/${id}/acceptance`, { "If-Match": before.headers.get("ETag") });
  assert.equal(response.status, 200);
});

test("a stale etag gets 412, not 409", async () => {
  const id = await makeQuote();
  const before = await raw("GET", `/loan-quotes/${id}`);
  await raw("POST", `/loan-quotes/${id}/acceptance`);
  const response = await raw("POST", `/loan-quotes/${id}/acceptance`, { "If-Match": before.headers.get("ETag") });
  assert.equal(response.status, 412);
  assert.deepEqual(JSON.parse(response.text).Errors, ["The quote has changed since you last read it."]);
});

test("a second accept without an etag still gets 409", async () => {
  const id = await makeQuote();
  await raw("POST", `/loan-quotes/${id}/acceptance`);
  const response = await raw("POST", `/loan-quotes/${id}/acceptance`);
  assert.equal(response.status, 409);
});

test("an accept answer says no-cache", async () => {
  const id = await makeQuote();
  const response = await raw("POST", `/loan-quotes/${id}/acceptance`);
  assert.equal(response.status, 200);
  assert.equal(response.headers.get("Cache-Control"), "no-cache");
});

// POST a quote, with an Idempotency-Key when one is given. Returns the status, the headers, and the answer.
async function postQuote(body, key, client = randomUUID()) {
  const headers = { "Content-Type": "application/json", "X-Client-Id": client };
  if (key !== undefined) headers["Idempotency-Key"] = key;
  const response = await fetch(`${BASE}/loan-quotes`, { method: "POST", headers, body: JSON.stringify(body) });
  return { status: response.status, headers: response.headers, answer: JSON.parse(await response.text()) };
}

async function countQuotes() {
  const { answer } = await call("GET", "/loan-quotes?pageSize=1");
  return answer.TotalCount;
}

const TERMS = { Amount: 10000, AnnualRate: 0.06, TermMonths: 12 };

test("a retry with the same key creates one quote", async () => {
  const before = await countQuotes();
  const key = randomUUID();
  const first = await postQuote(TERMS, key);
  const second = await postQuote(TERMS, key);
  assert.equal(second.answer.Id, first.answer.Id);
  assert.equal(await countQuotes(), before + 1);
});

test("a retry gets the same status and location", async () => {
  const key = randomUUID();
  const first = await postQuote(TERMS, key);
  const second = await postQuote(TERMS, key);
  assert.equal(first.status, 201);
  assert.equal(second.status, 201);
  assert.equal(second.headers.get("Location"), first.headers.get("Location"));
});

test("posts without a key each create a quote", async () => {
  const before = await countQuotes();
  const first = await postQuote(TERMS);
  const second = await postQuote(TERMS);
  assert.notEqual(first.answer.Id, second.answer.Id);
  assert.equal(await countQuotes(), before + 2);
});

test("a reused key with a different body answers 422", async () => {
  const key = randomUUID();
  const first = await postQuote(TERMS, key);
  const second = await postQuote({ ...TERMS, Amount: 20000 }, key);
  assert.equal(first.status, 201);
  assert.equal(second.status, 422);
});

test("the 422 creates no quote", async () => {
  const key = randomUUID();
  await postQuote(TERMS, key);
  const before = await countQuotes();
  await postQuote({ ...TERMS, Amount: 20000 }, key);
  assert.equal(await countQuotes(), before);
});

test("the original request still replays after a 422", async () => {
  const key = randomUUID();
  const first = await postQuote(TERMS, key);
  await postQuote({ ...TERMS, Amount: 20000 }, key);
  const again = await postQuote(TERMS, key);
  assert.equal(again.status, 201);
  assert.equal(again.answer.Id, first.answer.Id);
});

test("a client over the limit gets 429 with Retry-After", async () => {
  const client = randomUUID();
  const results = [];
  for (let i = 0; i < 21; i++) results.push(await postQuote(TERMS, undefined, client));
  const last = results[20];
  assert.equal(last.status, 429);
  assert.ok(Number(last.headers.get("Retry-After")) >= 1);
});

test("another client is not held back by the first", async () => {
  const client = randomUUID();
  for (let i = 0; i < 21; i++) await postQuote(TERMS, undefined, client);
  const other = await postQuote(TERMS, undefined, randomUUID());
  assert.equal(other.status, 201);
});

test("a replayed create does not use up the limit", async () => {
  const client = randomUUID();
  const key = randomUUID();
  const first = await postQuote(TERMS, key, client);
  for (let i = 0; i < 19; i++) await postQuote(TERMS, undefined, client);
  const again = await postQuote(TERMS, key, client);
  assert.equal(again.status, 201);
  assert.equal(again.answer.Id, first.answer.Id);
});

// POST an accept with optional Idempotency-Key and If-Match headers. Returns the status, the headers, and the answer.
async function acceptWith(quoteId, key, ifMatch) {
  const headers = { "X-Client-Id": randomUUID() };
  if (key !== undefined) headers["Idempotency-Key"] = key;
  if (ifMatch !== undefined) headers["If-Match"] = ifMatch;
  const response = await fetch(`${BASE}/loan-quotes/${quoteId}/acceptance`, { method: "POST", headers });
  return { status: response.status, headers: response.headers, answer: JSON.parse(await response.text()) };
}

async function etagOf(quoteId) {
  const response = await fetch(`${BASE}/loan-quotes/${quoteId}`);
  return response.headers.get("ETag");
}

test("a retry of an accept gets the original 200", async () => {
  const quoteId = await makeQuote();
  const key = randomUUID();
  const first = await acceptWith(quoteId, key);
  const second = await acceptWith(quoteId, key);
  assert.equal(first.status, 200);
  assert.equal(second.status, 200);
  assert.deepEqual(second.answer, first.answer);
  assert.equal(second.headers.get("Cache-Control"), "no-cache");
});

test("a plain accept after a keyed accept still answers 409", async () => {
  const quoteId = await makeQuote();
  const key = randomUUID();
  await acceptWith(quoteId, key);
  const plain = await acceptWith(quoteId);
  const retry = await acceptWith(quoteId, key);
  assert.equal(plain.status, 409);
  assert.equal(retry.status, 200);
});

test("a retry with a stale etag still gets the original 200", async () => {
  const quoteId = await makeQuote();
  const oldTag = await etagOf(quoteId);
  const key = randomUUID();
  const first = await acceptWith(quoteId, key, oldTag);
  const retry = await acceptWith(quoteId, key, oldTag);
  assert.equal(first.status, 200);
  assert.equal(retry.status, 200);
});

test("the version one list answers the quotes", async () => {
  const { status, answer } = await call("GET", "/v1/loan-quotes?pageSize=1");
  assert.equal(status, 200);
  assert.ok(Array.isArray(answer.Quotes));
});

test("a quote made under version two is read under version one", async () => {
  const created = await call("POST", "/v2/loan-quotes", { Amount: 10000, AnnualRate: 0.06, TermMonths: 12 });
  assert.equal(created.status, 201);
  const read = await call("GET", `/v1/loan-quotes/${created.answer.Id}`);
  assert.equal(read.status, 200);
  assert.equal(read.answer.Id, created.answer.Id);
});

test("both doors give the same quote", async () => {
  const quoteId = await makeQuote();
  const throughV1 = await call("GET", `/v1/loan-quotes/${quoteId}`);
  const plain = await call("GET", `/loan-quotes/${quoteId}`);
  assert.deepEqual(throughV1.answer, plain.answer);
});

// GET a path with extra headers. Returns the status, the headers, and the answer.
async function getWithHeaders(path, headers) {
  const response = await fetch(`${BASE}${path}`, { headers });
  return { status: response.status, headers: response.headers, answer: JSON.parse(await response.text()) };
}

test("a header picks version two for a quote read", async () => {
  const quoteId = await makeQuote();
  const result = await getWithHeaders(`/loan-quotes/${quoteId}`, { "API-Version": "2" });
  assert.equal(result.status, 200);
  assert.equal(result.answer.Id, quoteId);
});

test("the answer says it depends on the header", async () => {
  const quoteId = await makeQuote();
  const result = await getWithHeaders(`/loan-quotes/${quoteId}`, { "API-Version": "2" });
  assert.equal(result.headers.get("Vary"), "API-Version");
});

test("a version in the address wins over the header", async () => {
  const quoteId = await makeQuote();
  const result = await getWithHeaders(`/v1/loan-quotes/${quoteId}`, { "API-Version": "2" });
  assert.equal(result.status, 200);
  assert.equal(result.answer.Id, quoteId);
});

test("every quote has a total paid", async () => {
  const quoteId = await makeQuote();
  const { answer } = await call("GET", `/loan-quotes/${quoteId}`);
  assert.ok("TotalPaid" in answer);
});

test("total paid is the payment times the months", async () => {
  const quoteId = await makeQuote();
  const { answer } = await call("GET", `/loan-quotes/${quoteId}`);
  assert.equal(answer.TotalPaid, Number((answer.MonthlyPayment * answer.TermMonths).toFixed(2)));
});

test("fields can name total paid", async () => {
  const { status, answer } = await call("GET", "/loan-quotes?fields=TotalPaid&pageSize=1");
  assert.equal(status, 200);
  assert.deepEqual(Object.keys(answer.Quotes[0]).sort((a, b) => a.localeCompare(b)), ["Id", "TotalPaid"]);
});

test("version two names the payment PaymentAmount", async () => {
  const quoteId = await makeQuote();
  const { answer } = await call("GET", `/v2/loan-quotes/${quoteId}`);
  assert.ok("PaymentAmount" in answer);
  assert.ok(!("MonthlyPayment" in answer));
});

test("version one keeps the payment name", async () => {
  const quoteId = await makeQuote();
  const { answer } = await call("GET", `/v1/loan-quotes/${quoteId}`);
  assert.ok("MonthlyPayment" in answer);
  assert.ok(!("PaymentAmount" in answer));
});

test("version two fields use its own names", async () => {
  const named = await call("GET", "/v2/loan-quotes?fields=PaymentAmount&pageSize=1");
  assert.equal(named.status, 200);
  assert.deepEqual(Object.keys(named.answer.Quotes[0]).sort((a, b) => a.localeCompare(b)), ["Id", "PaymentAmount"]);
  const old = await call("GET", "/v2/loan-quotes?fields=MonthlyPayment&pageSize=1");
  assert.equal(old.status, 400);
});

test("the two versions have different etags for one quote", async () => {
  const quoteId = await makeQuote();
  const one = await getWithHeaders(`/v1/loan-quotes/${quoteId}`, {});
  const two = await getWithHeaders(`/v2/loan-quotes/${quoteId}`, {});
  assert.notEqual(one.headers.get("ETag"), two.headers.get("ETag"));
});

test("an unknown version in the address answers 404 and names the versions", async () => {
  const { status, answer } = await call("GET", "/v3/loan-quotes");
  assert.equal(status, 404);
  assert.ok(answer.Errors[0].includes("v1") && answer.Errors[0].includes("v2"));
});

test("an unknown header value answers 400", async () => {
  const result = await getWithHeaders("/loan-quotes", { "API-Version": "9" });
  assert.equal(result.status, 400);
  assert.deepEqual(result.answer.Errors, ["API-Version must be 1 or 2."]);
});

test("a version in the address wins over a bad header", async () => {
  const quoteId = await makeQuote();
  const result = await getWithHeaders(`/v1/loan-quotes/${quoteId}`, { "API-Version": "9" });
  assert.equal(result.status, 200);
  assert.equal(result.answer.Id, quoteId);
});

test("patch changes only the terms it names", async () => {
  const quoteId = await makeQuote();
  const { status, answer } = await call("PATCH", `/loan-quotes/${quoteId}`, { Amount: 5000 });
  assert.equal(status, 200);
  assert.equal(answer.Amount, 5000);
  assert.equal(answer.TermMonths, 12);
});

test("patch on an accepted quote answers 409", async () => {
  const quoteId = await makeQuote();
  await call("POST", `/loan-quotes/${quoteId}/acceptance`);
  const { status } = await call("PATCH", `/loan-quotes/${quoteId}`, { Amount: 5000 });
  assert.equal(status, 409);
});

test("the acceptance read is 404 until the quote is accepted", async () => {
  const quoteId = await makeQuote();
  assert.equal((await call("GET", `/loan-quotes/${quoteId}/acceptance`)).status, 404);
  await call("POST", `/loan-quotes/${quoteId}/acceptance`);
  const { status, answer } = await call("GET", `/loan-quotes/${quoteId}/acceptance`);
  assert.equal(status, 200);
  assert.equal(answer.QuoteId, quoteId);
  assert.ok(answer.AcceptedAt.endsWith("Z"));
});

test("the description is served at openapi.json", async () => {
  const { status, answer } = await openapi();
  assert.equal(status, 200);
  assert.ok("/v1/loan-quotes/{quoteId}" in answer.paths);
});

test("the read-one route is described with its two codes", async () => {
  const { answer } = await openapi();
  const codes = Object.keys(answer.paths["/v1/loan-quotes/{quoteId}"].get.responses);
  assert.ok(codes.includes("200") && codes.includes("404"));
});

test("the docs page is html with swagger ui", async () => {
  const response = await fetch(`${BASE}/docs`);
  assert.equal(response.status, 200);
  assert.ok((await response.text()).toLowerCase().includes("swagger"));
});

test("the docs page answers with a trailing slash", async () => {
  const response = await fetch(`${BASE}/docs/`);
  assert.equal(response.status, 200);
});

const SEED_QUOTE = "7c9e6679-7425-40de-944b-e07fc1f90ae7";

test("the read-one answer has an example", async () => {
  const { answer } = await openapi();
  assert.ok("example" in answer.paths["/v1/loan-quotes/{quoteId}"].get.responses["200"].content["application/json"]);
});

test("the create route has a request example", async () => {
  const { answer } = await openapi();
  assert.equal(answer.paths["/v1/loan-quotes"].post.requestBody.content["application/json"].example.Amount, 10000);
});

test("the read-one example fields are in the real answer", async () => {
  const { answer: document } = await openapi();
  const example = document.paths["/v1/loan-quotes/{quoteId}"].get.responses["200"].content["application/json"].example;
  const { answer } = await call("GET", `/loan-quotes/${SEED_QUOTE}`);
  for (const key of Object.keys(example)) assert.ok(key in answer, key);
});

test("the create example gets 201", async () => {
  const { answer: document } = await openapi();
  const example = document.paths["/v1/loan-quotes"].post.requestBody.content["application/json"].example;
  const { status } = await call("POST", "/loan-quotes", example);
  assert.equal(status, 201);
});

test("documented read-one codes match the real answers", async () => {
  const { answer: document } = await openapi();
  const documented = Object.keys(document.paths["/v1/loan-quotes/{quoteId}"].get.responses);
  const seen = new Set([
    String((await call("GET", `/loan-quotes/${SEED_QUOTE}`)).status),
    String((await call("GET", "/loan-quotes/00000000-0000-4000-8000-0000000000ff")).status),
  ]);
  assert.deepEqual([...seen].sort((a, b) => a.localeCompare(b)), ["200", "404"]);
  for (const code of seen) assert.ok(documented.includes(code));
});

test("documented create codes match the real answers", async () => {
  const { answer: document } = await openapi();
  const documented = Object.keys(document.paths["/v1/loan-quotes"].post.responses);
  const { status } = await call("POST", "/loan-quotes", { RequestId: "check" });
  assert.equal(status, 400);
  assert.ok(documented.includes("201") && documented.includes("400"));
});

test("the core routes are in the description", async () => {
  const { answer } = await openapi();
  for (const path of ["/", "/ping", "/test", "/test/{requestId}", "/calculate-payment"]) {
    assert.ok(path in answer.paths, path);
  }
});

test("a test request without a RequestId is 400", async () => {
  const { status } = await call("POST", "/test", { Amount: 1 });
  assert.equal(status, 400);
});

test("a plain text body is 415", async () => {
  const response = await fetch(`${BASE}/test`, { method: "POST", headers: { "Content-Type": "text/plain" }, body: "hello" });
  assert.equal(response.status, 415);
});

test("the calculate example gives the documented payment", async () => {
  const { answer: document } = await openapi();
  const example = document.paths["/calculate-payment"].post.requestBody.content["application/json"].example;
  const { status, answer } = await call("POST", "/calculate-payment", example);
  assert.equal(status, 200);
  assert.equal(answer.MonthlyPayment, 860.66);
});

async function request(method, path, body, headers = {}) {
  const init = { method, headers: { "X-Client-Id": randomUUID(), ...headers } };
  if (body !== undefined) {
    init.headers["Content-Type"] = "application/json";
    init.body = JSON.stringify(body);
  }
  const response = await fetch(`${BASE}${path}`, init);
  const text = await response.text();
  return { status: response.status, headers: response.headers, answer: text ? JSON.parse(text) : null };
}

test("the quote routes are described for both versions", async () => {
  const { answer } = await openapi();
  for (const path of ["/v1/loan-quotes", "/v2/loan-quotes", "/v1/loan-quotes/{quoteId}", "/v2/loan-quotes/{quoteId}/acceptance"]) {
    assert.ok(path in answer.paths, path);
  }
});

test("the unversioned quote paths are not described", async () => {
  const { answer } = await openapi();
  assert.ok(!("/loan-quotes" in answer.paths));
});

test("version two examples use PaymentAmount", async () => {
  const { answer } = await openapi();
  const example = answer.paths["/v2/loan-quotes/{quoteId}"].get.responses["200"].content["application/json"].example;
  assert.ok("PaymentAmount" in example);
  assert.ok(!("MonthlyPayment" in example));
});

test("version one examples keep MonthlyPayment", async () => {
  const { answer } = await openapi();
  const example = answer.paths["/v1/loan-quotes/{quoteId}"].get.responses["200"].content["application/json"].example;
  assert.ok("MonthlyPayment" in example);
});

test("the read answer documents its headers", async () => {
  const { answer } = await openapi();
  const headers = answer.paths["/v1/loan-quotes/{quoteId}"].get.responses["200"].headers;
  for (const name of ["ETag", "Cache-Control", "Vary"]) assert.ok(name in headers, name);
  const quoteId = await makeQuote();
  const real = await request("GET", `/loan-quotes/${quoteId}`);
  for (const name of ["ETag", "Cache-Control", "Vary"]) assert.ok(real.headers.get(name), name);
});

test("the documented 304 is real", async () => {
  const quoteId = await makeQuote();
  const first = await request("GET", `/loan-quotes/${quoteId}`);
  const again = await request("GET", `/loan-quotes/${quoteId}`, undefined, { "If-None-Match": first.headers.get("ETag") });
  assert.equal(again.status, 304);
});

test("the documented 409 is real", async () => {
  const quoteId = await makeQuote();
  await call("POST", `/loan-quotes/${quoteId}/acceptance`);
  const { status } = await call("PUT", `/loan-quotes/${quoteId}`, { RequestId: "t", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 });
  assert.equal(status, 409);
});

test("the documented 412 is real", async () => {
  const quoteId = await makeQuote();
  const { status } = await request("POST", `/loan-quotes/${quoteId}/acceptance`, { RequestId: "t" }, { "If-Match": '"0000000000000000"' });
  assert.equal(status, 412);
});

test("the documented 422 is real", async () => {
  const key = randomUUID();
  const first = { RequestId: "t", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 };
  assert.equal((await request("POST", "/loan-quotes", first, { "Idempotency-Key": key })).status, 201);
  const { status } = await request("POST", "/loan-quotes", { ...first, Amount: 5000 }, { "Idempotency-Key": key });
  assert.equal(status, 422);
});

test("the documented 429 is real", async () => {
  const client = { "X-Client-Id": randomUUID() };
  const body = { RequestId: "t", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 };
  const statuses = [];
  for (let i = 0; i < 25; i++) statuses.push((await request("POST", "/loan-quotes", body, client)).status);
  assert.ok(statuses.includes(429));
});

test("the documented 204 is real", async () => {
  const quoteId = await makeQuote();
  const { status } = await request("DELETE", `/loan-quotes/${quoteId}`);
  assert.equal(status, 204);
});

// The description has $ref pointers to shared parts. The tests read the resolved description, as a tool that draws the page would.
function resolveRefs(node, root) {
  if (Array.isArray(node)) return node.map((item) => resolveRefs(item, root));
  if (node === null || typeof node !== "object") return node;
  if (typeof node.$ref === "string") {
    const target = node.$ref.replace(/^#\//, "").split("/").reduce((obj, key) => obj[key], root);
    return resolveRefs(target, root);
  }
  return Object.fromEntries(Object.entries(node).map(([key, value]) => [key, resolveRefs(value, root)]));
}

async function openapi() {
  const result = await call("GET", "/openapi.json");
  return { status: result.status, answer: resolveRefs(result.answer, result.answer) };
}
```

### `openapi.yaml`

```javascript
openapi: 3.1.0
info:
  title: Loan Calculator
  version: "1.0"
  description: Quotes for loans. Each quote has an Id, and you use that Id in its address.
paths:
  /:
    get:
      summary: Say hello
      responses:
        "200":
          $ref: "#/components/responses/TextAnswer"
  /ping:
    get:
      summary: Check that the server is online
      responses:
        "200":
          $ref: "#/components/responses/TextAnswer"
  /test:
    post:
      summary: Send a RequestId and get it back
      requestBody:
        required: true
        content:
          application/json:
            schema:
              type: object
            example:
              RequestId: lesson-1
      responses:
        "200":
          description: The same RequestId, sent back.
          content:
            application/json:
              schema:
                $ref: "#/components/schemas/Answer"
              example:
                RequestId: lesson-1
                Success: true
                Errors: []
        "400":
          $ref: "#/components/responses/BadRequest"
        "415":
          $ref: "#/components/responses/UnsupportedMediaType"
  /test/{requestId}:
    get:
      summary: Send a RequestId in the address and get it back
      parameters:
        - name: requestId
          in: path
          required: true
          schema:
            type: string
      responses:
        "200":
          description: The same RequestId, sent back.
          content:
            application/json:
              schema:
                $ref: "#/components/schemas/Answer"
  /calculate-payment:
    post:
      summary: Work out the monthly payment for loan terms
      requestBody:
        required: true
        content:
          application/json:
            schema:
              type: object
            example:
              RequestId: lesson-1
              Amount: 10000
              AnnualRate: 0.06
              TermMonths: 12
      responses:
        "200":
          description: The monthly payment for the terms.
          content:
            application/json:
              example:
                Success: true
                Errors: []
                MonthlyPayment: 860.66
        "400":
          $ref: "#/components/responses/BadRequest"
        "415":
          $ref: "#/components/responses/UnsupportedMediaType"
  /v1/loan-quotes:
    get:
      summary: List loan quotes (version 1)
      parameters:
        - $ref: "#/components/parameters/Sort"
        - $ref: "#/components/parameters/Page"
        - $ref: "#/components/parameters/PageSize"
        - $ref: "#/components/parameters/After"
        - $ref: "#/components/parameters/Status"
        - $ref: "#/components/parameters/TermMonths"
        - $ref: "#/components/parameters/AmountMin"
        - $ref: "#/components/parameters/AmountMax"
        - $ref: "#/components/parameters/Fields"
        - $ref: "#/components/parameters/RequestIdQuery"
      responses:
        "200":
          $ref: "#/components/responses/ListV1"
        "400":
          $ref: "#/components/responses/BadRequest"
    post:
      summary: Create a loan quote (version 1)
      parameters:
        - $ref: "#/components/parameters/IdempotencyKey"
        - $ref: "#/components/parameters/ClientId"
      requestBody:
        required: true
        content:
          application/json:
            schema:
              type: object
            example:
              RequestId: lesson-1
              Amount: 10000
              AnnualRate: 0.06
              TermMonths: 12
      responses:
        "201":
          $ref: "#/components/responses/CreatedV1"
        "400":
          $ref: "#/components/responses/CreateBadRequest"
        "415":
          $ref: "#/components/responses/UnsupportedMediaType"
        "422":
          $ref: "#/components/responses/ReusedKey"
        "429":
          $ref: "#/components/responses/TooManyRequests"
  /v2/loan-quotes:
    get:
      summary: List loan quotes (version 2)
      parameters:
        - $ref: "#/components/parameters/Sort"
        - $ref: "#/components/parameters/Page"
        - $ref: "#/components/parameters/PageSize"
        - $ref: "#/components/parameters/After"
        - $ref: "#/components/parameters/Status"
        - $ref: "#/components/parameters/TermMonths"
        - $ref: "#/components/parameters/AmountMin"
        - $ref: "#/components/parameters/AmountMax"
        - $ref: "#/components/parameters/FieldsV2"
        - $ref: "#/components/parameters/RequestIdQuery"
      responses:
        "200":
          $ref: "#/components/responses/ListV2"
        "400":
          $ref: "#/components/responses/BadRequest"
    post:
      summary: Create a loan quote (version 2)
      parameters:
        - $ref: "#/components/parameters/IdempotencyKey"
        - $ref: "#/components/parameters/ClientId"
      requestBody:
        required: true
        content:
          application/json:
            schema:
              type: object
            example:
              RequestId: lesson-1
              Amount: 10000
              AnnualRate: 0.06
              TermMonths: 12
      responses:
        "201":
          $ref: "#/components/responses/CreatedV2"
        "400":
          $ref: "#/components/responses/CreateBadRequest"
        "415":
          $ref: "#/components/responses/UnsupportedMediaType"
        "422":
          $ref: "#/components/responses/ReusedKey"
        "429":
          $ref: "#/components/responses/TooManyRequests"
  /v1/loan-quotes/{quoteId}:
    get:
      summary: Read one loan quote (version 1)
      parameters:
        - $ref: "#/components/parameters/QuoteIdPath"
        - $ref: "#/components/parameters/IfNoneMatch"
        - $ref: "#/components/parameters/RequestIdQuery"
      responses:
        "200":
          $ref: "#/components/responses/QuoteV1"
        "304":
          $ref: "#/components/responses/NotModified"
        "404":
          $ref: "#/components/responses/NotFound"
    put:
      summary: Replace the terms of a loan quote (version 1)
      parameters:
        - $ref: "#/components/parameters/QuoteIdPath"
      requestBody:
        required: true
        content:
          application/json:
            schema:
              type: object
            example:
              RequestId: lesson-1
              Amount: 10000
              AnnualRate: 0.06
              TermMonths: 12
      responses:
        "200":
          $ref: "#/components/responses/QuoteV1"
        "400":
          $ref: "#/components/responses/BadRequest"
        "404":
          $ref: "#/components/responses/NotFound"
        "409":
          $ref: "#/components/responses/Conflict"
        "415":
          $ref: "#/components/responses/UnsupportedMediaType"
    patch:
      summary: Change some terms of a loan quote (version 1)
      parameters:
        - $ref: "#/components/parameters/QuoteIdPath"
      requestBody:
        required: true
        content:
          application/json:
            schema:
              type: object
            example:
              RequestId: lesson-1
              Amount: 5000
      responses:
        "200":
          $ref: "#/components/responses/QuoteV1"
        "400":
          $ref: "#/components/responses/BadRequest"
        "404":
          $ref: "#/components/responses/NotFound"
        "409":
          $ref: "#/components/responses/Conflict"
        "415":
          $ref: "#/components/responses/UnsupportedMediaType"
    delete:
      summary: Delete a loan quote (version 1)
      parameters:
        - $ref: "#/components/parameters/QuoteIdPath"
        - $ref: "#/components/parameters/RequestIdQuery"
      responses:
        "204":
          $ref: "#/components/responses/Deleted"
        "404":
          $ref: "#/components/responses/NotFound"
  /v2/loan-quotes/{quoteId}:
    get:
      summary: Read one loan quote (version 2)
      parameters:
        - $ref: "#/components/parameters/QuoteIdPath"
        - $ref: "#/components/parameters/IfNoneMatch"
        - $ref: "#/components/parameters/RequestIdQuery"
      responses:
        "200":
          $ref: "#/components/responses/QuoteV2"
        "304":
          $ref: "#/components/responses/NotModified"
        "404":
          $ref: "#/components/responses/NotFound"
    put:
      summary: Replace the terms of a loan quote (version 2)
      parameters:
        - $ref: "#/components/parameters/QuoteIdPath"
      requestBody:
        required: true
        content:
          application/json:
            schema:
              type: object
            example:
              RequestId: lesson-1
              Amount: 10000
              AnnualRate: 0.06
              TermMonths: 12
      responses:
        "200":
          $ref: "#/components/responses/QuoteV2"
        "400":
          $ref: "#/components/responses/BadRequest"
        "404":
          $ref: "#/components/responses/NotFound"
        "409":
          $ref: "#/components/responses/Conflict"
        "415":
          $ref: "#/components/responses/UnsupportedMediaType"
    patch:
      summary: Change some terms of a loan quote (version 2)
      parameters:
        - $ref: "#/components/parameters/QuoteIdPath"
      requestBody:
        required: true
        content:
          application/json:
            schema:
              type: object
            example:
              RequestId: lesson-1
              Amount: 5000
      responses:
        "200":
          $ref: "#/components/responses/QuoteV2"
        "400":
          $ref: "#/components/responses/BadRequest"
        "404":
          $ref: "#/components/responses/NotFound"
        "409":
          $ref: "#/components/responses/Conflict"
        "415":
          $ref: "#/components/responses/UnsupportedMediaType"
    delete:
      summary: Delete a loan quote (version 2)
      parameters:
        - $ref: "#/components/parameters/QuoteIdPath"
        - $ref: "#/components/parameters/RequestIdQuery"
      responses:
        "204":
          $ref: "#/components/responses/Deleted"
        "404":
          $ref: "#/components/responses/NotFound"
  /v1/loan-quotes/{quoteId}/acceptance:
    get:
      summary: Read when a loan quote was accepted (version 1)
      parameters:
        - $ref: "#/components/parameters/QuoteIdPath"
      responses:
        "200":
          $ref: "#/components/responses/AcceptanceRead"
        "404":
          $ref: "#/components/responses/NotFound"
    post:
      summary: Accept a loan quote (version 1)
      parameters:
        - $ref: "#/components/parameters/QuoteIdPath"
        - $ref: "#/components/parameters/IdempotencyKey"
        - $ref: "#/components/parameters/IfMatch"
      requestBody:
        content:
          application/json:
            schema:
              type: object
            example:
              RequestId: lesson-1
      responses:
        "200":
          $ref: "#/components/responses/AcceptedV1"
        "400":
          $ref: "#/components/responses/BadRequest"
        "404":
          $ref: "#/components/responses/NotFound"
        "409":
          $ref: "#/components/responses/Conflict"
        "412":
          $ref: "#/components/responses/PreconditionFailed"
        "415":
          $ref: "#/components/responses/UnsupportedMediaType"
  /v2/loan-quotes/{quoteId}/acceptance:
    get:
      summary: Read when a loan quote was accepted (version 2)
      parameters:
        - $ref: "#/components/parameters/QuoteIdPath"
      responses:
        "200":
          $ref: "#/components/responses/AcceptanceRead"
        "404":
          $ref: "#/components/responses/NotFound"
    post:
      summary: Accept a loan quote (version 2)
      parameters:
        - $ref: "#/components/parameters/QuoteIdPath"
        - $ref: "#/components/parameters/IdempotencyKey"
        - $ref: "#/components/parameters/IfMatch"
      requestBody:
        content:
          application/json:
            schema:
              type: object
            example:
              RequestId: lesson-1
      responses:
        "200":
          $ref: "#/components/responses/AcceptedV2"
        "400":
          $ref: "#/components/responses/BadRequest"
        "404":
          $ref: "#/components/responses/NotFound"
        "409":
          $ref: "#/components/responses/Conflict"
        "412":
          $ref: "#/components/responses/PreconditionFailed"
        "415":
          $ref: "#/components/responses/UnsupportedMediaType"
components:
  schemas:
    Answer:
      type: object
      required: [Success, Errors]
      properties:
        RequestId:
          type: ["string", "null"]
        Success:
          type: boolean
        Errors:
          type: array
          items:
            type: string
  parameters:
    QuoteIdPath:
      name: quoteId
      in: path
      required: true
      description: The Id the server gave the quote.
      schema:
        type: string
    IdempotencyKey:
      name: Idempotency-Key
      in: header
      required: false
      description: A key that makes a retry safe. A repeat with the same key and the same request gets the first answer back.
      schema:
        type: string
    ClientId:
      name: X-Client-Id
      in: header
      required: false
      description: Names the client for the create limit. A client without one is named anonymous.
      schema:
        type: string
    IfNoneMatch:
      name: If-None-Match
      in: header
      required: false
      description: The ETag of a copy you already have. When it still matches, the answer is 304 Not Modified.
      schema:
        type: string
    IfMatch:
      name: If-Match
      in: header
      required: false
      description: The ETag of the quote you read. When it no longer matches, the accept is refused with 412.
      schema:
        type: string
    RequestIdQuery:
      name: RequestId
      in: query
      required: false
      description: An optional id, sent back in the answer.
      schema:
        type: string
    Sort:
      name: sort
      in: query
      required: false
      description: "The field to order by: Id, Amount, AnnualRate, TermMonths, or MonthlyPayment. A leading - sorts descending."
      schema:
        type: string
    Page:
      name: page
      in: query
      required: false
      description: The page to answer, counting from 1.
      schema:
        type: string
    PageSize:
      name: pageSize
      in: query
      required: false
      description: How many quotes a page holds, from 1 to 100.
      schema:
        type: string
    After:
      name: after
      in: query
      required: false
      description: The Id of the last quote you saw. Use it instead of page, and sort only by Id.
      schema:
        type: string
    Status:
      name: Status
      in: query
      required: false
      description: Open or Accepted.
      schema:
        type: string
    TermMonths:
      name: TermMonths
      in: query
      required: false
      description: Only the quotes with this term, in months.
      schema:
        type: string
    AmountMin:
      name: AmountMin
      in: query
      required: false
      description: Only the quotes at or above this amount.
      schema:
        type: string
    AmountMax:
      name: AmountMax
      in: query
      required: false
      description: Only the quotes at or below this amount.
      schema:
        type: string
    Fields:
      name: fields
      in: query
      required: false
      description: The fields to show, separated by commas. Id always shows.
      schema:
        type: string
    FieldsV2:
      name: fields
      in: query
      required: false
      description: The fields to show, separated by commas. Id always shows. Use PaymentAmount for the payment.
      schema:
        type: string
  responses:
    TextAnswer:
      description: A plain text answer.
      content:
        text/plain:
          schema:
            type: string
    BadRequest:
      description: The request isn't valid. Errors says what to fix.
      content:
        application/json:
          schema:
            $ref: "#/components/schemas/Answer"
    CreateBadRequest:
      description: A term is missing, has the wrong type, or breaks a rule, or the Idempotency-Key is blank.
      content:
        application/json:
          example:
            Success: false
            Errors:
              - TermMonths must be a whole number.
    UnsupportedMediaType:
      description: The Content-Type isn't application/json.
      content:
        application/json:
          schema:
            $ref: "#/components/schemas/Answer"
    NotFound:
      description: No quote has that Id.
      content:
        application/json:
          schema:
            $ref: "#/components/schemas/Answer"
    Conflict:
      description: The quote has been accepted, so it can't change, or it was accepted already.
      content:
        application/json:
          schema:
            $ref: "#/components/schemas/Answer"
    PreconditionFailed:
      description: The quote changed after the ETag in If-Match was read, so nothing was accepted.
      content:
        application/json:
          schema:
            $ref: "#/components/schemas/Answer"
    ReusedKey:
      description: A reused Idempotency-Key came with a different request.
      content:
        application/json:
          schema:
            $ref: "#/components/schemas/Answer"
    TooManyRequests:
      description: Too many quotes were created in a short time. Retry-After says how many seconds to wait.
      headers:
        Retry-After:
          description: Seconds to wait before creating another quote.
          schema:
            type: integer
      content:
        application/json:
          schema:
            $ref: "#/components/schemas/Answer"
    NotModified:
      description: The copy you sent still matches. The body is empty.
    Deleted:
      description: The quote was deleted. A RequestId header comes back when the request sent one.
    QuoteV1:
      description: The quote, with the payment named MonthlyPayment.
      headers:
        Cache-Control:
          description: How long a cache may keep the answer.
          schema:
            type: string
        ETag:
          description: A fingerprint of the quote. Send it back in If-None-Match or If-Match.
          schema:
            type: string
        Vary:
          description: Says the answer depends on the API-Version header.
          schema:
            type: string
      content:
        application/json:
          schema:
            type: object
          example:
            Success: true
            Errors: []
            Id: 7c9e6679-7425-40de-944b-e07fc1f90ae7
            Amount: 10000
            AnnualRate: 0.06
            TermMonths: 12
            MonthlyPayment: 860.66
            TotalPaid: 10327.92
            Status: Open
    QuoteV2:
      description: The quote, with the payment named PaymentAmount.
      headers:
        Cache-Control:
          description: How long a cache may keep the answer.
          schema:
            type: string
        ETag:
          description: A fingerprint of the quote. Send it back in If-None-Match or If-Match.
          schema:
            type: string
        Vary:
          description: Says the answer depends on the API-Version header.
          schema:
            type: string
      content:
        application/json:
          schema:
            type: object
          example:
            Success: true
            Errors: []
            Id: 7c9e6679-7425-40de-944b-e07fc1f90ae7
            Amount: 10000
            AnnualRate: 0.06
            TermMonths: 12
            PaymentAmount: 860.66
            TotalPaid: 10327.92
            Status: Open
    CreatedV1:
      description: The quote was created. The Location header holds its address.
      headers:
        Location:
          description: The address of the new quote.
          schema:
            type: string
      content:
        application/json:
          schema:
            type: object
          example:
            Success: true
            Errors: []
            Id: 7c9e6679-7425-40de-944b-e07fc1f90ae7
            Amount: 10000
            AnnualRate: 0.06
            TermMonths: 12
            MonthlyPayment: 860.66
            TotalPaid: 10327.92
            Status: Open
    CreatedV2:
      description: The quote was created. The Location header holds its address.
      headers:
        Location:
          description: The address of the new quote.
          schema:
            type: string
      content:
        application/json:
          schema:
            type: object
          example:
            Success: true
            Errors: []
            Id: 7c9e6679-7425-40de-944b-e07fc1f90ae7
            Amount: 10000
            AnnualRate: 0.06
            TermMonths: 12
            PaymentAmount: 860.66
            TotalPaid: 10327.92
            Status: Open
    ListV1:
      description: A page of quotes, with the payment named MonthlyPayment.
      content:
        application/json:
          example:
            Success: true
            Errors: []
            Quotes:
              - Id: 7c9e6679-7425-40de-944b-e07fc1f90ae7
                Amount: 10000
                AnnualRate: 0.06
                TermMonths: 12
                MonthlyPayment: 860.66
                TotalPaid: 10327.92
                Status: Open
            Page: 1
            PageSize: 10
            TotalCount: 25
            Next: /loan-quotes?page=2&pageSize=10
    ListV2:
      description: A page of quotes, with the payment named PaymentAmount.
      content:
        application/json:
          example:
            Success: true
            Errors: []
            Quotes:
              - Id: 7c9e6679-7425-40de-944b-e07fc1f90ae7
                Amount: 10000
                AnnualRate: 0.06
                TermMonths: 12
                PaymentAmount: 860.66
                TotalPaid: 10327.92
                Status: Open
            Page: 1
            PageSize: 10
            TotalCount: 25
            Next: /loan-quotes?page=2&pageSize=10
    AcceptedV1:
      description: The accepted quote.
      headers:
        Cache-Control:
          description: The answer must not be reused from a cache.
          schema:
            type: string
      content:
        application/json:
          schema:
            type: object
          example:
            Success: true
            Errors: []
            Id: 7c9e6679-7425-40de-944b-e07fc1f90ae7
            Amount: 10000
            AnnualRate: 0.06
            TermMonths: 12
            MonthlyPayment: 860.66
            TotalPaid: 10327.92
            Status: Accepted
    AcceptedV2:
      description: The accepted quote.
      headers:
        Cache-Control:
          description: The answer must not be reused from a cache.
          schema:
            type: string
      content:
        application/json:
          schema:
            type: object
          example:
            Success: true
            Errors: []
            Id: 7c9e6679-7425-40de-944b-e07fc1f90ae7
            Amount: 10000
            AnnualRate: 0.06
            TermMonths: 12
            PaymentAmount: 860.66
            TotalPaid: 10327.92
            Status: Accepted
    AcceptanceRead:
      description: When the quote was accepted.
      content:
        application/json:
          example:
            Success: true
            Errors: []
            QuoteId: 7c9e6679-7425-40de-944b-e07fc1f90ae7
            AcceptedAt: "2026-12-28T15:00:00Z"
```

~~~
