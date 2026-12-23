// Automatic check for the start-up stage. The server must already be running on port 5000.
using NUnit.Framework;

namespace LoanCalculator.Ch01.Tests;

[TestFixture]
public class StartUpTests
{
    private static readonly HttpClient Client = new() { BaseAddress = new Uri("http://localhost:5000") };

    [Test]
    public async Task Root_answers_200_with_the_hint()
    {
        var response = await Client.GetAsync("/");
        Assert.That((int)response.StatusCode, Is.EqualTo(200));
        var body = await response.Content.ReadAsStringAsync();
        Assert.That(body, Does.Contain("Loan Calculator reference server"));
    }
}
