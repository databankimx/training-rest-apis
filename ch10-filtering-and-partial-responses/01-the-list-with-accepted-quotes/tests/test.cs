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
    public async Task The_list_holds_all_the_quotes_and_four_are_accepted()
    {
        var (status, answer, _) = await Get("/loan-quotes?pageSize=100");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(Ids(answer), Has.Count.EqualTo(25));
        var accepted = answer.GetProperty("Quotes").EnumerateArray()
            .Where(quote => quote.GetProperty("Status").GetString() == "Accepted")
            .Select(quote => quote.GetProperty("Id").GetString()!).ToList();
        Assert.That(accepted, Is.EqualTo(new List<string> { Id(5), Id(10), Id(15), Id(20) }));
    }

    [Test]
    public async Task A_seeded_accepted_quote_answers_409_on_a_second_accept()
    {
        Assert.That(await Post($"/loan-quotes/{Id(5)}/acceptance", "{\"RequestId\":\"x\"}"), Is.EqualTo(409));
    }
}
