# Read One Quote in Express

This step adds the route that reads one quote. A caller puts the quote's Id in the address, and the host answers with that quote. If no quote has that Id, the host answers 404 Not Found.

The quotes live in `store.js`. It's the store from Chapter 14, copied unchanged, and it starts with 25 quotes. The lessons use the seed quote, with the Id `7c9e6679-7425-40de-944b-e07fc1f90ae7`.

The complete files for this step are in the Complete files lesson after this one.

## Import the store

```javascript
import { findQuote } from "./store.js";
```

* `./store.js` is the file in the same folder as `server.js`.
* `findQuote` looks up one quote by its Id. It returns `null` when no quote has that Id.

## Two helpers

```javascript
function withTotal(quote) {
  return { ...quote, TotalPaid: Math.round(quote.MonthlyPayment * quote.TermMonths * 100) / 100 };
}

function answer(requestId, data) {
  return { RequestId: requestId, Success: true, Errors: [], ...data };
}
```

* `withTotal` adds `TotalPaid`, the monthly payment times the number of months, rounded to the cent. Every answer about a quote has it from now on.
* `answer` builds the envelope. `RequestId`, `Success` and `Errors` come first, then the quote's own fields.
* The `...` spreads an object's properties into a new object. The quote in the store doesn't change.

## The read-one route

```javascript
app.get("/loan-quotes/:quoteId", (req, res) => {
  const quote = findQuote(req.params.quoteId);
  if (quote === null) {
    return rejected(res, 404, null, ["No quote has that Id."]);
  }
  res.json(answer(null, withTotal(quote)));
});
```

* `:quoteId` is the placeholder for the Id in the address. Express gives it to the function as `req.params.quoteId`.
* A quote that isn't there gets 404, with the same envelope as every other error, so callers see one shape.
* A GET has no body, so the answer's `RequestId` is `null`.

## Check it

Send GET `/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7`. You should see `Amount` 10000, `MonthlyPayment` 860.66, `TotalPaid` 10327.92 and `Status` Open.

Then send GET `/loan-quotes/00000000-0000-4000-8000-000000000099`. No quote has that Id, so you should get 404 with the message "No quote has that Id."
