
# Summary: Storing Resources in Memory

## What the server does now

* `GET /loan-quotes` lists every quote in the store.
* `POST /loan-quotes` creates a quote, answers `201 Created`, and sets the `Location` header.
* `GET /loan-quotes/{id}` reads one quote, or answers `404 Not Found`.
* `PUT /loan-quotes/{id}` replaces all three terms, and `PATCH` changes only the terms it sends.
* `DELETE /loan-quotes/{id}` removes a quote and answers `204 No Content`.
* `POST /loan-quotes/{id}/acceptance` accepts the quote, and a GET on the same address reads the acceptance.
* The changing routes check, in order, that the quote exists, that it isn't accepted, that the body has the right shape, and that the rules hold.
* Everything lives in memory, so a restart puts the store back to its starting quote, and each copy of the server has its own store.

## The rules to remember

* A new resource is created with a POST to its collection, and the answer's `Location` header points at it.
* A read is a GET, and it changes nothing.
* A repeat delete answers `404 Not Found`.
* An accepted quote answers `409 Conflict` to every change.
* A body with the wrong shape answers `400`, and a value that breaks a rule answers `422`.

## Check yourself

```quiz
The server restarts. What does GET /loan-quotes answer?
◉ A list with only the starting quote in it.
→ Right. The store lives in memory, so a restart puts it back to its starting quote.
○ The quotes from before the restart.
→ Nothing is written to disk, so those quotes are gone.
○ 404 Not Found.
→ A list is always answered, even when it's empty. The 404 is for a single quote.
○ 500 Internal Server Error.
→ A restart isn't an error. The store goes back to its starting quote.
```

```quiz
A quote has been accepted. What does a PATCH that changes its rate answer?
◉ 409 Conflict.
→ Right. An accepted quote's terms can't change, and that check runs before the terms in the body are checked.
○ 422 Unprocessable Entity.
→ The rate might be fine. The problem is the quote's state, so the answer is 409.
○ 200 OK, with the new rate.
→ The server doesn't change an accepted quote.
○ 400 Bad Request.
→ The body might be well formed. The check that decides the answer is the quote's state.
```

```quiz
A quote is deleted, and a second DELETE is sent for the same Id. What does that second request get?
◉ 404 Not Found.
→ Right. The quote is already gone, and this course answers 404 for that.
○ 204 No Content.
→ Some APIs do this, but this course answers 404 so the caller can tell.
○ 409 Conflict.
→ 409 is for a clash with the quote's state. A missing quote is a 404.
○ 200 OK.
→ A 200 would mean something was returned, and nothing is left to return.
```

---
