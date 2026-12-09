using LoanCalculator;
using NUnit.Framework;

namespace LoanCalculator.Tests;

public class StoreTests
{
    [Test]
    public void ACreatedQuoteCanBeReadBack()
    {
        var store = new QuoteStore();
        var quote = store.Create(10000m, 0.06m, 12);
        Assert.That(store.Get(quote.Id), Is.EqualTo(quote));
        Assert.That(quote.MonthlyPayment, Is.EqualTo(860.66m));
    }

    [Test]
    public void EachQuoteGetsItsOwnId()
    {
        var store = new QuoteStore();
        var first = store.Create(10000m, 0.06m, 12);
        var second = store.Create(10000m, 0.06m, 12);
        Assert.That(first.Id, Is.Not.EqualTo(second.Id));
        Assert.That(store.ListAll(), Has.Count.EqualTo(2));
    }

    [Test]
    public void UpdateKeepsTheIdAndRecalculatesThePayment()
    {
        var store = new QuoteStore();
        var quote = store.Create(10000m, 0.06m, 12);
        var updated = store.Update(quote.Id, 12000m, 0.05m, 24);
        Assert.That(updated!.Id, Is.EqualTo(quote.Id));
        Assert.That(updated.MonthlyPayment, Is.EqualTo(Payment.MonthlyPaymentFor(12000m, 0.05m, 24)));
        Assert.That(store.Get(quote.Id)!.TermMonths, Is.EqualTo(24));
    }

    [Test]
    public void UpdateOfAnUnknownIdReturnsNull()
    {
        Assert.That(new QuoteStore().Update("missing", 1000m, 0.05m, 12), Is.Null);
    }

    [Test]
    public void DeleteRemovesTheQuoteOnce()
    {
        var store = new QuoteStore();
        var quote = store.Create(10000m, 0.06m, 12);
        Assert.That(store.Delete(quote.Id), Is.True);
        Assert.That(store.Get(quote.Id), Is.Null);
        Assert.That(store.Delete(quote.Id), Is.False);
    }

    [Test]
    public void ScheduleEndsAtZeroWithTheAdjustedFinalPayment()
    {
        var store = new QuoteStore();
        var quote = store.Create(10000m, 0.06m, 12);
        var rows = store.Schedule(quote.Id)!;
        Assert.That(rows, Has.Count.EqualTo(12));
        Assert.That(rows[^1].Payment, Is.EqualTo(860.70m));
        Assert.That(rows[^1].RemainingBalance, Is.EqualTo(0.00m));
    }

    [Test]
    public void ScheduleOfAnUnknownIdIsNull()
    {
        Assert.That(new QuoteStore().Schedule("missing"), Is.Null);
    }
}
