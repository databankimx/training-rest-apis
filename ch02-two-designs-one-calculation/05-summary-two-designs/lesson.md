# Summary: Two Designs

This summary lists both designs. It has no explanations, so use the earlier steps for the reasons.

## Resource design

* `POST /loan-quotes` takes the request base and the loan terms. Returns `201 Created`, a `Location` header, and the quote.
* `GET /loan-quotes/{id}` returns the quote. No `RequestId`.
* `PUT /loan-quotes/{id}` takes the request base and the loan terms. Returns `200 OK` and the updated quote.
* A quote has `Id` (GUID), `Amount`, `AnnualRate`, `TermMonths`, and `MonthlyPayment`.
* Quotes are kept in memory.

## Action design

* `POST /calculate-payment` takes the request base and the loan terms. Returns `200 OK` and the response base with `MonthlyPayment`.
* Nothing is stored.

## Both designs

* The same loan terms give the same `MonthlyPayment`.

## Check yourself

```quiz
Which call returns an Id?
○ POST /calculate-payment.
→ The action design stores nothing, so there is no Id to return.
◉ POST /loan-quotes.
→ Right. Creating a quote returns the new quote, with its GUID Id.
○ GET /ping.
→ Ping returns a timestamp and the API name, not a quote.
○ POST /test.
→ Test echoes the request, and it does not create anything.
```

```quiz
Which design stores nothing?
○ The resource design.
→ The resource design keeps quotes in memory.
◉ The action design.
→ Right. It works out the payment and forgets the request.
○ Both designs.
→ Only the resource design stores anything.
○ Neither design.
→ The resource design keeps its quotes in memory.
```

```quiz
Given the same loan terms, what should the two designs return?
○ Different payments, because the designs differ.
→ The designs differ in shape, not in arithmetic.
○ A higher payment from the resource design.
→ Neither design adds a charge to the payment.
○ No payment, because the action design stores nothing.
→ The action design still returns the payment.
◉ The same MonthlyPayment.
→ Right. The payment a quote holds is the payment an action returns, for the same terms.
```
