# Read One Quote in Express

This step adds the route that reads one quote. A caller puts the quote's Id in the address, and the host answers with that quote. If no quote has that Id, the host answers 404 Not Found.

The quotes come from `store.js` and `seed-quotes.json`. Both files are the ones you used in Describing the API, so the host starts with the same quotes the documentation described. The seed quote has the Id `7c9e6679-7425-40de-944b-e07fc1f90ae7`, and the lessons use it throughout.

The complete files for this step are in the Complete files lesson after this one.

## Import the store

```javascript
import { findQuote } from "./store.js";
```

* `./store.js` is the file in the same folder as `server.js`.
* `findQuote` looks up one quote by its Id. It returns `null` when no quote has that Id.
* The store keeps the quotes in memory, so a restart puts the seed quotes back.

## Build the answer

```javascript
function answer(requestId, data) {
  const body = {};
  if (requestId !== null) body.RequestId = requestId;
  return { ...body, Success: true, Errors: [], ...data };
}

function view(quote) {
  return { ...quote, TotalPaid: Number((quote.MonthlyPayment * quote.TermMonths).toFixed(2)) };
}
```

* `answer` builds every successful answer. It puts `RequestId` first (when there is one), then `Success` and `Errors`, then the data.
* `view` adds `TotalPaid`, which is the monthly payment times the number of months, rounded to the cent. Every answer about a quote includes it.
* The three dots (`...`) copy one object's properties into another. The quote in the store is never changed.

## Read a RequestId from the address

```javascript
function readQueryRequestId(req, errors) {
  if (!("RequestId" in req.query)) return null;
  const value = req.query.RequestId;
  if (typeof value === "string" && value.trim() !== "") return value;
  errors.push("RequestId must be text that isn't blank.");
  return null;
}
```

* A GET request has no body, so the caller may send a RequestId in the query string, for example `?RequestId=abc`.
* The RequestId is optional. If it is missing, the answer simply leaves it out.
* A blank RequestId is refused, the same way the body check refuses one.

## The read-one route

```javascript
app.get("/loan-quotes/:id", (req, res) => {
  const errors = [];
  const requestId = readQueryRequestId(req, errors);
  if (errors.length > 0) return rejected(res, 400, null, errors);
  const quote = findQuote(req.params.id);
  if (!quote) return rejected(res, 404, requestId, [`No quote has the Id ${req.params.id}.`]);
  res.json(answer(requestId, view(quote)));
});
```

* `:id` is the placeholder for the Id in the address. Express gives it to the function as `req.params.id`.
* The route checks the query RequestId first. If that is wrong, it answers 400 before looking for the quote.
* A quote that is not there gets 404 with the same error shape as every other error.

## Try it

You can start the host in either of two ways:

* Run `node server.js` in a pwsh window in your project folder.
* Click the **Start server** button in the lesson runner.

Then open [http://localhost:5000/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7](http://localhost:5000/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7) in a browser. You should see `Amount` 10000, `MonthlyPayment` 860.66, `TotalPaid` 10327.92, and `Status` Open.

Then open the same address with a different Id at the end. You should get 404 with the message "No quote has the Id" followed by that Id.

## Check it automatically

You can run the tests in either of two ways, with the host running:

* Run `node --test tests/test.js` in a second pwsh window in your project folder.
* Click the **Test** button in the lesson runner.
