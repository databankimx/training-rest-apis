# The Same Loan, Two Designs

~~~paths
@all
You now have two routes for the same loan. `POST /calculate-payment` is an action. `POST /loan-quotes` from Chapter 7 creates a quote. Both take the same terms, and both give `860.66` for `10000` at `0.06` over `12` months. The difference is what the server keeps.

The action keeps nothing. The quote keeps an Id, a Status, and a place the customer can come back to.

The complete files for this step are in the Complete files lesson after this one. The check at the end sends the same terms to both routes and compares the answers.

@csharp
Both routes call the same library function, so the numbers match:

```csharp
decimal payment = Payment.MonthlyPaymentFor(loan.Amount, loan.AnnualRate, loan.TermMonths);
```

* The action in `CalculatorController` and the quote in `QuotesController` both reach this line.
* That's why the two designs can't disagree about the money. They only disagree about storage.

@python
Both routes call `monthly_payment`:

```python
payment = monthly_payment(body["Amount"], body["AnnualRate"], body["TermMonths"])
```

* The action answers with the payment and stops there.
* The quote route calls the same function, then stores the result with the quote.

@javascript
Both routes call `monthlyPayment`:

```javascript
const payment = monthlyPayment(body.Amount, body.AnnualRate, body.TermMonths);
```

* The action answers with the payment and stops there.
* The quote route calls the same function, then stores the result with the quote.

Send `POST /calculate-payment` and then `POST /loan-quotes` with the same terms. Both answers show `860.66`. Then send `GET /loan-quotes`. Only the quote appears in the list, because only the quote was kept.
~~~
