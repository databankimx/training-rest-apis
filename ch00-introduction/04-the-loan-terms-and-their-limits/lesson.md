# The Loan Terms and Their Limits

A loan request carries three terms. Each one has a limit, and the limits are part of the specification, so every platform enforces the same ones. If one platform accepted a term that another rejected, the two would disagree about what a valid request is, and that's the kind of bug nobody enjoys finding.

| Field | Type | Limits |
|---|---|---|
| `Amount` | decimal | Greater than 0, at most 10,000,000 |
| `AnnualRate` | decimal | 0 or more, at most 1 |
| `TermMonths` | integer | 1 to 600 |

## Amount

`Amount` is the principal, the money you borrow. It must be more than zero, because a loan of nothing isn't much of a loan. The upper limit of 10,000,000 is well past any ordinary loan. It also keeps the arithmetic far from the largest values any platform can hold, so a large request can't overflow a calculation.

## AnnualRate

`AnnualRate` is the yearly rate written as a fraction, so `0.06` means 6 percent. Zero is allowed, because a loan at 0 percent is common enough to need its own rule in the formula. The next step covers it.

The upper limit of 1 means 100 percent. A rate above that is almost always a mistake, such as typing `6` when you mean 6 percent. The limit catches that mistake before it produces a payment of several thousand dollars a month.

## TermMonths

`TermMonths` is the number of monthly payments. It must be a whole number from 1 to 600. A 600-month term is 50 years, which covers a 30-year mortgage with room to spare.

## How the checks run

Every platform runs the checks in the same order. Each failed check adds its own message to `Errors`, and the checks don't stop at the first failure. A request with a zero `Amount`, a rate of `7`, and a term of `0` gets three messages back, along with a 400 status code. The status codes are the seventh step.

## Try it

Run the checks on a request with three bad terms. Each message prints on its own line, in the same order every platform uses.

~~~examples readonly
```csharp
using LoanCalculator;

foreach (var error in Validation.ValidateTerms(0m, 7m, 0))
{
    Console.WriteLine(error);
}
```
```python
from loancalculator.validation import validate_terms

for error in validate_terms(0, 7, 0):
    print(error)
```
```javascript
import { validateTerms } from './loancalculator/validation.js';

for (const error of validateTerms(0, 7, 0)) {
  console.log(error);
}
```
~~~

## The library code behind these calls

The examples above call the library. Here is the code that runs inside those calls, in each language.

~~~examples readonly
```csharp
// From samples/csharp/LoanCalculator/Validation.cs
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
```
```python
# From samples/python/loancalculator/validation.py
def validate_terms(amount, annual_rate, term_months) -> list[str]:
    errors = []
    amount_value = _to_decimal(amount)
    if amount_value is None:
        errors.append("Amount must be a number.")
    else:
        if amount_value <= 0:
            errors.append("Amount must be greater than 0.")
        if amount_value > MAX_AMOUNT:
            errors.append("Amount must be at most 10,000,000.")
    rate = _to_decimal(annual_rate)
    if rate is None or rate < 0 or rate > 1:
        errors.append("AnnualRate must be between 0 and 1.")
    term = _to_decimal(term_months)
    if term is None or term != term.to_integral_value() or term < 1 or term > MAX_TERM_MONTHS:
        errors.append("TermMonths must be between 1 and 600.")
    return errors
```
```javascript
// From samples/javascript/loancalculator/validation.js
export function validateTerms(amount, annualRate, termMonths) {
  const errors = [];
  const amountValue = toDecimal(amount);
  if (amountValue === null) {
    errors.push('Amount must be a number.');
  } else {
    if (amountValue.lte(0)) errors.push('Amount must be greater than 0.');
    if (amountValue.gt(MAX_AMOUNT)) errors.push('Amount must be at most 10,000,000.');
  }
  const rate = toDecimal(annualRate);
  if (rate === null || rate.lt(0) || rate.gt(1)) errors.push('AnnualRate must be between 0 and 1.');
  const term = toDecimal(termMonths);
  if (term === null || !term.equals(term.toDecimalPlaces(0)) || term.lt(1) || term.gt(MAX_TERM_MONTHS)) {
    errors.push('TermMonths must be between 1 and 600.');
  }
  return errors;
}
```
~~~
