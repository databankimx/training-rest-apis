using LoanCalculator;

foreach (var error in Validation.ValidateTerms(0m, 7m, 0))
{
    Console.WriteLine(error);
}
