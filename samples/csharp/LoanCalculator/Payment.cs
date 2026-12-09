namespace LoanCalculator;

// Monthly payment and payment schedule. Every amount is rounded to cents, half away from zero (Chapter 0, step 6).
public static class Payment
{
    private const int MonthsPerYear = 12;

    public static decimal RoundToCents(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero);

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

public sealed record PaymentRow(
    int PaymentNumber,
    decimal Payment,
    decimal Interest,
    decimal Principal,
    decimal RemainingBalance);
