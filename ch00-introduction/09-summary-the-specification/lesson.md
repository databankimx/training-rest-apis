# Summary: The Specification

This is the final specification for the loan calculator. It has no explanations. For the reasons behind each item, go back to the earlier steps in this chapter.

## Endpoints

* `GET /ping` returns `<timestamp> - <api name> is online`, where the timestamp is ISO 8601 in UTC.
* `POST /test` takes a request object and returns a response object with the same `RequestId`.
* `POST /loan-quotes` creates a quote and returns it with 201 Created and a `Location` header.
* `GET /loan-quotes` lists the quotes.
* `GET /loan-quotes/{id}` returns one quote.
* `GET /loan-quotes/{id}/schedule` returns the payment schedule for one quote, as a `Payments` array of rows.
* `DELETE /loan-quotes/{id}` removes a quote and returns 204 No Content.
* `POST /calculate-payment` takes the loan terms and returns the result. It stores nothing.

## Message shapes

* Request base: `RequestId` (string, required).
* Response base: `RequestId`, `Success` (boolean), and `Errors` (array of strings). `Errors` is empty when `Success` is `true`, and it is never `null`. `RequestId` appears whenever a request object is sent. A `GET` response has `Success` and `Errors` only.
* Loan terms: `Amount` (decimal, greater than 0, at most 10,000,000), `AnnualRate` (decimal, from 0 to 1), and `TermMonths` (integer, from 1 to 600).
* Payment result: `MonthlyPayment` (decimal, rounded to cents).
* Payment schedule: a `Payments` array with one row per payment. Each row has `PaymentNumber` (integer), `Payment`, `Interest`, `Principal`, and `RemainingBalance` (decimal, rounded to cents). The last row's `RemainingBalance` is 0.00.

## Rules

* `r = AnnualRate / 12` and `M = P * r / (1 - (1 + r)^(-n))`, where `P` is `Amount` and `n` is `TermMonths`.
* When `AnnualRate` is 0, `M = P / n`.
* Each monthly payment and each month's interest is rounded to cents, half away from zero.
* The final payment is adjusted so the balance ends at 0.00.
* Each failed check adds its message to `Errors`. The checks run in the same order on every platform.

## Status codes

* 200 OK: a successful read, a successful calculation, or a successful Ping or Test.
* 201 Created: a quote was created.
* 204 No Content: a quote was deleted. There is no body.
* 400 Bad Request: the body is missing or invalid, `RequestId` is missing, or a loan term is outside its limits.
* 404 Not Found: the quote or the URL doesn't exist.
* 405 Method Not Allowed: the route exists, but not for this method.
* 415 Unsupported Media Type: the Content-Type isn't `application/json`.
* 500 Internal Server Error: an unexpected error. This is a bug.

## Storage

* Resource style: an in-memory dictionary keyed by `Id`. It's lost when the program stops.
* Action style: no storage.
* Serverless platforms use only the action style.
