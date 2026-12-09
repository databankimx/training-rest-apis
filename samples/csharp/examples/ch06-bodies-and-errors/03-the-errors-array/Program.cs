using System.Text.Json;
using LoanCalculator;

var request = new LoanRequest { RequestId = "123ABC", Amount = 0m, AnnualRate = 7m, TermMonths = 0 };
Console.WriteLine(JsonSerializer.Serialize(Calculation.CalculatePayment(request)));
