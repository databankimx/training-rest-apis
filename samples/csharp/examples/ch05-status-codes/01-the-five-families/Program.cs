using LoanCalculator;

foreach (var code in new[] { 200, 201, 304, 400, 404, 500 })
{
    Console.WriteLine(Statuses.Describe(code));
}
