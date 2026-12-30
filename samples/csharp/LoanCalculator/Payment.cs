namespace LoanCalculator;

/// <summary>
/// Monthly payment and payment schedule. Every amount is rounded to cents, half away from zero.
/// </summary>
public static class Payment
{
    // Number of months in a year.
    private const int MonthsPerYear = 12;

    /// <summary>
    /// Rounds the given value to the nearest cent, using midpoint rounding away from zero.
    /// </summary>
    /// <param name="value">The value to round.</param>
    /// <returns>The value rounded to the nearest cent.</returns>
    public static decimal RoundToCents(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Calculates the monthly payment for a loan given the amount, annual interest rate, and term in months.
    /// </summary>
    /// <param name="amount">The loan amount.</param>
    /// <param name="annualRate">The annual interest rate as a decimal (e.g., 0.05 for 5%).</param>
    /// <param name="termMonths">The loan term in months.</param>
    /// <returns>The monthly payment rounded to the nearest cent.</returns>
    public static decimal MonthlyPaymentFor(decimal amount, decimal annualRate, int termMonths)
    {
        if (annualRate == 0m)
        {
            return RoundToCents(amount / termMonths);
        }

        decimal monthlyRate = annualRate / MonthsPerYear;
        decimal factor = 1m - 1m / Power(1m + monthlyRate, termMonths);
        return RoundToCents(amount * monthlyRate / factor);
    }

    /// <summary>
    /// Calculates the payment schedule for a loan given the amount, annual interest rate, and term in months.
    /// </summary>
    /// <param name="amount">The loan amount.</param>
    /// <param name="annualRate">The annual interest rate as a decimal (e.g., 0.05 for 5%).</param>
    /// <param name="termMonths">The loan term in months.</param>
    /// <returns>A read-only list of payment rows representing the payment schedule.</returns>
    public static IReadOnlyList<PaymentRow> ScheduleFor(decimal amount, decimal annualRate, int termMonths)
    {
        decimal payment = MonthlyPaymentFor(amount, annualRate, termMonths);
        decimal monthlyRate = annualRate == 0m ? 0m : annualRate / MonthsPerYear;
        decimal balance = amount;
        var rows = new List<PaymentRow>(termMonths);

        for (int number = 1; number <= termMonths; number++)
        {
            decimal interest = RoundToCents(balance * monthlyRate);
            decimal principal;
            decimal pay;

            if (number < termMonths)
            {
                principal = payment - interest;
                pay = payment;
            }
            else
            {
                principal = balance;
                pay = principal + interest;
            }

            balance -= principal;
            rows.Add(new PaymentRow(number, pay, interest, principal, balance));
        }

        return rows;
    }

    // Multiplies by hand, because decimal has no power function. The exponent is a whole number of months.
    private static decimal Power(decimal value, int exponent)
    {
        decimal result = 1m;
        for (int i = 0; i < exponent; i++)
        {
            result *= value;
        }
        return result;
    }
}

/// <summary>
/// Represents a single row in the payment schedule for a loan.
/// </summary>
/// <param name="PaymentNumber">The sequential number of the payment.</param>
/// <param name="Payment">The total payment amount for this row.</param>
/// <param name="Interest">The interest portion of the payment.</param>
/// <param name="Principal">The principal portion of the payment.</param>
/// <param name="RemainingBalance">The remaining loan balance after this payment.</param>
public sealed record PaymentRow(
    int PaymentNumber,
    decimal Payment,
    decimal Interest,
    decimal Principal,
    decimal RemainingBalance);
