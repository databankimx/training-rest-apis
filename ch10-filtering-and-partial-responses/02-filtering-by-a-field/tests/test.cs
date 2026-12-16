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
    public async Task Filter_by_status_keeps_the_accepted_quotes()
    {
        var (status, answer, _) = await Get("/loan-quotes?Status=Accepted");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(Ids(answer), Is.EqualTo(new List<string> { Id(5), Id(10), Id(15), Id(20) }));
    }

    [Test]
    public async Task Filter_by_term_keeps_the_twelve_month_quotes()
    {
        var (_, answer, _) = await Get("/loan-quotes?TermMonths=12");
        Assert.That(Ids(answer), Is.EqualTo(new List<string> { Id(1), Id(6), Id(11), Id(16), Id(21), Seed }));
    }

    [Test]
    public async Task A_filter_with_no_matches_is_an_empty_list_not_an_error()
    {
        var (status, answer, _) = await Get("/loan-quotes?Status=Closed");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(Ids(answer), Is.Empty);
    }

    [Test]
    public async Task Filters_combine_with_sort()
    {
        var (_, answer, _) = await Get("/loan-quotes?Status=Accepted&sort=-Amount");
        Assert.That(Ids(answer), Is.EqualTo(new List<string> { Id(20), Id(15), Id(10), Id(5) }));
    }

    [Test]
    public async Task An_unknown_query_name_answers_400()
    {
        var (status, answer, _) = await Get("/loan-quotes?Color=red");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(Errors(answer), Is.EqualTo(new List<string> { "Unknown query parameter: Color." }));
    }

    [Test]
    public async Task A_term_that_is_not_a_number_answers_400()
    {
        var (status, answer, _) = await Get("/loan-quotes?TermMonths=abc");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(Errors(answer), Is.EqualTo(new List<string> { "TermMonths must be a whole number." }));
    }
}
