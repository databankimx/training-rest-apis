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
