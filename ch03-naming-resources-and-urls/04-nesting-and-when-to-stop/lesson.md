# Nesting and When to Stop

A payment schedule is the list of payments for one quote, month by month. Without the quote, there's no schedule to show, so the schedule belongs under the quote in the URL:

```text
GET /loan-quotes/{id}/schedule
```

That's one level of nesting. The schedule's address starts with the quote's address, so a caller who knows the quote can find the schedule without a separate lookup.

The route declarations look like this in each language. The URL is the design. A later lesson fills in the body.

~~~examples readonly
Each framework declares the nested route with the same URL pattern.

```csharp
[HttpGet("loan-quotes/{id}/schedule")]
public IActionResult GetSchedule(string id)
{
    throw new NotImplementedException("A later lesson fills this in.");
}
```

```python
@app.get("/loan-quotes/{quote_id}/schedule")
def get_schedule(quote_id: str):
    raise NotImplementedError("A later lesson fills this in.")
```

```javascript
app.get("/loan-quotes/:quoteId/schedule", (req, res) => {
  throw new Error("A later lesson fills this in.");
});
```
~~~

## What the schedule looks like

Take the quote from Nouns, Not Actions: 10000 at 6 percent for 12 months. The schedule has 12 rows. Each row holds the payment number, the payment, the interest and principal parts of that payment, and the balance left after it. The rows sit under a `Payments` key. Rows 4 to 10 are left out to keep the example short:

```text
GET /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7/schedule
```

```json
{
  "Success": true,
  "Errors": [],
  "Payments": [
    {"PaymentNumber": 1, "Payment": 860.66, "Interest": 50.00, "Principal": 810.66, "RemainingBalance": 9189.34},
    {"PaymentNumber": 2, "Payment": 860.66, "Interest": 45.95, "Principal": 814.71, "RemainingBalance": 8374.63},
    {"PaymentNumber": 3, "Payment": 860.66, "Interest": 41.87, "Principal": 818.79, "RemainingBalance": 7555.84},
    ...
    {"PaymentNumber": 11, "Payment": 860.66, "Interest": 8.54, "Principal": 852.12, "RemainingBalance": 856.42},
    {"PaymentNumber": 12, "Payment": 860.70, "Interest": 4.28, "Principal": 856.42, "RemainingBalance": 0.00}
  ]
}
```

Most payments are 860.66, the same figure as the quote. The last one is 860.70. Each month's interest is rounded to the cent, so the balance drifts a few cents from the exact figure over 12 months. The last payment takes the remaining balance plus its interest, so the balance ends at exactly 0.00.

> **Aside: the schedule isn't stored.** The schedule can be worked out from the quote at any time, so the server doesn't need to keep it as a separate record. The quote's terms are the only stored input. The schedule is calculated when someone asks for it.

## When to nest, and when to stop

Nest one level when the child only exists inside its parent. A payment schedule can't exist without a quote, so one level is correct.

Stop nesting when either of these is true:

* **The child has a life of its own.** A loan officer who appears on many quotes gets a top-level address, such as `/loan-officers/{id}`, and each quote can link to that officer. Nesting the officer under each quote would give the same officer a different address on every quote, which makes the officer harder to find.
* **The path reaches three levels.** A URL like `/customers/{id}/loan-quotes/{id}/schedule` is hard to read and harder to remember. The quote's own URL is already enough to reach the schedule, so the customer level usually isn't needed.

> **Aside: security.** In a real implementation, the server would need a way to check the customer or the loan officer before it answers. Otherwise a caller could change an identifier in the URL and read someone else's information. This tutorial leaves those checks out to keep the examples simple. Any real API that exposes this kind of data has to check who is asking, and whether they are allowed to see it.
