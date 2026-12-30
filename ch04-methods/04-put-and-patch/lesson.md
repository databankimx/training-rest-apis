# PUT and PATCH

Both `PUT` and `PATCH` change a quote that already exists. They differ in how much of the quote the caller sends. This tutorial's API uses `PUT`, which replaces the whole quote. `PATCH` is the other common choice, and it changes only the fields it's given. This lesson covers both, so you can see why the API is designed the way it is.

## PUT replaces the whole quote

The specification gives `PUT` a request base and all three loan terms. A `PUT` must carry every term, because the body describes the complete quote. Here's a `PUT` that changes the term from 12 months to 24:

```text
PUT /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7
{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":24}
```

The answer is `200 OK`, with the updated quote, and the stored record now holds these values:

| Field | Value |
|---|---|
| `Amount` | 10000 |
| `AnnualRate` | 0.06 |
| `TermMonths` | 24 |
| `MonthlyPayment` | 443.21 |

The payment is worked out again from the new terms, as What the Server Keeps described.

Now send a `PUT` with only the term:

```text
PUT /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7
{"RequestId":"123ABC","TermMonths":24}
```

The answer is `400 Bad Request`, with the missing terms listed:

```json
{
  "RequestId": "123ABC",
  "Success": false,
  "Errors": [
    "Amount is required.",
    "AnnualRate is required."
  ]
}
```

The record stays as it was. A `PUT` treats a missing term as a mistake, not as "keep the old value", because the body is meant to describe the complete quote. Status codes get a closer look later in this tutorial.

Repeating the same `PUT` leaves the record the same, because the body sets every term to the same value each time. That's why `PUT` is idempotent.

## PATCH, as an alternative

`PATCH` names the fields to change, and it leaves the rest alone. This tutorial doesn't use it, because the specification asks for `PUT`. A real API could choose `PATCH` instead, so here's what that would look like:

```text
PATCH /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7
{"RequestId":"123ABC","AnnualRate":0.05}
```

The answer is `200 OK`, and the stored record holds these values:

| Field | Value |
|---|---|
| `Amount` | 10000 |
| `AnnualRate` | 0.05 |
| `TermMonths` | 12 |
| `MonthlyPayment` | 856.07 |

The amount and the term weren't in the request, so they didn't change. The payment was worked out again from the new rate.

Sending the same `PATCH` again leaves the record the same. The rate is set to 0.05, and it's 0.05 already. A patch that sets values is idempotent for that reason.

A `PATCH` can also add to a field instead of setting it. Suppose a patch said "add 12 months to the term", and the caller sent it twice:

| Call | `TermMonths` before | `TermMonths` after |
|---|---|---|
| First call | 12 | 24 |
| Second call | 24 | 36 |

The second call changes the record again, so this patch isn't idempotent. Whether a patch is idempotent depends on what the patch says to do.

> **Common mistake.** Using `PUT` for a one-field change means the caller has to send every term, and a missing one fails. A real API that wants one-field changes can use `PATCH`, but then it has to say clearly what each `PATCH` does, so a repeated call doesn't surprise anyone.

## The route declaration

The `PUT` route uses the same URL as the read, delete, and create routes for one quote, with the `PUT` method:

~~~examples readonly
The replace route uses the same URL as the read route, with the PUT method.

```csharp
[HttpPut("loan-quotes/{id}")]
public IActionResult ReplaceQuote(string id)
{
    throw new NotImplementedException("A later lesson fills this in.");
}
```

```python
@app.put("/loan-quotes/{quote_id}")
def replace_quote(quote_id: str):
    raise NotImplementedError("A later lesson fills this in.")
```

```javascript
app.put("/loan-quotes/:quoteId", (req, res) => {
  throw new Error("A later lesson fills this in.");
});
```
~~~
