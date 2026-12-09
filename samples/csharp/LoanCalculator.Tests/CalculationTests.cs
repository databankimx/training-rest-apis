using System.Text.Json;
using LoanCalculator;
using NUnit.Framework;

namespace LoanCalculator.Tests;

public class CalculationTests
{
    private static LoanRequest GoodRequest() => new()
    {
        RequestId = "123ABC",
        Amount = 10000m,
        AnnualRate = 0.06m,
        TermMonths = 12,
    };

    [Test]
    public void AValidRequestReturnsThePayment()
    {
        var response = Calculation.CalculatePayment(GoodRequest());
        Assert.That(response.Success, Is.True);
        Assert.That(response.Errors, Is.Empty);
        Assert.That(response.MonthlyPayment, Is.EqualTo(860.66m));
    }

    [Test]
    public void BadTermsReturnErrorsAndNoPayment()
    {
        var bad = new LoanRequest { RequestId = "123ABC", Amount = 0m, AnnualRate = 7m, TermMonths = 0 };
        var response = Calculation.CalculatePayment(bad);
        Assert.That(response.Success, Is.False);
        Assert.That(response.Errors, Has.Count.EqualTo(3));
        Assert.That(response.MonthlyPayment, Is.Null);
    }

    [Test]
    public void TheResponseSerializesWithPascalCaseNames()
    {
        var json = JsonSerializer.Serialize(Calculation.CalculatePayment(GoodRequest()));
        Assert.That(json, Is.EqualTo("{\"RequestId\":\"123ABC\",\"Success\":true,\"Errors\":[],\"MonthlyPayment\":860.66}"));
    }
}
