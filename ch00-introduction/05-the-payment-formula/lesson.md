# The Payment Formula

The monthly payment uses the standard amortization formula. Here it is, with `P` for the amount, `r` for the monthly rate, and `n` for the number of monthly payments:

```
r = AnnualRate / 12
M = P * r / (1 - (1 + r)^(-n))
```

The monthly rate is the yearly rate divided by 12. That's the convention most consumer loan quotes use, so it's the one we use too. You may see the formula written with different letters in other sources. The arithmetic is the same.

## The zero-interest case

When `AnnualRate` is 0, `r` is 0. Put that into the formula, and the top of the fraction becomes zero, and so does the bottom. Zero divided by zero gives no answer, so the formula can't be used as written.

The fix is simple. With no interest, the payment is the amount spread evenly over the months:

```
M = P / n
```

The API must check for this case before it runs the formula. A platform that skips the check fails with a division error, and the message is not helpful. The check costs one line, and it's the kind of line that's easy to forget until the first learner tries a 0 percent loan.

## Worked examples

Here are three requests and the monthly payments they should produce. Each payment is rounded to cents, using the rule in the next step.

| Amount | AnnualRate | TermMonths | MonthlyPayment |
|---|---|---|---|
| 10000 | 0.06 | 12 | 860.66 |
| 10000 | 0 | 12 | 833.33 |
| 250000 | 0.045 | 360 | 1266.71 |

Check the first one with a calculator before you go on. If you get 860.65 or 860.67, the difference almost certainly comes from how many decimal places you carried through the arithmetic. Carry more places, and the answer settles on 860.66.

## Try it

Run the formula on the three worked examples. Each line should match the table above.

~~~examples readonly
```csharp
using LoanCalculator;

Console.WriteLine(Payment.MonthlyPaymentFor(10000m, 0.06m, 12));
Console.WriteLine(Payment.MonthlyPaymentFor(10000m, 0m, 12));
Console.WriteLine(Payment.MonthlyPaymentFor(250000m, 0.045m, 360));
```
```python
from loancalculator.payment import monthly_payment

print(monthly_payment(10000, "0.06", 12))
print(monthly_payment(10000, "0", 12))
print(monthly_payment(250000, "0.045", 360))
```
```javascript
import { monthlyPayment } from './loancalculator/payment.js';

console.log(monthlyPayment(10000, '0.06', 12).toFixed(2));
console.log(monthlyPayment(10000, '0', 12).toFixed(2));
console.log(monthlyPayment(250000, '0.045', 360).toFixed(2));
```
~~~

## The library code behind these calls

The examples above call the library. Here is the code that runs inside those calls, in each language.

~~~examples readonly
```csharp
// From samples/csharp/LoanCalculator/Payment.cs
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
```
```python
# From samples/python/loancalculator/payment.py
def monthly_payment(amount, annual_rate, term_months) -> Decimal:
    principal = _decimal(amount)
    rate = _decimal(annual_rate)
    months = int(term_months)
    if rate == 0:
        return round_to_cents(principal / months)
    monthly_rate = rate / MONTHS_PER_YEAR
    return round_to_cents(principal * monthly_rate / (1 - (1 + monthly_rate) ** -months))
```
```javascript
// From samples/javascript/loancalculator/payment.js
export function monthlyPayment(amount, annualRate, termMonths) {
  const principal = D(amount);
  const rate = D(annualRate);
  const months = Number(termMonths);
  if (rate.isZero()) return roundToCents(principal.div(months));
  const monthlyRate = rate.div(MONTHS_PER_YEAR);
  const factor = D(1).minus(D(1).plus(monthlyRate).pow(-months));
  return roundToCents(principal.times(monthlyRate).div(factor));
}
```
~~~
