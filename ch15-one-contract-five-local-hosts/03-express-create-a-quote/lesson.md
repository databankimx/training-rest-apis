# Create a Quote in Express

This step adds the create route. A caller sends the loan terms in a JSON body, and the host creates a quote and answers 201 Created. The answer tells the caller where the new quote lives. Bad bodies get their own answers in the next step.

The complete files for this step are in the Complete files lesson after this one.

## The route

```javascript
app.post("/loan-quotes", (req, res) => {
  // ...the body is read and the quote is made here.
});
```

* `app.post` answers POST requests to `/loan-quotes`. A POST sends a body, so the route reads one.

## Create and answer

```javascript
const body = JSON.parse(req.body);
const requestId = body.RequestId;
const payment = Number(monthlyPayment(body.Amount, body.AnnualRate, body.TermMonths).toString());
const quote = addQuote(body.Amount, body.AnnualRate, body.TermMonths, payment);
res.status(201).set("Location", `/loan-quotes/${quote.Id}`).json(answer(requestId, withTotal(quote)));
```

* `JSON.parse` turns the body text into an object, so `body.Amount` and the other terms can be read.
* `monthlyPayment` works out the payment, and `addQuote` stores the new quote with a new Id.
* `201` means a new resource was created. The `Location` header gives the address of the new quote.
* The answer echoes the `RequestId` from the body, so the caller can match it to the request.

## Check it

Send POST `/loan-quotes` with the body in the request. You should get 201, a `Location` header and a `MonthlyPayment` of 860.66.
