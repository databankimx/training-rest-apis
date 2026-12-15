# Client Errors

A `4xx` code says the caller sent something wrong. Three codes cover most cases in the quote API, and each one points to a different problem.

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
