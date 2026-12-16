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
    public async Task Page_two_names_page_three_as_next()
    {
        var (status, answer, headers) = await Get("/loan-quotes?page=2&pageSize=10");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(answer.GetProperty("Next").GetString(), Is.EqualTo("/loan-quotes?page=3&pageSize=10"));
        Assert.That(headers.GetValues("Link").First(), Is.EqualTo("</loan-quotes?page=3&pageSize=10>; rel=\"next\""));
    }

    [Test]
    public async Task The_last_page_has_no_next()
    {
        var (status, answer, headers) = await Get("/loan-quotes?page=3&pageSize=10");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(Ids(answer), Has.Count.EqualTo(5));
        Assert.That(answer.GetProperty("Next").ValueKind, Is.EqualTo(JsonValueKind.Null));
        Assert.That(headers.Any(header => header.Key == "Link"), Is.False);
    }
}
