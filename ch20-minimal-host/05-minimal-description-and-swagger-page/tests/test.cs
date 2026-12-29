// Automatic check for this step. The server must already be running on port 5000.
using System.Net.Http;
using System.Text.Json;
using NUnit.Framework;

namespace LoanCalculator.Ch15.Minimal.Tests;

[TestFixture]
public class DescriptionTests
{
    private static readonly HttpClient Client = new() { BaseAddress = new Uri("http://localhost:5000") };

    private static async Task<JsonElement> Description()
    {
        var response = await Client.GetAsync("/openapi.json");
        Assert.That((int)response.StatusCode, Is.EqualTo(200));
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.Clone();
    }

    [Test]
    public async Task DescriptionIsServedWithTheTitle()
    {
        var document = await Description();
        Assert.That(document.GetProperty("info").GetProperty("title").GetString(), Is.EqualTo("Loan Calculator"));
    }

    [Test]
    public async Task DescriptionListsOnlyTheLoanQuoteRoutes()
    {
        var paths = (await Description()).GetProperty("paths").EnumerateObject().Select(property => property.Name).ToList();
        Assert.That(paths, Is.EquivalentTo(new[] { "/loan-quotes/{id}", "/loan-quotes" }));
    }

    [Test]
    public async Task DocsPageIsServed()
    {
        var response = await Client.GetAsync("/docs/index.html");
        Assert.That((int)response.StatusCode, Is.EqualTo(200));
        Assert.That(await response.Content.ReadAsStringAsync(), Does.Contain("swagger"));
    }
}
