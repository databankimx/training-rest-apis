# PUT and PATCH

Both `PUT` and `PATCH` change a quote that already exists. They differ in how much of the quote the caller sends. `PUT` replaces the whole quote, and `PATCH` changes only the fields it's given.

## PUT replaces the whole quote

A `PUT` must carry every field the quote holds that the caller sets. Here's a `PUT` that changes the term from 12 months to 24, and sends all three terms:

```text
PUT /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7
{"Amount":10000,"AnnualRate":0.06,"TermMonths":24}
```

The answer is `200 OK`, and the stored record now holds these values:

| Field | Value |
|---|---|
| `Amount` | 10000 |
| `AnnualRate` | 0.06 |
| `TermMonths` | 24 |
| `MonthlyPayment` | 443.21 |

The payment is worked out again from the new terms, as Chapter 3 described.

Now send a `PUT` with only the term:

```text
PUT /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7
{"TermMonths":24}
```

The answer is `400 Bad Request`, with the missing fields listed:

```json
{
  "Errors": [
    "Amount is required.",
    "AnnualRate is required."
  ]
}
```

The record stays as it was. A `PUT` treats a missing field as a mistake, not as "keep the old value", because the whole point of `PUT` is that the body describes the complete quote. Chapter 5 covers the `400` status code.

## PATCH changes only what it's given

A `PATCH` names the fields to change and leaves the rest alone. Here's a `PATCH` that changes only the rate:

```text
PATCH /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7
{"AnnualRate":0.05}
```

The answer is `200 OK`, and the stored record holds these values:

| Field | Value |
|---|---|
| `Amount` | 10000 |
| `AnnualRate` | 0.05 |
| `TermMonths` | 12 |
| `MonthlyPayment` | 856.07 |

The amount and the term weren't in the request, so they didn't change. The payment was worked out again from the new rate.

Sending the same `PATCH` again leaves the record the same. The rate is set to 0.05, and it's 0.05 already. That's why this patch is idempotent.

Now compare a patch that adds to a field instead of setting it. Suppose a `PATCH` says "add 12 months to the term", and the caller sends it twice:

| Call | `TermMonths` before | `TermMonths` after |
|---|---|---|
| First `PATCH` | 12 | 24 |
| Second `PATCH` | 24 | 36 |

The second call changes the record again, so this patch isn't idempotent. That's why `PATCH` is "not guaranteed". Whether a patch is idempotent depends on what the patch says to do.

> **Common mistake.** Using `PUT` for a one-field change looks harmless, until the caller leaves out a field and the call fails. Use `PATCH` when the caller sends only the changes, and `PUT` when the caller sends the whole quote.

## The route declarations

The URL is the same for both methods. Only the method changes:

~~~examples readonly
The same URL can carry several methods, one route for each.

```csharp
[HttpPut("loan-quotes/{id}")]
public IActionResult ReplaceQuote(string id)
{
    throw new NotImplementedException("Chapter 7 fills this in.");
}

[HttpPatch("loan-quotes/{id}")]
public IActionResult ChangeQuote(string id)
{
    throw new NotImplementedException("Chapter 7 fills this in.");
}
```

```python
@app.put("/loan-quotes/{quote_id}")
def replace_quote(quote_id: str):
    raise NotImplementedError("Chapter 7 fills this in.")

@app.patch("/loan-quotes/{quote_id}")
def change_quote(quote_id: str):
    raise NotImplementedError("Chapter 7 fills this in.")
```

```javascript
app.put("/loan-quotes/:quoteId", (req, res) => {
  throw new Error("Chapter 7 fills this in.");
});

app.patch("/loan-quotes/:quoteId", (req, res) => {
  throw new Error("Chapter 7 fills this in.");
});
```
~~~

---
