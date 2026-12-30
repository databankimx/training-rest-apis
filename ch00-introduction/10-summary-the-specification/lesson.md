# Summary: The Specification

This is the final specification for the loan calculator.

## Endpoints

* `GET /ping` returns `<timestamp> - <api name> is online`, where the timestamp is ISO 8601 in UTC.
* `POST /test` takes a request object and returns a response object with the same `RequestId`.
* `GET /test/{RequestId}` returns the same response, with the `RequestId` taken from the address.
* `POST /loan-quotes` takes the request base and the three loan terms, creates a quote, and returns it with 201 Created and a `Location` header. The answer repeats the `RequestId` when the request carried one.
* `GET /loan-quotes` lists one page of the quotes in a `Quotes` array. The query string takes `sort`, `page`, `pageSize`, and `after`. `sort` names a field to order by: `Id` (the default), `Amount`, `AnnualRate`, `TermMonths`, or `MonthlyPayment`. A leading `-` sorts descending, as in `sort=-Amount`. Ties are broken by `Id`, so the order is the same from one request to the next. `page` is 1-based and defaults to 1. `pageSize` defaults to 10 and is at most 100. `after` takes the Id of the last quote a caller saw, and answers the quotes that come after that Id in Id order, up to `pageSize`. A cursor answer has `Page` set to `null`. `after` can't be combined with `page`, or with a `sort` other than `Id`, and a blank `after` is refused. Each of those answers `400 Bad Request`. The list also takes filters: `Status` (`Open` or `Accepted`), `TermMonths` (a whole number), and `AmountMin` and `AmountMax` (numbers, both included). Every filter given must match, and a filter keeps only the matching quotes. A minimum above the maximum is refused. `fields` (a comma-separated list such as `fields=Amount,Status`) limits each quote in the list to the named fields, and `Id` is always included. A field name that a quote doesn't have, or a blank `fields`, is refused. Filters run before sorting and paging, so `TotalCount` counts the matches. `Next` keeps every filter, the sort, the page size, and `fields`. A query name the list doesn't take is refused. Each of those answers `400 Bad Request`.
* `GET /loan-quotes/{id}` returns one quote.
* `GET /loan-quotes/{id}/schedule` returns the payment schedule for one quote, as a `Payments` array of rows in payment-number order.
* `POST /loan-quotes/{id}/acceptance` accepts an open quote. The quote's `Status` becomes `Accepted`, and the answer is the quote with 200 OK. Accepting a quote that's already accepted answers 409 Conflict.
* `PUT /loan-quotes/{id}` replaces a quote's loan terms, works out the payment again, and returns the updated quote with 200 OK. The request takes the request base and the three loan terms. An accepted quote can't change, so the `PUT` answers 409 Conflict and the quote stays as it was.
* `DELETE /loan-quotes/{id}` removes a quote and returns 204 No Content, with the `RequestId` in a response header when the request carried one.
* `POST /calculate-payment` takes the loan terms and returns the result. It stores nothing.

## Message shapes

* Request base: `RequestId` (string). It's required on `POST /test` and `GET /test/{RequestId}`. It's optional on every other endpoint. `GET /ping` takes no `RequestId`.
* Response base: `RequestId`, `Success` (boolean), and `Errors` (array of strings). `Errors` is empty when `Success` is `true`, and it is never `null`. `RequestId` appears in every response, including error responses, to a request that carried one. A `GET` or `DELETE` request carries its `RequestId` in the query string, such as `?RequestId=123ABC`. A `GET` response repeats the `RequestId` in its body. A `DELETE` response has no body, so it sends the `RequestId` back in a response header named `RequestId`.
* Loan terms: `Amount` (decimal, greater than 0, at most 10,000,000), `AnnualRate` (decimal, from 0 to 1), and `TermMonths` (integer, from 1 to 600).
* Quote: `Id`, `Amount`, `AnnualRate`, `TermMonths`, `MonthlyPayment`, `Status`, and `TotalPaid`. The server sets `Id`, `MonthlyPayment`, `TotalPaid`, and `Status`. `Status` is `Open` when the quote is created, and `Accepted` after an acceptance. `TotalPaid` is `MonthlyPayment` times `TermMonths`, rounded to cents. Version 2 calls `MonthlyPayment` `PaymentAmount` in its answers and in its `fields` names. A `sort` still uses the stored name `MonthlyPayment` in both versions.
* Payment result: `MonthlyPayment` (decimal, rounded to cents).
* Versions: a version is named in the URL as `/v1/` or `/v2/`. With no version in the URL, the `API-Version` header (`1` or `2`) picks the version, and version 1 is the default. A version in the URL wins over the header. Every response carries `Vary: API-Version`. Each version has its own ETag for the same quote, and version 1's ETags are the same as they were before versions were added.
* Caching: a quote answer and a list answer carry `Cache-Control: max-age=60` and an `ETag`. A `GET` with an `If-None-Match` equal to the current ETag answers `304 Not Modified` with no body. An accept with an `If-Match` that doesn't match the quote's current ETag answers `412 Precondition Failed`, after the 404 check and before the 409 check. An accept answer carries `Cache-Control: no-cache`.
* Idempotency: a create (`POST /loan-quotes`) and an accept (`POST /loan-quotes/{id}/acceptance`) take an optional `Idempotency-Key` header. The first answer is saved under the key. A retry with the same key gets the saved status, headers, and body back, and creates nothing. A create's key is for that create, and an accept's key is for that quote only. A reused key whose create request differs in amount, rate, or term answers `422 Unprocessable Entity` and changes nothing. A blank key answers `400 Bad Request`. On an accept, a replay is checked before the 404, `If-Match`, and 409 checks. A replayed create is checked before the create limit, so it doesn't count against it. Saved answers are kept in memory and never expire.
* List page: `Page` (the page number), `PageSize`, `TotalCount` (the number of items in the whole list, not just the page), and `Next`, the relative address of the next page such as `/loan-quotes?sort=Amount&page=2&pageSize=10`. `Next` is `null` on the last page. A cursor answer (one that takes `after`) sets `Page` to `null`, and its `Next` carries `after` in place of `page`.
* Payment schedule: a `Payments` array with one row per payment. Each row has `PaymentNumber` (integer), `Payment`, `Interest`, `Principal`, and `RemainingBalance` (decimal, rounded to cents). The last row's `RemainingBalance` is 0.00.

