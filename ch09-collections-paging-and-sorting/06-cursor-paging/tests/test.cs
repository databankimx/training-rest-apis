// Automatic check for this step. The server must already be running on port 5000.
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using NUnit.Framework;

namespace LoanCalculator.Ch09.Tests;

[TestFixture]
public class PagingTests
{
    private static readonly HttpClient Client = new() { BaseAddress = new Uri("http://localhost:5000") };
    private const string Seed = "7c9e6679-7425-40de-944b-e07fc1f90ae7";

    private static string Id(int n) => $"00000000-0000-4000-8000-{n:D12}";

    private static async Task<(int Status, JsonElement Answer, HttpResponseHeaders Headers)> Get(string path)
    {
        var response = await Client.GetAsync(path);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return ((int)response.StatusCode, document.RootElement.Clone(), response.Headers);
    }

    private static List<string> Ids(JsonElement answer) =>
        answer.GetProperty("Quotes").EnumerateArray().Select(quote => quote.GetProperty("Id").GetString()!).ToList();

    private static List<string> Errors(JsonElement answer) =>
        answer.GetProperty("Errors").EnumerateArray().Select(error => error.GetString()!).ToList();


    [Test]
    public async Task After_quote_ten_holds_quotes_eleven_to_twenty()
    {
        var (status, answer, _) = await Get($"/loan-quotes?after={Id(10)}");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(Ids(answer), Is.EqualTo(Enumerable.Range(11, 10).Select(Id).ToList()));
        Assert.That(answer.GetProperty("NextCursor").GetString(), Is.EqualTo(Id(20)));
    }

    [Test]
    public async Task The_last_cursor_page_has_no_next_cursor()
    {
        var (status, answer, _) = await Get($"/loan-quotes?after={Id(20)}");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(Ids(answer), Is.EqualTo(Enumerable.Range(21, 4).Select(Id).Append(Seed).ToList()));
        Assert.That(answer.GetProperty("NextCursor").ValueKind, Is.EqualTo(JsonValueKind.Null));
    }

    [Test]
    public async Task An_unknown_cursor_answers_400()
    {
        var (status, _, _) = await Get("/loan-quotes?after=not-a-quote");
        Assert.That(status, Is.EqualTo(400));
    }

    [Test]
    public async Task Page_and_after_together_answer_400()
    {
        var (status, _, _) = await Get($"/loan-quotes?page=2&after={Id(10)}");
        Assert.That(status, Is.EqualTo(400));
    }
}
