using LoanCalculator;

Console.WriteLine(Payment.MonthlyPaymentFor(10000m, 0.06m, 12));
Console.WriteLine(Payment.MonthlyPaymentFor(10000m, 0m, 12));
Console.WriteLine(Payment.MonthlyPaymentFor(250000m, 0.045m, 360));
