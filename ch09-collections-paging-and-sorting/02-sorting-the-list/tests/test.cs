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
    public async Task Sort_by_amount_puts_the_smallest_first()
    {
        var (status, answer, _) = await Get("/loan-quotes?sort=Amount");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(Ids(answer)[0], Is.EqualTo(Id(1)));
        Assert.That(Ids(answer), Has.Count.EqualTo(25));
    }

    [Test]
    public async Task A_minus_sign_reverses_the_order()
    {
        var (_, answer, _) = await Get("/loan-quotes?sort=-Amount");
        Assert.That(Ids(answer)[0], Is.EqualTo(Id(24)));
    }

    [Test]
    public async Task Quotes_with_the_same_value_keep_their_id_order()
    {
        var (_, answer, _) = await Get("/loan-quotes?sort=TermMonths");
        Assert.That(Ids(answer).Take(6).ToList(), Is.EqualTo(new List<string> { Id(1), Id(6), Id(11), Id(16), Id(21), Seed }));
    }

    [Test]
    public async Task An_unknown_field_answers_400()
    {
        var (status, answer, _) = await Get("/loan-quotes?sort=Status");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(answer.GetProperty("Success").GetBoolean(), Is.False);
    }
}
