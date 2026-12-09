using LoanCalculator;

var store = new QuoteStore();
var quote = store.Create(10000m, 0.06m, 12);
var rows = store.Schedule(quote.Id)!;
Console.WriteLine($"{rows[0].Payment} {rows[^1].Payment} {rows[^1].RemainingBalance}");