## Rules

* `r = AnnualRate / 12` and `M = P * r / (1 - (1 + r)^(-n))`, where `P` is `Amount` and `n` is `TermMonths`.
* When `AnnualRate` is 0, `M = P / n`.
* Each monthly payment and each month's interest is rounded to cents, half away from zero.
* The final payment is adjusted so the balance ends at 0.00.
* A `sort` name that isn't in the list above, a `page` below 1, or a `pageSize` outside 1 to 100 is a bad request. The answer is 400, and its message names the rule that failed.
* Each failed check adds its message to `Errors`. The checks run in the same order on every platform.

## Status codes

* 200 OK: a successful read, a successful update, a successful calculation, a successful Ping or Test, or an acceptance.
* 201 Created: a quote was created.
* 204 No Content: a quote was deleted. There is no body, but the `RequestId` comes back in a response header when the request carried one.
* 400 Bad Request: the body is missing or invalid, a `RequestId` that `/test` requires is missing, a loan term is outside its limits, or a `sort`, `page`, `pageSize`, filter, or `fields` value breaks its rule, or an `API-Version` header has a value other than `1` or `2`.
* 404 Not Found: the quote doesn't exist, the URL doesn't exist, or the URL names a version other than `/v1/` or `/v2/`. The message for a missing version names the versions that exist.
* 405 Method Not Allowed: the route exists, but not for this method.
* 409 Conflict: the request is valid, but the quote's current state doesn't allow it. Accepting a quote twice, or changing an accepted quote, answers 409.
* 415 Unsupported Media Type: the Content-Type isn't `application/json`.
* 422 Unprocessable Entity: a reused `Idempotency-Key` came with a different request.
* 429 Too Many Requests: a client has made its allowed creates in the current window. The answer has a `Retry-After` header with the number of seconds to wait. Each client may make 20 creates in each 60-second window, and the `CREATE_LIMIT` environment variable changes the 20. A client is named by its `X-Client-Id` header, and a client without one is named `anonymous`.
* 500 Internal Server Error: an unexpected error. This is a bug.

## Storage

* Resource style: an in-memory dictionary keyed by `Id`. It's lost when the program stops.
* Action style: no storage.
* Serverless platforms use only the action style.

## Check yourself

```quiz
What does Errors contain when a request succeeds?
○ null
→ Errors is never null. A caller can loop over it without a check.
◉ An empty array.
→ Right. Errors is always an array, and it is empty when Success is true.
○ The string "none".
→ Errors is an array of strings, so it never holds a single string.
○ It is missing from the response.
→ Errors is always present, which is why no caller needs a null check.
```

```quiz
Which rounding rule does the specification use for each payment?
○ Banker's rounding.
→ Banker's rounding sends halves to the nearest even cent. The spec does not use it.
○ Always round up.
→ Always rounding up overpays each month. The spec does not use it.
◉ Half away from zero.
→ Right. A value exactly halfway between two cents goes to the larger cent.
○ Truncate after two decimal places.
→ Truncation always rounds down. The spec does not use it.
```

```quiz
Which status code does a successful DELETE return?
◉ 204 No Content.
→ Right. The quote is removed, and there is no body to return.
○ 200 OK.
→ 200 is for responses that carry a body. A successful DELETE has none.
○ 201 Created.
→ 201 is for a new resource. DELETE removes one.
○ 404 Not Found.
→ 404 means the quote was not found, not that it was removed.
```
