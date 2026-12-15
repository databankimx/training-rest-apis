# A 200 With an Error Is Wrong

Some APIs answer every request with `200 OK`, and put the outcome in the body. The body might say `"Success": false`, or carry an `Errors` list. It can look tidy, and it's wrong.

Here's a request that fails, answered with `200 OK`:

```text
POST /loan-quotes
{"Amount":-5,"AnnualRate":0.06,"TermMonths":12}
```

```text
200 OK
```

```json
{
  "Success": false,
  "Errors": [
    "Amount must be greater than 0."
  ]
}
```

Now compare it with the honest answer, a `422` with the same body:

```text
422 Unprocessable Content
```

```json
{
  "Success": false,
  "Errors": [
    "Amount must be greater than 0."
  ]
}
```

The body is the same in both, and the status code is what changes. Here's what each caller does with each answer.

| Caller | With `200 OK` and an error in the body | With `422` and the same body |
|---|---|---|
| A script that checks the status first | Treats the call as a success, and reads the wrong field | Stops at the status, and reads the errors |
| A cache | May store the failure and serve it again | Doesn't store an error by default |
| A monitoring tool | Counts the failure as a success, so no alert fires | Counts it as a client error, and the rate shows up |
| A retry library | Doesn't retry, because nothing looks failed | Knows a `422` won't change on retry, and stops |

The `200` hides the failure from every tool that reads the status before the body. Those tools are most of what runs an API in production.

> **Aside: the body is still useful.** A `422` with a body is the right design. The status code tells the caller what kind of failure it was, and the body tells it which field to fix. Use both.

> **Common mistake.** Writing `Success` as a field in the body, and then returning `200` for every answer because "the body has the real result". The body is for the details. The status code is for the outcome.

---
