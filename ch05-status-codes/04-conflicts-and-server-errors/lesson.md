# Conflicts and Server Errors

Two codes cover the cases that aren't the caller's direct fault, or aren't a simple rule violation. One is a `409`, for a request that clashes with the state the server holds. The other is a `500`, for a bug on the server's side.

## Accepting a quote

A caller accepts a quote by creating an acceptance for it. The acceptance is a record of its own, under the quote's address:

```text
POST /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7/acceptance
{"RequestId":"a1b2c3"}
```

```text
201 Created
Location: /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7/acceptance
```

After this call, the quote's `Status` changes from `Open` to `Accepted`. Reading the quote shows the change:

```text
GET /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7
```

```json
{
  "Id": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "Amount": 10000,
  "AnnualRate": 0.06,
  "TermMonths": 12,
  "MonthlyPayment": 860.66,
  "Status": "Accepted"
}
```

The caller sends only its `RequestId`. The server stamps the acceptance with its own clock, `AcceptedAt`, and the quote's `Status` follows from that record. A caller can't backdate an acceptance by sending a time of its choosing, and every accept gets the time the server received it.

## 409 Conflict: the request clashes with the current state

Use `409` when the request is valid, and it can't be done because of what the server already holds. Two requests clash in this API:

* Accepting a quote that's already accepted:

```text
POST /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7/acceptance
{"RequestId":"d4e5f6"}
```

```text
409 Conflict
```

```json
{
  "Errors": [
    "The quote has already been accepted."
  ]
}
```

* Changing the terms of a quote that's been accepted. Chapter 4's `PATCH` and `PUT` both answer the same way:

```text
PATCH /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7
{"AnnualRate":0.05}
```

```text
409 Conflict
```

```json
{
  "Errors": [
    "The quote has been accepted, so its terms can't change."
  ]
}
```

The request isn't malformed, and its values are fine. The problem is that the quote's state doesn't allow the change right now. That's why it isn't a `422`. A `422` says the value is wrong, and a `409` says the timing or the state is wrong. A caller that gets a `409` can reread the quote, see its `Status`, and decide what to do.

## 500 Internal Server Error: the server failed

Use `500` when the server hits a bug or a failure it didn't expect, such as an exception from the store. The request may have been perfectly fine:

```text
POST /loan-quotes
{"Amount":10000,"AnnualRate":0.06,"TermMonths":12}
```

```text
500 Internal Server Error
```

```json
{
  "Errors": [
    "An unexpected error occurred."
  ]
}
```

The caller sees a generic message, and the details go to the server's log. The stack trace, the exception's text, and any internal names stay on the server, because a caller can't use them and an attacker can.

A `500` is the one `5xx` code a caller should expect to see, because a `5xx` says the request might be fine and worth trying again. Chapter 12 covers how to retry safely.

> **Common mistake.** Returning `500` for a bad value because the code didn't check for it. A caller who gets a `500` will retry, and the same bad value will fail again, so the caller has been told the wrong thing.

---
