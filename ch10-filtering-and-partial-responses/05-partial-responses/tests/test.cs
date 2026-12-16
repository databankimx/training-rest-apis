// Automatic check for this step. The server must already be running on port 5000.
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using NUnit.Framework;

namespace LoanCalculator.Ch10.Tests;

[TestFixture]
public class FilterTests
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

    private static async Task<int> Post(string path, string json)
    {
        var response = await Client.PostAsync(path, new StringContent(json, Encoding.UTF8, "application/json"));
        return (int)response.StatusCode;
    }

    private static List<string> Ids(JsonElement answer) =>
        answer.GetProperty("Quotes").EnumerateArray().Select(quote => quote.GetProperty("Id").GetString()!).ToList();

    private static List<string> Errors(JsonElement answer) =>
        answer.GetProperty("Errors").EnumerateArray().Select(error => error.GetString()!).ToList();

    private static List<string> Keys(JsonElement quote) =>
        quote.EnumerateObject().Select(property => property.Name).OrderBy(name => name, StringComparer.Ordinal).ToList();


    [Test]
    public async Task Without_fields_every_field_comes_back()
    {
        var (_, answer, _) = await Get("/loan-quotes");
        var first = answer.GetProperty("Quotes")[0];
        Assert.That(Keys(first), Is.EqualTo(new List<string> { "AnnualRate", "Amount", "Id", "MonthlyPayment", "Status", "TermMonths" }.OrderBy(name => name, StringComparer.Ordinal).ToList()));
    }

    [Test]
    public async Task Fields_keep_only_the_named_fields_and_always_the_id()
    {
        var (status, answer, _) = await Get("/loan-quotes?fields=Amount,Status");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(Keys(answer.GetProperty("Quotes")[0]), Is.EqualTo(new List<string> { "Amount", "Id", "Status" }));
    }

    [Test]
    public async Task A_fields_list_with_only_status_still_has_the_id()
    {
        var (_, answer, _) = await Get("/loan-quotes?fields=Status");
        Assert.That(Keys(answer.GetProperty("Quotes")[0]), Is.EqualTo(new List<string> { "Id", "Status" }));
    }

    [Test]
    public async Task Fields_works_with_a_filter()
    {
        var (_, answer, _) = await Get("/loan-quotes?Status=Accepted&fields=Amount");
        var quotes = answer.GetProperty("Quotes").EnumerateArray().ToList();
        Assert.That(quotes, Has.Count.EqualTo(4));
        Assert.That(quotes.All(quote => Keys(quote).SequenceEqual(new List<string> { "Amount", "Id" })), Is.True);
    }

    [Test]
    public async Task An_unknown_field_name_answers_400()
    {
        var (status, answer, _) = await Get("/loan-quotes?fields=Color");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(Errors(answer), Is.EqualTo(new List<string> { "fields has an unknown name: Color." }));
    }
}
