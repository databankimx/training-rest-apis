using LoanCalculator;

Console.WriteLine(Payment.RoundToCents(0.125m));    // 0.13: half away from zero
Console.WriteLine(Payment.RoundToCents(1.005m));    // 1.01: decimal keeps 1.005 exact
