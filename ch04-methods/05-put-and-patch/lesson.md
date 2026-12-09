# PUT and PATCH

The calculator uses `PUT` to change a quote's terms. It doesn't use `PATCH`. This step explains both, because you'll meet both in other APIs.

* `PUT` replaces the whole resource with the body you send. If the body leaves out a field, that field is gone. Sending the same `PUT` twice leaves the resource in the same state.
* `PATCH` changes only the fields in the body. The rest of the resource stays as it was. Whether a `PATCH` can be repeated safely depends on what it does, so it's neither safe nor guaranteed idempotent.

## Why the calculator uses PUT

Changing a quote means sending its terms again. `PUT /loan-quotes/{id}` takes the same request base and three loan terms that `POST /loan-quotes` takes:

```json
{"RequestId":"456DEF","Amount":12000,"AnnualRate":0.05,"TermMonths":24}
```

The server checks the terms exactly as it does for a create, works out the payment again, and replaces the quote's terms and payment. The quote keeps its `Id`. A successful update answers `200 OK` with the updated quote. An unknown `Id` answers `404 Not Found`. Invalid terms answer `400 Bad Request`, with the same messages a create would give, and the quote stays as it was.

## Why the calculator doesn't use PATCH

`PATCH` saves the caller from sending the terms it isn't changing. The calculator's request is three numbers, so the saving is small. A `PATCH` also needs a format of its own to describe the change, and that's one more set of rules to learn. `PUT` already does the job with the request the calculator already takes.

Chapter 6 covers the request bodies that both methods send.
