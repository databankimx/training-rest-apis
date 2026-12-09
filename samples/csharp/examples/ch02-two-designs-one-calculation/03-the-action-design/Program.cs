using System.Text.Json;
using LoanCalculator;

var request = new LoanRequest { RequestId = "123ABC", Amount = 10000m, AnnualRate = 0.06m, TermMonths = 12 };
Console.WriteLine(JsonSerializer.Serialize(Calculation.CalculatePayment(request)));
