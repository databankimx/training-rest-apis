# Conflicts and Server Errors

Some requests are well formed and make sense, but the quote's current state doesn't allow them. The code for that is `409 Conflict`. A server failure gets `500 Internal Server Error`.

## Accepting a quote

A caller accepts a quote with a `POST` to its `acceptance` address. The quote is open at first, so the first accept works. The quote's `Status` becomes `Accepted`, and the answer is the quote with `200 OK`:

```text
POST /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7/acceptance
{"RequestId":"123ABC"}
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
  "Status": "Accepted"
}
```

The answer is `200` and not `201`, because no new record is made. The quote changes state, and the answer returns the quote in its new state.

## 409 Conflict: the request clashes with the current state

Accepting the same quote again is valid in form, but the quote is already accepted. The server answers `409`:

```text
POST /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7/acceptance
{"RequestId":"123ABC"}
```

```text
409 Conflict
```

```json
{
  "RequestId": "123ABC",
  "Success": false,
  "Errors": [
    "This quote is already accepted."
  ]
}
```

A change to an accepted quote gets the same code. The `PUT` below sends valid terms, but an accepted quote's terms can't change:

```text
PUT /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7
{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":24}
```

```text
409 Conflict
```

```json
{
  "RequestId": "123ABC",
  "Success": false,
  "Errors": [
    "An accepted quote's terms can't change."
  ]
}
```

The server keeps the quote as it was. Its `TermMonths` is still 12, and its `Status` is still `Accepted`.

> **Aside: 400 or 409.** A `400` means the request itself is wrong, and it would fail on any quote. A `409` means the request is fine, and the quote's state is what blocks it. Sending the same request after the state changes might succeed, although for an accepted quote it won't.

A quote that's accepted can still be deleted. The specification allows it, so the `DELETE` answers `204 No Content`, as it does for an open quote.

## 500 Internal Server Error: the server failed

A `500` means the server hit an error it didn't expect. The request may have been fine, and the failure is on the server's side. A caller that gets a `500` can send the same request again later.

```text
POST /loan-quotes
{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":12}
```

```text
500 Internal Server Error
```

```json
{
  "RequestId": "123ABC",
  "Success": false,
  "Errors": [
    "The server could not finish the request."
  ]
}
```

The message is generic on purpose. The stack trace, the exception, and the details go to the server's log, where the people running the service can read them. A caller doesn't need them, and a stack trace in a response shows an attacker how the server is built.

> **Common mistake.** Returning a `500` for a bad request because the code didn't check the input. A `500` means a bug in the server. Bad input gets a `400`.
