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
    }

    [Test]
    public async Task Create_answers_201_with_a_location_and_the_payment()
    {
        var (status, location, body) = await Send(HttpMethod.Post, "/loan-quotes", """{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":12}""");
        Assert.That(status, Is.EqualTo(201));
        Assert.That(location, Does.StartWith("/loan-quotes/"));
        Assert.That(body.GetProperty("MonthlyPayment").GetDecimal(), Is.EqualTo(860.66m));
        Assert.That(body.GetProperty("Status").GetString(), Is.EqualTo("Open"));
    }

    [Test]
    public async Task Read_answers_the_quote_and_an_unknown_id_gets_404()
    {
        string id = await CreateQuote();
        var (status, _, body) = await Send(HttpMethod.Get, $"/loan-quotes/{id}");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(body.GetProperty("Id").GetString(), Is.EqualTo(id));
        var (missing, _, _) = await Send(HttpMethod.Get, "/loan-quotes/does-not-exist");
        Assert.That(missing, Is.EqualTo(404));
    }

    [Test]
    public async Task Patch_changes_only_the_rate_and_put_replaces_the_terms()
    {
        string id = await CreateQuote();
        var (patchStatus, _, patched) = await Send(HttpMethod.Patch, $"/loan-quotes/{id}", """{"RequestId":"123ABC","AnnualRate":0.05}""");
        Assert.That(patchStatus, Is.EqualTo(200));
        Assert.That(patched.GetProperty("MonthlyPayment").GetDecimal(), Is.EqualTo(856.07m));
        Assert.That(patched.GetProperty("TermMonths").GetInt32(), Is.EqualTo(12));
        var (putStatus, _, replaced) = await Send(HttpMethod.Put, $"/loan-quotes/{id}", """{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":24}""");
        Assert.That(putStatus, Is.EqualTo(200));
        Assert.That(replaced.GetProperty("MonthlyPayment").GetDecimal(), Is.EqualTo(443.21m));
    }

    [Test]
    public async Task Delete_answers_204_and_a_second_delete_answers_404()
    {
        string id = await CreateQuote();
        var (first, _, _) = await Send(HttpMethod.Delete, $"/loan-quotes/{id}");
        Assert.That(first, Is.EqualTo(204));
        var (read, _, _) = await Send(HttpMethod.Get, $"/loan-quotes/{id}");
        Assert.That(read, Is.EqualTo(404));
        var (second, _, _) = await Send(HttpMethod.Delete, $"/loan-quotes/{id}");
        Assert.That(second, Is.EqualTo(404));
    }

    [Test]
    public async Task Accepting_a_quote_blocks_a_second_accept_and_any_change()
    {
        string id = await CreateQuote();
        var (accepted, location, _) = await Send(HttpMethod.Post, $"/loan-quotes/{id}/acceptance", """{"RequestId":"123ABC"}""");
        Assert.That(accepted, Is.EqualTo(201));
        Assert.That(location, Is.EqualTo($"/loan-quotes/{id}/acceptance"));
        var (again, _, _) = await Send(HttpMethod.Post, $"/loan-quotes/{id}/acceptance", """{"RequestId":"123ABC"}""");
        Assert.That(again, Is.EqualTo(409));
        var (changed, _, _) = await Send(HttpMethod.Patch, $"/loan-quotes/{id}", """{"RequestId":"123ABC","AnnualRate":0.05}""");
        Assert.That(changed, Is.EqualTo(409));
        var (_, _, read) = await Send(HttpMethod.Get, $"/loan-quotes/{id}");
        Assert.That(read.GetProperty("Status").GetString(), Is.EqualTo("Accepted"));
    }
}
