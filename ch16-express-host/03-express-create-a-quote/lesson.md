# Create a Quote in Express

This step adds the route that creates a quote. A caller sends the loan terms in a JSON body, and the host calculates the payment, stores the quote, and answers 201 Created. The answer includes a `Location` header that gives the address of the new quote.

This step trusts the body. A bad body is not yet refused with a clear answer. That comes in the next step, so you can see the happy path before the checks are added.

The complete files for this step are in the Complete files lesson after this one. The loan library is the one you copied in Copy the Shared Library, so the imports point at a folder called `loancalculator` next to `server.js`.

## Import the calculator and the store

```javascript
import { monthlyPayment } from "./loancalculator/payment.js";
import { addQuote, findQuote } from "./store.js";
```

* `monthlyPayment` works out the payment for a loan. It returns a Decimal, which is a number type that avoids rounding errors.
* `addQuote` puts a new quote into the store and returns it, with its new Id and status.

## The create route

```javascript
app.post("/loan-quotes", (req, res) => {
  const body = readBody(req, res);
  if (body === null) return;
  const payment = monthlyPayment(body.Amount, body.AnnualRate, body.TermMonths);
  const quote = addQuote(body.Amount, body.AnnualRate, body.TermMonths, Number(payment.toString()));
  res.status(201).set("Location", `/loan-quotes/${quote.Id}`).json(answer(body.RequestId ?? null, view(quote)));
});
```

* `readBody` reads the JSON body, the same helper from the first step.
* `monthlyPayment` calculates the payment. `payment.toString()` turns the Decimal into text, and `Number` turns that text into a normal number, so the answer holds `860.66` and not a long decimal.
* `addQuote` saves the quote. The store fills in the Id and sets the status to Open.
* `res.status(201)` sets the status to 201 Created. `set("Location", ...)` adds the address of the new quote to the headers.
* `answer` builds the same envelope that the read-one route uses, so the caller sees one shape everywhere.

## Why the Location header matters

A caller that creates a quote needs to know where to find it. The `Location` header gives that address, so the caller does not have to build it. It is part of the contract, so every host sends it.

## Try it

You can start the host in either of two ways:

* Run `node server.js` in a pwsh window in your project folder.
* Click the **Start server** button in the lesson runner.

Then send a POST to `/loan-quotes` with this body, using a tool such as the Swagger page or a small test script:

```json
{ "RequestId": "step-3", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12 }
```

The answer should have the status 201, a `Location` header that starts with `/loan-quotes/`, and `MonthlyPayment` 860.66.

## Check it automatically

You can run the tests in either of two ways, with the host running:

* Run `node --test tests/test.js` in a second pwsh window in your project folder.
* Click the **Test** button in the lesson runner.
