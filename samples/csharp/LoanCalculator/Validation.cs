namespace LoanCalculator;

/// <summary>
/// Provides methods to validate loan terms such as amount, annual interest rate, and term in months.
/// </summary>
public static class Validation
{
    // Maximum allowed loan amount
    private const decimal MaxAmount = 10_000_000m;

    // Maximum allowed term in months.
    private const int MaxTermMonths = 600;

    /// <summary>
    /// Validates the specified loan terms and returns a list of error messages for any invalid values.
    /// </summary>
    /// <param name="amount">The loan amount to validate.</param>
    /// <param name="annualRate">The annual interest rate to validate.</param>
    /// <param name="termMonths">The loan term in months to validate.</param>
    /// <returns>A list of error messages for any invalid values.</returns>
    public static List<string> ValidateTerms(decimal amount, decimal annualRate, int termMonths)
    {
        var errors = new List<string>();

        if (amount <= 0m)
        {
            errors.Add("Amount must be greater than 0.");
        }

        if (amount > MaxAmount)
        {
            errors.Add($"Amount must be at most {MaxAmount:,}.");
        }

        if (annualRate < 0m || annualRate > 1m)
        {
            errors.Add("AnnualRate must be between 0 and 1.");
        }

        if (termMonths < 1 || termMonths > MaxTermMonths)
        {
            errors.Add($"TermMonths must be between 1 and {MaxTermMonths}.");
        }

        return errors;
    }
}
