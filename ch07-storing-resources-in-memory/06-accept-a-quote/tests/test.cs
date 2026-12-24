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
    public async Task List_answers_with_the_quotes_it_holds()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(body.GetProperty("Quotes").ValueKind, Is.EqualTo(JsonValueKind.Array));
        Assert.That(body.TryGetProperty("RequestId", out _), Is.False);
    }

    [Test]
    public async Task List_repeats_the_request_id_when_one_is_sent()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes?RequestId=123ABC");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(body.GetProperty("RequestId").GetString(), Is.EqualTo("123ABC"));
    }

    [Test]
    public async Task Create_answers_201_with_a_location_and_the_quote()
    {
        var (status, location, body) = await Send(HttpMethod.Post, "/loan-quotes", """{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":12}""");
        Assert.That(status, Is.EqualTo(201));
        Assert.That(location, Is.EqualTo($"/loan-quotes/{body.GetProperty("Id").GetString()}"));
        Assert.That(body.GetProperty("RequestId").GetString(), Is.EqualTo("123ABC"));
        Assert.That(body.GetProperty("MonthlyPayment").GetDecimal(), Is.EqualTo(860.66m));
        Assert.That(body.GetProperty("Status").GetString(), Is.EqualTo("Open"));
    }

    [Test]
    public async Task Create_without_a_request_id_still_creates_the_quote()
    {
        var (status, _, body) = await Send(HttpMethod.Post, "/loan-quotes", """{"Amount":10000,"AnnualRate":0.06,"TermMonths":12}""");
        Assert.That(status, Is.EqualTo(201));
        Assert.That(body.TryGetProperty("RequestId", out _), Is.False);
    }

    [Test]
    public async Task Create_with_a_term_outside_its_limit_answers_400()
    {
        var (status, _, body) = await Send(HttpMethod.Post, "/loan-quotes", """{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":0}""");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(body.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Does.Contain("TermMonths must be between 1 and 600."));
    }

    [Test]
    public async Task Read_answers_the_quote_with_its_id()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(body.GetProperty("Id").GetString(), Is.EqualTo("7c9e6679-7425-40de-944b-e07fc1f90ae7"));
        Assert.That(body.GetProperty("Status").GetString(), Is.EqualTo("Open"));
        Assert.That(body.TryGetProperty("RequestId", out _), Is.False);
    }

    [Test]
    public async Task Read_repeats_the_request_id_when_one_is_sent()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7?RequestId=123ABC");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(body.GetProperty("RequestId").GetString(), Is.EqualTo("123ABC"));
    }

    [Test]
    public async Task Read_of_an_unknown_id_answers_404()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes/00000000-0000-0000-0000-000000000000");
        Assert.That(status, Is.EqualTo(404));
        Assert.That(body.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Does.Contain("No quote has the Id 00000000-0000-0000-0000-000000000000."));
    }

    [Test]
    public async Task Read_of_an_unknown_id_repeats_the_request_id()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes/00000000-0000-0000-0000-000000000000?RequestId=123ABC");
        Assert.That(status, Is.EqualTo(404));
        Assert.That(body.GetProperty("RequestId").GetString(), Is.EqualTo("123ABC"));
    }

    [Test]
    public async Task Put_changes_the_terms_and_recomputes_the_payment()
    {
        var id = await CreateQuote();
        var (status, _, body) = await Send(HttpMethod.Put, $"/loan-quotes/{id}", """{"Amount":10000,"AnnualRate":0.06,"TermMonths":24}""");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(body.GetProperty("TermMonths").GetInt32(), Is.EqualTo(24));
        Assert.That(body.GetProperty("MonthlyPayment").GetDecimal(), Is.EqualTo(443.21m));
        Assert.That(body.GetProperty("Status").GetString(), Is.EqualTo("Open"));
    }

    [Test]
    public async Task Put_repeats_the_request_id_when_one_is_sent()
    {
        var id = await CreateQuote();
        var (status, _, body) = await Send(HttpMethod.Put, $"/loan-quotes/{id}", """{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":24}""");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(body.GetProperty("RequestId").GetString(), Is.EqualTo("123ABC"));
    }

    [Test]
    public async Task Put_to_an_unknown_id_answers_404()
    {
        var (status, _, body) = await Send(HttpMethod.Put, "/loan-quotes/00000000-0000-0000-0000-000000000000", """{"Amount":10000,"AnnualRate":0.06,"TermMonths":24}""");
        Assert.That(status, Is.EqualTo(404));
        Assert.That(body.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Does.Contain("No quote has the Id 00000000-0000-0000-0000-000000000000."));
    }

    [Test]
    public async Task Put_with_a_bad_term_answers_400_and_keeps_the_quote()
    {
        var id = await CreateQuote();
        var (status, _, body) = await Send(HttpMethod.Put, $"/loan-quotes/{id}", """{"Amount":10000,"AnnualRate":0.06,"TermMonths":0}""");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(body.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Does.Contain("TermMonths must be between 1 and 600."));
        var (_, _, after) = await Send(HttpMethod.Get, $"/loan-quotes/{id}");
        Assert.That(after.GetProperty("TermMonths").GetInt32(), Is.EqualTo(12));
    }

    [Test]
    public async Task Delete_answers_204_and_the_quote_is_gone()
    {
        var id = await CreateQuote();
        var (status, _, _) = await Send(HttpMethod.Delete, $"/loan-quotes/{id}");
        Assert.That(status, Is.EqualTo(204));
        var (after, _, _) = await Send(HttpMethod.Get, $"/loan-quotes/{id}");
        Assert.That(after, Is.EqualTo(404));
    }

    [Test]
    public async Task Delete_repeats_the_request_id_in_a_header()
    {
        var id = await CreateQuote();
        var response = await Client.DeleteAsync($"/loan-quotes/{id}?RequestId=123ABC");
        Assert.That(response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.NoContent));
        Assert.That(response.Headers.GetValues("RequestId").First(), Is.EqualTo("123ABC"));
    }

    [Test]
    public async Task Delete_without_a_request_id_sends_no_header()
    {
        var id = await CreateQuote();
        var response = await Client.DeleteAsync($"/loan-quotes/{id}");
        Assert.That(response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.NoContent));
        Assert.That(response.Headers.Contains("RequestId"), Is.False);
    }

    [Test]
    public async Task Delete_of_an_unknown_id_answers_404()
    {
        var (status, _, body) = await Send(HttpMethod.Delete, "/loan-quotes/00000000-0000-0000-0000-000000000000?RequestId=123ABC");
        Assert.That(status, Is.EqualTo(404));
        Assert.That(body.GetProperty("RequestId").GetString(), Is.EqualTo("123ABC"));
    }

    [Test]
    public async Task Accept_answers_200_with_the_accepted_quote()
    {
        var id = await CreateQuote();
        var (status, _, body) = await Send(HttpMethod.Post, $"/loan-quotes/{id}/acceptance");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(body.GetProperty("Id").GetString(), Is.EqualTo(id));
        Assert.That(body.GetProperty("Status").GetString(), Is.EqualTo("Accepted"));
    }

    [Test]
    public async Task Accept_twice_answers_409()
    {
        var id = await CreateQuote();
        await Send(HttpMethod.Post, $"/loan-quotes/{id}/acceptance");
        var (status, _, body) = await Send(HttpMethod.Post, $"/loan-quotes/{id}/acceptance");
        Assert.That(status, Is.EqualTo(409));
        Assert.That(body.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Does.Contain("This quote has already been accepted."));
    }

    [Test]
    public async Task Put_after_accept_answers_409()
    {
        var id = await CreateQuote();
        await Send(HttpMethod.Post, $"/loan-quotes/{id}/acceptance");
        var (status, _, body) = await Send(HttpMethod.Put, $"/loan-quotes/{id}", """{"Amount":10000,"AnnualRate":0.06,"TermMonths":24}""");
        Assert.That(status, Is.EqualTo(409));
        Assert.That(body.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Does.Contain("An accepted quote can't be changed."));
    }

    [Test]
    public async Task Accept_repeats_the_request_id_from_the_body()
    {
        var id = await CreateQuote();
        var (status, _, body) = await Send(HttpMethod.Post, $"/loan-quotes/{id}/acceptance", """{"RequestId":"123ABC"}""");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(body.GetProperty("RequestId").GetString(), Is.EqualTo("123ABC"));
    }

    [Test]
    public async Task Accept_of_an_unknown_id_answers_404()
    {
        var (status, _, body) = await Send(HttpMethod.Post, "/loan-quotes/00000000-0000-0000-0000-000000000000/acceptance");
        Assert.That(status, Is.EqualTo(404));
        Assert.That(body.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()), Does.Contain("No quote has the Id 00000000-0000-0000-0000-000000000000."));
    }
}
