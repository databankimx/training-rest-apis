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
