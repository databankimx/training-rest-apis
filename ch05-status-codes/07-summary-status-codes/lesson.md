# Summary: Status Codes

This chapter covered the status codes a quote API needs, and why the status code, not the body, is what tools read first.

## The rules

* The first digit of a status code names its class: `2xx` worked, `4xx` the caller must fix the request, and `5xx` the server failed.
* `200 OK` returns a result. `201 Created` means a new record exists, and the `Location` header gives its address. `204 No Content` means success with no body.
* `400 Bad Request` means the request's shape is wrong. `422 Unprocessable Content` means the shape is right, and a value breaks a rule.
* `404 Not Found` means nothing lives at the address, including after a delete.
* `409 Conflict` means the request is valid, but the current state doesn't allow it.
* `500 Internal Server Error` means the server failed. Keep the details in the server's log, and out of the response.
* A `200` with an error in the body hides the failure from every tool that reads the status first.

## Check yourself

```quiz
Which status code means the request worked and there's no body to send back?
○ 200 OK
→ A 200 means the request worked and there is a body with the result.
◉ 204 No Content
→ Right. The request worked, and the answer has no body.
○ 404 Not Found
→ A 404 means nothing lives at the address.
○ 500 Internal Server Error
→ A 500 means the server failed.
```

```quiz
A caller sends a well-formed body with AnnualRate set to 1.5, which is outside the allowed range. Which status code fits?
○ 400 Bad Request
→ A 400 means the request's shape is wrong, and this body has the right shape.
○ 404 Not Found
→ A 404 means nothing lives at the address.
○ 409 Conflict
→ A 409 means the current state clashes with the request, and this one is a value problem.
◉ 422 Unprocessable Content
→ Right. The shape is right, and the value breaks a rule.
```

```quiz
Why is a 200 OK with "Success": false in the body a problem?
◉ Scripts, caches, and monitoring read the status code first, so they would treat the failure as a success.
→ Right. The status code is the first thing most tools read, so a 200 hides the failure from them.
○ Browsers refuse to display a 200 with an error in the body.
→ Browsers display the body of a 200 without complaint, so the problem is the tools that read the status.
○ A 200 is only allowed for a GET request.
→ A 200 can answer any method when the request worked.
○ JSON doesn't allow an error field in a body.
→ JSON allows any field, so the problem is the status code.
```

---
