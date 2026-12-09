namespace LoanCalculator;

// Checks the loan terms against their limits (Chapter 0, step 4). Each failed check adds one message.
// Values that aren't numbers or whole months are rejected when the body is read, before this runs.
public static class Validation
{
    private const decimal MaxAmount = 10_000_000m;
    private const int MaxTermMonths = 600;

    public static List<string> ValidateTerms(decimal amount, decimal annualRate, int termMonths)
    {
        var errors = new List<string>();

        if (amount <= 0m)
        {
            errors.Add("Amount must be greater than 0.");
        }

        if (amount > MaxAmount)
        {
            errors.Add("Amount must be at most 10,000,000.");
        }

        if (annualRate < 0m || annualRate > 1m)
        {
            errors.Add("AnnualRate must be between 0 and 1.");
        }

        if (termMonths < 1 || termMonths > MaxTermMonths)
        {
            errors.Add("TermMonths must be between 1 and 600.");
        }

        return errors;
    }
}
