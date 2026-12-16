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
    public async Task The_next_link_keeps_the_filter()
    {
        var (status, answer, headers) = await Get("/loan-quotes?Status=Open&page=2&pageSize=10");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(answer.GetProperty("TotalCount").GetInt32(), Is.EqualTo(21));
        Assert.That(Ids(answer), Has.Count.EqualTo(10));
        Assert.That(answer.GetProperty("Next").GetString(), Is.EqualTo("/loan-quotes?Status=Open&pageSize=10&page=3"));
        Assert.That(headers.GetValues("Link").First(), Is.EqualTo("</loan-quotes?Status=Open&pageSize=10&page=3>; rel=\"next\""));
    }

    [Test]
    public async Task The_last_filtered_page_has_no_next()
    {
        var (status, answer, headers) = await Get("/loan-quotes?Status=Open&page=3&pageSize=10");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(Ids(answer), Has.Count.EqualTo(1));
        Assert.That(answer.GetProperty("Next").ValueKind, Is.EqualTo(JsonValueKind.Null));
        Assert.That(headers.Any(header => header.Key == "Link"), Is.False);
    }
}
