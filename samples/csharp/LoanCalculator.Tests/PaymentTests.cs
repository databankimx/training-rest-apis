using LoanCalculator;
using NUnit.Framework;

namespace LoanCalculator.Tests;

public class PaymentTests
{
    [Test]
    public void WorkedExamplesMatchChapter0()
    {
        Assert.That(Payment.MonthlyPaymentFor(10000m, 0.06m, 12), Is.EqualTo(860.66m));
        Assert.That(Payment.MonthlyPaymentFor(10000m, 0m, 12), Is.EqualTo(833.33m));
        Assert.That(Payment.MonthlyPaymentFor(250000m, 0.045m, 360), Is.EqualTo(1266.71m));
    }

    [Test]
    public void HalvesRoundAwayFromZero()
    {
        Assert.That(Payment.RoundToCents(0.125m), Is.EqualTo(0.13m));
        Assert.That(Payment.RoundToCents(0.135m), Is.EqualTo(0.14m));
    }

    [Test]
    public void ScheduleEndsAtZeroWithAnAdjustedFinalPayment()
    {
        var rows = Payment.ScheduleFor(10000m, 0.06m, 12);

        Assert.That(rows, Has.Count.EqualTo(12));
        Assert.That(rows[0].Interest, Is.EqualTo(50.00m));
        Assert.That(rows[0].RemainingBalance, Is.EqualTo(9189.34m));
        Assert.That(rows[10].RemainingBalance, Is.EqualTo(856.42m));
        Assert.That(rows[11].Payment, Is.EqualTo(860.70m));
        Assert.That(rows[11].RemainingBalance, Is.EqualTo(0.00m));
    }

    [Test]
    public void PrincipalAddsUpToTheAmount()
    {
        var rows = Payment.ScheduleFor(10000m, 0.06m, 12);
        Assert.That(rows.Sum(row => row.Principal), Is.EqualTo(10000.00m));
    }

    [Test]
    public void ZeroRateScheduleHasNoInterest()
    {
        var rows = Payment.ScheduleFor(10000m, 0m, 12);
        Assert.That(rows.All(row => row.Interest == 0m), Is.True);
        Assert.That(rows[11].RemainingBalance, Is.EqualTo(0.00m));
    }
}
