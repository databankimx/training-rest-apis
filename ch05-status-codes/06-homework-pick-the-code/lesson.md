# Homework: Pick the Code

Each item is a design problem with no fixed output, so there's no check to run. Write your answer first, then open the spoiler.

## Item 1: Which code?

For each request, pick the status code you would send, and say why:

* A `POST /loan-quotes` with a body that isn't JSON at all.
* A `POST /loan-quotes` with a valid body whose `TermMonths` is `0`.
* A `GET /loan-quotes/{id}` for a quote that was deleted yesterday.
* A `PATCH` to an accepted quote that changes only its `AnnualRate`.
* A `DELETE` that succeeds, followed by a second `DELETE` for the same quote.
* A `POST` that fails because the database connection dropped.

~~~spoiler
* A body that isn't JSON: `400 Bad Request`. The request's shape is wrong, so the caller has to fix how it's sent.
* `TermMonths` of `0`: `422 Unprocessable Content`. The shape is right, and the value breaks the rule that the term is at least one month.
* A deleted quote: `404 Not Found`. Nothing lives at that address anymore.
* A `PATCH` to an accepted quote: `409 Conflict`. The change is valid, but the quote's state doesn't allow it.
* A successful `DELETE`: `204 No Content`. The second `DELETE` answers `404 Not Found`, as Chapter 4 showed.
* A dropped database connection: `500 Internal Server Error`. The request may be fine, and the failure is on the server's side.
~~~

## Item 2: The always-200 API

A colleague's API returns `200 OK` for every request, and each body has `"Success": true` or `"Success": false`. They say it makes the API easier to call. Write a short reply that explains the problem, using at least one example from this chapter.

~~~spoiler
A short reply might say that the status code is what scripts, caches, monitoring, and retry logic read first. If every answer is `200`, those tools treat a failed request as a success. A cache may store the failure. A monitor counts it as healthy. A retry library never retries a request that needed one.

The body is still useful for the details, such as which field failed. The reply should suggest keeping the `Success` field if the team wants it, and moving the outcome into the status code: `422` for a bad value, `409` for a clash with the current state, and `500` for a server failure.
~~~

---
