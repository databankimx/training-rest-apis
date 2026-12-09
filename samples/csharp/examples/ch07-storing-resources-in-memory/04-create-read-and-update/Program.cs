using LoanCalculator;

var store = new QuoteStore();
var quote = store.Create(10000m, 0.06m, 12);
Console.WriteLine(store.Get(quote.Id)!.MonthlyPayment);
var updated = store.Update(quote.Id, 12000m, 0.05m, 24)!;
Console.WriteLine($"{updated.TermMonths} {updated.MonthlyPayment}");
