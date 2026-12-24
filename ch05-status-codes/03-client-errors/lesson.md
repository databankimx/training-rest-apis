# Client Errors

A `4xx` code says the caller sent something wrong. Two codes cover most cases in the quote API, and each one points to a different problem.

## 400 Bad Request: the request can't be used

Use `400` for every problem with a loan request. That includes a body that isn't valid JSON, a field that's missing or has the wrong type, and a term outside its limits. The `Errors` list says which problem was found:

```text
POST /loan-quotes
{"RequestId":"123ABC","Amount":"ten thousand","AnnualRate":0.06,"TermMonths":12}
```

```text
400 Bad Request
```

```json
{
  "RequestId": "123ABC",
  "Success": false,
  "Errors": [
    "Amount must be a number."
  ]
}
```

A term outside its limits gets the same code. Here the amount is negative:

```text
POST /loan-quotes
{"RequestId":"123ABC","Amount":-5,"AnnualRate":0.06,"TermMonths":12}
```

```text
400 Bad Request
```

```json
{
  "RequestId": "123ABC",
  "Success": false,
  "Errors": [
    "Amount must be greater than 0."
  ]
}
```

Sending either request again unchanged won't help, so the caller has to change it.

> **Aside: why one code for both problems.** Some APIs use `422 Unprocessable Entity` for a body with the right shape and a value that breaks a rule. The quote API doesn't use it. Every problem with a loan request answers `400`, and the messages in `Errors` say which field broke which rule.

## 404 Not Found: nothing lives at this address

Use `404` when the address has no record behind it. The request is well formed, but the identifier doesn't match a quote:

```text
GET /loan-quotes/does-not-exist
```

```text
404 Not Found
```

```json
{
  "Success": false,
  "Errors": [
    "No quote has that Id."
  ]
}
```

A repeated `DELETE` also answers `404`, because the quote was removed by the first call, and there is nothing left to find.

> **Common mistake.** Using `400` for a missing quote. The request is well formed, so the caller didn't send anything wrong. The address is the problem, and `404` says so.

The `415 Unsupported Media Type` code for a wrong `Content-Type` is covered in the lesson The Content-Type Check, which is in the HTTP chapter.
