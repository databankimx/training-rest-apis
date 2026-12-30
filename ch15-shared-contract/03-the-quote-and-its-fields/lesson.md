# The Quote and Its Fields

A quote is the object the calculator stores. It has seven fields: `Id`, `Amount`, `AnnualRate`, `TermMonths`, `MonthlyPayment`, `Status`, and `TotalPaid`.

The caller sends three of them, the loan terms, and each one has a limit:

* `Amount` is a decimal greater than 0 and at most 10,000,000.
* `AnnualRate` is a decimal from 0 to 1.
* `TermMonths` is a whole number from 1 to 600.

The server sets the other four. `Id` is new for each quote. `MonthlyPayment` comes from the standard payment formula, rounded to cents. `Status` is `Open` when the quote is created. `TotalPaid` is `MonthlyPayment` times `TermMonths`, rounded to cents.

Version 1 is the default, and it calls the payment field `MonthlyPayment`. The chapter on versioning covers version 2, which calls the same value `PaymentAmount` in its answers. A client that sends a field the contract doesn't name gets no special treatment, so the field names must match the contract exactly.
