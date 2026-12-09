# Rounding

Money has cents, but the formula doesn't stop at cents. A payment computed to many decimal places has to be rounded to a whole number of cents, and the rounding rule decides which answer you see. The specification has three rules:

* Each monthly payment is rounded to cents, using half away from zero.
* Each month's interest is rounded to cents the same way.
* The final payment is adjusted so the balance reaches exactly 0.00.

Half away from zero means a value exactly halfway between two cents goes to the larger cent. For positive amounts, `12.345` rounds to `12.35`, and `12.344` rounds to `12.34`.

## Why this rule

The most common alternative is banker's rounding, which sends a halfway value to the nearest even cent. It's used in some accounting and statistics work, and it's a perfectly respectable rule. It's also surprising. Under banker's rounding, `0.125` becomes `0.12`, and a borrower checking the schedule by hand would arrive at `0.13` and wonder why the API disagreed with them. Half away from zero matches the rule most people learned in school, so the answers match what they would write on paper.

Always rounding up is simple, but it overpays a little every month, so the loan would end early, and a lender's schedule doesn't work that way. Always rounding down underpays a little every month, so money is left over at the end. Either way you'd still need the final-payment adjustment. Since you need that adjustment anyway, half away from zero costs nothing extra and gives the answer people expect.

## The final payment

Rounding each payment leaves a few cents of difference over the full term. The last payment absorbs it. It's whatever is left of the balance, plus that month's interest, so the balance ends at exactly 0.00. The adjustment is usually a few cents, and you'll see it in the schedule.

## Every platform sets the rule explicitly

This is where learners get caught, so read this part twice. Each language has its own default rounding, and the defaults don't agree:

* C#'s `Math.Round` uses banker's rounding unless you ask for something else.
* Python's `round()` also uses banker's rounding unless you ask for something else.
* JavaScript's `Math.round` rounds halves upward, but floating-point arithmetic can still move a value across a halfway point, so it can't be trusted for money without care.

Every sample in this tutorial names its rounding mode in the call, so the rule is written down in the code and not hidden in a default. If you copy a formula from one language to another without checking the rounding, the numbers can change by a cent, and a cent is enough to make two platforms disagree.

## Try it

Each platform's default rounding gives a different answer for a halfway value. The first line in each block uses the default, and the second uses the rule the spec requires. Run them and compare.

~~~examples readonly
```csharp
using LoanCalculator;

Console.WriteLine(Payment.RoundToCents(0.125m));    // 0.13: half away from zero
Console.WriteLine(Payment.RoundToCents(1.005m));    // 1.01: decimal keeps 1.005 exact
```
```python
from decimal import Decimal
from loancalculator.payment import round_to_cents

print(round_to_cents(Decimal("0.125")))             # 0.13: half away from zero
print(round_to_cents(Decimal("1.005")))             # 1.01: Decimal keeps 1.005 exact
```
```javascript
import { roundToCents } from './loancalculator/payment.js';

console.log(roundToCents('0.125').toFixed(2));      // 0.13: half away from zero
console.log(roundToCents('1.005').toFixed(2));      // 1.01: decimal.js keeps 1.005 exact
```
~~~

## The library code behind these calls

The examples above call the library. Here is the code that runs inside those calls, in each language.

~~~examples readonly
```csharp
// From samples/csharp/LoanCalculator/Payment.cs
    public static decimal RoundToCents(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero);
```
```python
# From samples/python/loancalculator/payment.py
def round_to_cents(value: Decimal) -> Decimal:
    return value.quantize(Decimal("0.01"), rounding=ROUND_HALF_UP)
```
```javascript
// From samples/javascript/loancalculator/payment.js
export function roundToCents(value) {
  return D(value).toDecimalPlaces(2, Decimal.ROUND_HALF_UP);
}
```
~~~
