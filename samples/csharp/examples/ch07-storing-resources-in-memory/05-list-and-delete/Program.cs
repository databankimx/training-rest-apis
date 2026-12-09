using LoanCalculator;

var store = new QuoteStore();
var first = store.Create(10000m, 0.06m, 12);
store.Create(12000m, 0.05m, 24);
Console.WriteLine(store.ListAll().Count);
store.Delete(first.Id);
Console.WriteLine($"{store.Get(first.Id) is null} {store.ListAll().Count}");
