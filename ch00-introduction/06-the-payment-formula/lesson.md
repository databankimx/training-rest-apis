# The Payment Formula

A loan charges interest every month on the money still owed. To work out a fixed monthly payment that clears the loan exactly, the API needs one formula that accounts for that interest. The standard formula for a loan with equal monthly payments is called the amortization formula.

## The monthly rate

The formula works with the rate per month, not the rate per year. The monthly rate is the yearly rate divided by 12. That's the convention most consumer loan quotes use, so it's the one we use too.

## The formula

Here is the formula, with $P$ for the amount, $r$ for the monthly rate, and $n$ for the number of monthly payments:

$$
r = \frac{\text{AnnualRate}}{12}
$$

$$
M = \frac{P \cdot r}{1 - (1 + r)^{-n}}
$$

You may see the formula written with different letters in other sources. The arithmetic is the same.

## The zero-interest case

When `AnnualRate` is 0, $r$ is 0. Put that into the formula, and the top of the fraction becomes zero, and so does the bottom. Zero divided by zero gives no answer, so the formula can't be used as written.

The fix is simple. With no interest, the payment is the amount spread evenly over the months:

$$
M = \frac{P}{n}
$$

The API must check for this case before it runs the formula. A platform that skips the check fails with a division error, and the message is not helpful. The check costs one line, and it's the kind of line that's easy to forget until the first learner tries a 0 percent loan.

## Worked examples

Here are three requests and the monthly payments they should produce. Each payment is rounded to cents, using the rule in the next step.

| Amount | AnnualRate | TermMonths | MonthlyPayment |
|---|---|---|---|
| 10000 | 0.06 | 12 | 860.66 |
| 10000 | 0 | 12 | 833.33 |
| 250000 | 0.045 | 360 | 1266.71 |

Check the first one with a calculator before you go on. If you get 860.65 or 860.67, the difference almost certainly comes from how many decimal places you carried through the arithmetic. Carry more places, and the answer settles on 860.66.
