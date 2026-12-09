# Summary: Two Designs

This summary lists both designs. It has no explanations, so use the earlier steps for the reasons.

## Resource design

* `POST /loan-quotes` takes the request base and the loan terms. Returns `201 Created`, a `Location` header, and the quote.
* `GET /loan-quotes/{id}` returns the quote. No `RequestId`.
* A quote has `Id` (GUID), `Amount`, `AnnualRate`, `TermMonths`, and `MonthlyPayment`.
* Quotes are kept in memory.

## Action design

* `POST /calculate-payment` takes the request base and the loan terms. Returns `200 OK` and the response base with `MonthlyPayment`.
* Nothing is stored.

## Both designs

* The same loan terms give the same `MonthlyPayment`.
