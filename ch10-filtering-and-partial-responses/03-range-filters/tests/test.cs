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
    public async Task A_minimum_amount_keeps_quotes_at_or_above_it()
    {
        var (status, answer, _) = await Get("/loan-quotes?minAmount=60000");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(Ids(answer), Is.EqualTo(new List<string> { Id(23), Id(24) }));
    }

    [Test]
    public async Task A_maximum_amount_keeps_quotes_at_or_below_it()
    {
        var (_, answer, _) = await Get("/loan-quotes?maxAmount=7500");
        Assert.That(Ids(answer), Is.EqualTo(new List<string> { Id(1), Id(2) }));
    }

    [Test]
    public async Task A_minimum_and_maximum_together_keep_the_quotes_between_them()
    {
        var (_, answer, _) = await Get("/loan-quotes?minAmount=20000&maxAmount=30000");
        Assert.That(Ids(answer), Is.EqualTo(Enumerable.Range(7, 5).Select(Id).ToList()));
    }

    [Test]
    public async Task A_minimum_above_the_maximum_answers_400()
    {
        var (status, answer, _) = await Get("/loan-quotes?minAmount=60000&maxAmount=5000");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(Errors(answer), Is.EqualTo(new List<string> { "minAmount can't be more than maxAmount." }));
    }

    [Test]
    public async Task A_range_value_that_is_not_a_number_answers_400()
    {
        var (status, answer, _) = await Get("/loan-quotes?minAmount=abc");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(Errors(answer), Is.EqualTo(new List<string> { "minAmount must be a number." }));
    }
}
