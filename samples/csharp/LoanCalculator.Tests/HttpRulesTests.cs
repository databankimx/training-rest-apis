using LoanCalculator;
using NUnit.Framework;

namespace LoanCalculator.Tests;

public class HttpRulesTests
{
    [Test]
    public void GetIsSafeAndIdempotent()
    {
        Assert.That(Methods.Describe("GET"), Is.EqualTo("GET: safe, idempotent"));
    }

    [Test]
    public void DeleteIsIdempotentButNotSafe()
    {
        Assert.That(Methods.Describe("DELETE"), Is.EqualTo("DELETE: idempotent"));
    }

    [Test]
    public void PostIsNeither()
    {
        Assert.That(Methods.Describe("POST"), Is.EqualTo("POST: neither safe nor idempotent"));
    }

    [Test]
    public void TheFirstDigitGivesTheFamily()
    {
        Assert.That(Statuses.Family(304), Is.EqualTo("redirect"));
        Assert.That(Statuses.Family(404), Is.EqualTo("client error"));
    }

    [Test]
    public void DescribeGivesTheCodeNameAndFamily()
    {
        Assert.That(Statuses.Describe(404), Is.EqualTo("404 Not Found: client error"));
        Assert.That(Statuses.Describe(200), Is.EqualTo("200 OK: success"));
    }
}
