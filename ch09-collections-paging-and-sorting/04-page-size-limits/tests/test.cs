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
    public async Task A_page_size_above_the_maximum_answers_400()
    {
        var (status, answer, _) = await Get("/loan-quotes?pageSize=500");
        Assert.That(status, Is.EqualTo(400));
        Assert.That(answer.GetProperty("Success").GetBoolean(), Is.False);
        Assert.That(Errors(answer), Is.EqualTo(new List<string> { "pageSize must be 100 or less." }));
    }

    [Test]
    public async Task A_page_size_of_zero_answers_400()
    {
        var (status, _, _) = await Get("/loan-quotes?pageSize=0");
        Assert.That(status, Is.EqualTo(400));
    }

    [Test]
    public async Task A_page_that_is_not_a_number_answers_400()
    {
        var (status, _, _) = await Get("/loan-quotes?page=abc");
        Assert.That(status, Is.EqualTo(400));
    }

    [Test]
    public async Task The_maximum_page_size_is_allowed()
    {
        var (status, answer, _) = await Get("/loan-quotes?pageSize=100");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(Ids(answer), Has.Count.EqualTo(25));
    }
}
