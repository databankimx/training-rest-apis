using LoanCalculator;

foreach (var method in new[] { "GET", "POST", "PUT", "PATCH", "DELETE" })
{
    Console.WriteLine(Methods.Describe(method));
}
