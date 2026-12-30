# Homework: Pick the Code

Each item asks you to choose a status code and explain why. Write your answers first, then open the spoiler to compare.

## Item 1: Which code?

For each request, choose the status code the quote API should return.

* A `POST /loan-quotes` with a body that isn't JSON at all.
* A `POST /loan-quotes` with a valid body whose `TermMonths` is `0`.
* A `GET /loan-quotes/{id}` for a quote that was deleted yesterday.
* A `PUT` to an accepted quote that changes only its `AnnualRate`.
* A `DELETE` that succeeds, followed by a second `DELETE` for the same quote.
* A `POST /loan-quotes/{id}/acceptance` for a quote that's already accepted.
* A `POST` that fails because a bug in the server throws an exception.

~~~spoiler
* A body that isn't JSON: `400 Bad Request`. The body's shape is wrong, so the caller has to fix how it's sent.
* `TermMonths` of `0`: `400 Bad Request`. The API answers every loan request problem with `400`, and the message in `Errors` names the term.
* A deleted quote: `404 Not Found`. Nothing lives at that address anymore.
* A `PUT` to an accepted quote: `409 Conflict`. The change is valid, but the quote's state doesn't allow it.
* A successful `DELETE`: `204 No Content`. The second `DELETE` answers `404 Not Found`, because the quote is gone.
* A second accept: `409 Conflict`. The quote is already accepted, so the request clashes with its state.
* An unexpected exception: `500 Internal Server Error`. The request may be fine, and the failure is the server's bug.
~~~

## Item 2: The always-200 API

A colleague's API returns `200 OK` for every request, and each body has `"Success": true` or `"Success": false`. They say it makes the API easier to call. Write a short reply that explains the problem, using at least one example from this chapter.

~~~spoiler
A short reply might say that the status code is what scripts, caches, monitoring, and retry logic read first. If every answer is `200`, those tools treat a failed request as a success. A cache may store the failure. A monitor counts it as healthy. A retry library never retries a request that needed one.

The body is still useful for the details, such as which field failed. The reply should suggest keeping the `Success` field if the team wants it, and moving the outcome into the status code: `400` for a bad request, `409` for a clash with the current state, and `500` for a server failure.
~~~
