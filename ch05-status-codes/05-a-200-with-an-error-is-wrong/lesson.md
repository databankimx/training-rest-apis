# A 200 With an Error Is Wrong

Some APIs answer `200 OK` for every request, and they put the outcome in the body. The body says `"Success": false` and lists the errors. It looks organized, but it breaks the contract the status code makes.

Here is a request with a negative amount, answered the wrong way:

```text
POST /loan-quotes
{"RequestId":"123ABC","Amount":-5,"AnnualRate":0.06,"TermMonths":12}
```

```text
200 OK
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

A caller that reads the status first sees success. Scripts that stop on a failed request don't stop. A cache can store the answer and serve it again. A monitor counts the request as healthy. Client libraries that raise an error for a `4xx` or `5xx` status, such as `Invoke-RestMethod`, return the error body as if it were a result.

The specification avoids this by making the body agree with the status. The rule is in the chapter Status Codes: `2xx` means `Success` is `true`, and `4xx` or `5xx` means it's `false`. The correct answer is the `400` from the lesson Client Errors.

> **Common mistake.** Keeping the `Success` field and sending every answer as `200`, on the theory that the body is what matters. Tools read the status first, so the body never gets read by them.

The `Success` field still has a job. It makes the body easy to read on its own, and it gives a caller a second check. The status code is the first check, and the field confirms it.
