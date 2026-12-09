using LoanCalculator;

var store = new QuoteStore();
var quote = store.Create(10000m, 0.06m, 12);
Console.WriteLine(store.Get(quote.Id)!.MonthlyPayment);
