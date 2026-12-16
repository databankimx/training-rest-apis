# Nesting and When to Stop

A payment schedule is the list of payments for one quote, month by month. Without the quote, there's no schedule to show, so the schedule belongs under the quote in the URL:

```text
GET /loan-quotes/{id}/payment-schedule
```

That's one level of nesting. The schedule's address starts with the quote's address, so a caller who knows the quote can find the schedule without a separate lookup.

The route declarations look like this in each language. The URL is the design. The body is left out, and Chapter 7 covers how the store finds the quote.

~~~examples readonly
Each framework declares the nested route with the same URL pattern.

```csharp
[HttpGet("loan-quotes/{id}/payment-schedule")]
public IActionResult GetPaymentSchedule(string id)
{
    throw new NotImplementedException("Chapter 7 fills this in.");
}
```

```python
@app.get("/loan-quotes/{quote_id}/payment-schedule")
def get_payment_schedule(quote_id: str):
    raise NotImplementedError("Chapter 7 fills this in.")
```

```javascript
app.get("/loan-quotes/:quoteId/payment-schedule", (req, res) => {
  throw new Error("Chapter 7 fills this in.");
});
```
~~~

## What the schedule looks like

For the quote from the first step of this chapter (10000 at 6 percent for 12 months), the schedule has 12 rows. Each row holds the month, the payment, the interest and principal parts of that payment, and the balance left after it. The answer uses the same envelope, with the rows under a `Schedule` key. Rows 3 to 11 are left out to keep the example short:

```text
GET /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7/payment-schedule
```

```json
{
  "RequestId": null,
  "Success": true,
  "Errors": [],
  "Schedule": [
    {"Month": 1, "Payment": 860.66, "Interest": 50.00, "Principal": 810.66, "Balance": 9189.34},
    {"Month": 2, "Payment": 860.66, "Interest": 45.95, "Principal": 814.71, "Balance": 8374.63},
    ...
    {"Month": 12, "Payment": 860.70, "Interest": 4.28, "Principal": 856.42, "Balance": 0.00}
  ]
}
```

Most payments are 860.66, the same figure as the quote. The last one is 860.70. Each month's interest is rounded to the cent, and those rounding differences add up over 12 months. The last payment absorbs the difference, so the balance ends at exactly 0.00 instead of a few cents off.

> **Aside: the schedule isn't stored.** The schedule can be worked out from the quote at any time, so the server doesn't need to keep it as a separate record. The quote's terms are the only stored input. The schedule is calculated when someone asks for it.

## When to nest, and when to stop

Nest one level when the child only exists inside its parent. A payment schedule can't exist without a quote, so one level is correct.

Stop nesting when either of these is true:

* **The child has a life of its own.** A loan officer who appears on many quotes gets a top-level address, such as `/loan-officers/{id}`, and each quote can link to that officer. Nesting the officer under each quote would give the same officer a different address on every quote, which makes the officer harder to find.
* **The path reaches three levels.** A URL like `/customers/{id}/loan-quotes/{id}/payment-schedule` is hard to read and harder to remember. The quote's own URL is already enough to reach the schedule, so the customer level usually isn't needed.

---
