using LoanCalculator;
using NUnit.Framework;

namespace LoanCalculator.Tests;

public class ValidationTests
{
    [Test]
    public void ValidTermsHaveNoErrors()
    {
        Assert.That(Validation.ValidateTerms(10000m, 0.06m, 12), Is.Empty);
    }

    [Test]
    public void ZeroRateIsAllowed()
    {
        Assert.That(Validation.ValidateTerms(10000m, 0m, 12), Is.Empty);
    }

    [Test]
    public void EveryBadTermGetsItsMessage()
    {
        Assert.That(Validation.ValidateTerms(0m, 7m, 0), Is.EqualTo(new[]
        {
            "Amount must be greater than 0.",
            "AnnualRate must be between 0 and 1.",
            "TermMonths must be between 1 and 600.",
        }));
    }

    [Test]
    public void AmountAboveTheMaximumIsRejected()
    {
        Assert.That(Validation.ValidateTerms(10000001m, 0.06m, 12), Is.EqualTo(new[]
        {
            "Amount must be at most 10,000,000.",
        }));
    }
}
