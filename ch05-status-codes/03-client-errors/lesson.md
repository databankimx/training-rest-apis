# Client Errors

A `4xx` code says the caller sent something wrong. Three codes cover most cases in the quote API, and each one points to a different problem.

## Calling the helper

The helper from the first lesson sets the code for every client error. Each action only has to say which error it found, so its call always has the same three arguments:

* **The status.** The number: `400`, `404`, or `422`.
* **The request ID.** The `RequestId` from the request, or `null` when there isn't one. Including it lets the caller match the error to the request that caused it.
* **The errors.** A list of messages, one for each problem. The list is never `null`, so a caller never has to check for one.

In C#, the helper is `Rejected(int status, string? requestId, List<string> errors)`. In Python it's `rejected(status, request_id, errors)`. In JavaScript it's `rejected(res, status, requestId, errors)`, which takes the response first, because the helper has to send it.

The samples below check an amount, and they call the helper for each problem they find. A `404` is the same call with `404` as the status, so the samples don't repeat it.

~~~examples readonly
Each action checks its input, then calls the helper with the status for the problem it found.

```csharp
[HttpPost("loan-quotes/check")]
public IActionResult CheckAmount(string requestId, JsonElement body)
{
    if (!body.TryGetProperty("Amount", out var amount) || amount.ValueKind != JsonValueKind.Number)
    {
        // 400 Bad Request: the request's shape is wrong.
        return Rejected(400, requestId, new List<string> { "Amount must be a number." });
    }
    if (amount.GetDecimal() <= 0)
    {
        // 422 Unprocessable Content: the value breaks a rule.
        return Rejected(422, requestId, new List<string> { "Amount must be greater than 0." });
    }
    return StatusCode(200, body);
}
```

```python
@app.post("/loan-quotes/check")
def check_amount(body: dict):
    request_id = body.get("RequestId")
    amount = body.get("Amount")
    if not isinstance(amount, (int, float)):
        # 400 Bad Request: the request's shape is wrong.
        return rejected(400, request_id, ["Amount must be a number."])
    if amount <= 0:
        # 422 Unprocessable Content: the value breaks a rule.
        return rejected(422, request_id, ["Amount must be greater than 0."])
    return JSONResponse(body, status_code=200)
```

```javascript
app.post("/loan-quotes/check", (req, res) => {
  // The reference server reads the body as text, so it's parsed here first.
  const body = JSON.parse(req.body);
  const requestId = body.RequestId ?? null;
  if (typeof body.Amount !== "number") {
    // 400 Bad Request: the request's shape is wrong.
    rejected(res, 400, requestId, ["Amount must be a number."]);
    return;
  }
  if (body.Amount <= 0) {
    // 422 Unprocessable Content: the value breaks a rule.
    rejected(res, 422, requestId, ["Amount must be greater than 0."]);
    return;
  }
  res.status(200).json(body);
});
```
~~~

## 400 Bad Request: the request can't be read

Use `400` when the request is malformed. It might not be valid JSON, a field might be missing, or a field might have the wrong type. The caller has to fix the request's shape before the server can look at its values:

```text
POST /loan-quotes
{"Amount":"ten thousand","AnnualRate":0.06,"TermMonths":12}
```

```text
400 Bad Request
```

```json
{
  "Errors": [
    "Amount must be a number."
  ]
}
```

The server read the body, but `Amount` isn't a number. Sending the same request again won't help, so the caller has to change it.

## 422 Unprocessable Content: the request reads fine, but a value breaks a rule

Use `422` when the body has the right shape, and a value is outside what the API allows. The number is a number, but it's wrong for a loan:

```text
POST /loan-quotes
{"Amount":-5,"AnnualRate":0.06,"TermMonths":12}
```

```text
422 Unprocessable Content
```

```json
{
  "Errors": [
    "Amount must be greater than 0."
  ]
}
```

The difference between `400` and `422` is useful to a caller. A `400` means the request's shape is wrong, which is usually a bug in the caller's code. A `422` means the shape is fine and the values need changing, which a person might be able to fix in a form.

## 404 Not Found: nothing lives at this address

Use `404` when the address has no record behind it. The request is well formed, but the identifier doesn't match a quote:

```text
GET /loan-quotes/does-not-exist
```

```text
404 Not Found
```

A `404` is also the answer to a repeated `DELETE`, as Chapter 4 showed. The record isn't there, so there's nothing to find.

> **Aside: 400 or 422.** The line can be hard to draw. Ask one question: is the problem the type of a value, or the rule it breaks? A wrong type is a `400`. The right type that breaks a rule is a `422`.

> **Common mistake.** Using `400` for every failure. A caller can't tell a type error from a rule violation, so it has to read the text of the error to decide what to do.

---
