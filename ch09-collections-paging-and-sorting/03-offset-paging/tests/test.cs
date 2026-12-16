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
    public async Task Without_paging_values_the_list_gives_the_first_ten()
    {
        var (status, answer, _) = await Get("/loan-quotes");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(Ids(answer), Is.EqualTo(Enumerable.Range(1, 10).Select(Id).ToList()));
    }

    [Test]
    public async Task Page_two_holds_quotes_eleven_to_twenty()
    {
        var (status, answer, _) = await Get("/loan-quotes?page=2&pageSize=10");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(answer.GetProperty("Page").GetInt32(), Is.EqualTo(2));
        Assert.That(answer.GetProperty("TotalCount").GetInt32(), Is.EqualTo(25));
        Assert.That(Ids(answer), Is.EqualTo(Enumerable.Range(11, 10).Select(Id).ToList()));
    }
}
