# One Error Shape

Every error in this API has the same shape: the three base fields, with `Success` set to `false` and the messages in `Errors`. The status code says what kind of error it is, and the messages say what went wrong. A caller that handles one error can handle them all.

Here are three errors from earlier chapters, in full. Each one has the same three base fields, and only the status and the messages change.

A malformed value, which is a `400`:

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

A value that breaks a rule, which is a `422`:

```text
POST /loan-quotes
{"RequestId":"123ABC","Amount":-5,"AnnualRate":0.06,"TermMonths":12}
```

```text
422 Unprocessable Entity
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

An address with nothing behind it, which is a `404`:

```text
GET /loan-quotes/does-not-exist
```

```text
404 Not Found
```

```json
{
  "RequestId": null,
  "Success": false,
  "Errors": [
    "No quote has that Id."
  ]
}
```

The `RequestId` is `null` in the last one, because a `GET` has no body and the server has no request ID to repeat. A caller that sends a `RequestId` in the URL would see it here, but this tutorial's reads don't use one.

## Several problems in one answer

When a request has more than one problem, the answer lists all of them, so the caller can fix everything at once. Here's a create request with a bad amount and a bad term:

```text
POST /loan-quotes
{"RequestId":"123ABC","Amount":-5,"AnnualRate":0.06,"TermMonths":0}
```

```text
422 Unprocessable Entity
```

```json
{
  "RequestId": "123ABC",
  "Success": false,
  "Errors": [
    "Amount must be greater than 0.",
    "TermMonths must be between 1 and 600."
  ]
}
```

A caller that fixes only the first message and sends the request again would get the second one back. Listing every problem at once saves a round trip for each one.

> **Common mistake.** Returning only the first problem the server finds. It's simpler to write, and every fix costs the caller another request.

---
