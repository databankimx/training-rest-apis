# The Response Shape

Every answer from this API has three fields before anything else. They make up the response base:

* `RequestId` repeats the identifier the caller sent, so the answer can be matched to the request.
* `Success` is `true` when the request worked, and `false` when it didn't.
* `Errors` is a list of messages. It's empty when there are no errors.

The fields come first, and the answer's own data follows them. A quote's answer holds the base fields, then the quote:

```text
GET /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7
```

```text
200 OK
```

```json
{
  "RequestId": "123ABC",
  "Success": true,
  "Errors": [],
  "Id": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "Amount": 10000,
  "AnnualRate": 0.06,
  "TermMonths": 12,
  "MonthlyPayment": 860.66,
  "Status": "Open"
}
```

A failed request has the same three fields, with `Success` set to `false` and the messages in `Errors`:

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

## Why Errors is always a list

`Errors` is a list even when there's only one error, and it's an empty list, not `null`, when there are none. A caller can loop over it without checking first, and that's the reason for the rule. A `null` would mean every caller has to write a check before the loop, and some of them will forget.

> **Aside: Success repeats the status code.** The status code already says whether the request worked, so `Success` can look redundant. It stays in the envelope because some callers read only the body, such as a script that parses the JSON before it looks at the status. The status code is still the first thing to check.

## Where the base fields come from

The specification defined the response base, and the reference servers build every answer from it. The helper from the lesson One Shared Error Response fills in `RequestId`, `Success`, and `Errors` for each error, and the success answers add the data after them. The shape is the same in all three languages, even though the way each language writes it differs.

---
