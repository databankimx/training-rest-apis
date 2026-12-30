# Summary: Status Codes

## The rules

* The first digit of a status code names its class: `2xx` worked, `4xx` the caller must change the request, and `5xx` the server failed.
* `200 OK` returns a result. A successful acceptance also answers `200 OK`, with the quote in its new state.
* `201 Created` means a new record exists, and the `Location` header gives its address.
* `204 No Content` means success with no body. The `RequestId` comes back in a header, when the request carried one.
* `400 Bad Request` covers every problem with a loan request, including a term outside its limits. The quote API doesn't use `422`.
* `404 Not Found` means nothing lives at the address, including after a delete.
* `409 Conflict` means the request is valid, but the quote's current state doesn't allow it. Accepting an accepted quote, or changing an accepted quote, answers `409`.
* `415 Unsupported Media Type` means the `Content-Type` isn't `application/json`.
* `500 Internal Server Error` means the server failed. Keep the details in the server's log, and out of the response.
* A `200` with an error in the body hides the failure from every tool that reads the status first.

## Check yourself

```quiz
A caller sends a POST with an Amount of -5. Which code does the quote API return?
○ 422 Unprocessable Entity.
→ The quote API doesn't use 422. Every loan request problem answers 400.
◉ 400 Bad Request.
→ Right. A term outside its limits is still a problem with the request, so it gets 400.
○ 200 OK, with Success set to false.
→ A 200 with an error in the body hides the failure. The status has to match.
○ 404 Not Found.
→ 404 means nothing lives at the address. The address is fine here.
```

```quiz
A caller accepts a quote, then accepts the same quote again. What does the second accept return?
○ 200 OK, with the quote unchanged.
→ The second accept doesn't succeed. The quote is already accepted, so the answer is an error.
○ 201 Created, with a new Location header.
→ No new record is made, so 201 doesn't apply.
◉ 409 Conflict.
→ Right. The request is valid, but the quote's current state doesn't allow a second acceptance.
○ 204 No Content.
→ 204 is for a successful delete with no body.
```

```quiz
Which code means the server hit an error it didn't expect?
○ 400 Bad Request.
→ 400 means the request was wrong. A server bug isn't the caller's fault.
○ 404 Not Found.
→ 404 means nothing lives at the address.
○ 409 Conflict.
→ 409 means the request clashes with the current state, not a server failure.
◉ 500 Internal Server Error.
→ Right. A 500 means a bug in the server, and the response shouldn't reveal the details.
```
