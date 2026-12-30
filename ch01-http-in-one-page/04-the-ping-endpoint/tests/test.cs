// Automatic check for the Ping stage. The server must already be running on port 5000.
using NUnit.Framework;

namespace LoanCalculator.Ch01.Tests;

[TestFixture]
public class PingTests
{
    private static readonly HttpClient Client = new() { BaseAddress = new Uri("http://localhost:5000") };

    [Test]
    public async Task Ping_answers_200_with_the_online_line()
    {
        var response = await Client.GetAsync("/ping");
        Assert.That((int)response.StatusCode, Is.EqualTo(200));
        var body = await response.Content.ReadAsStringAsync();
        Assert.That(body, Does.Contain("Loan Calculator is online"));
    }
}
