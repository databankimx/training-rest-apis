# Summary: Status Codes

This summary lists the codes. It has no explanations, so use the earlier steps for the reasons.

## Success

* `200 OK`
* `201 Created`, with `Location`
* `202 Accepted`
* `204 No Content`

## Redirect

* `301 Moved Permanently`
* `302 Found`
* `304 Not Modified`

## Client error

* `400 Bad Request`
* `401 Unauthorized`
* `403 Forbidden`
* `404 Not Found`
* `405 Method Not Allowed`, with `Allow`
* `409 Conflict`
* `415 Unsupported Media Type`
* `422 Unprocessable Content`

## Server error

* `500 Internal Server Error`
* `502 Bad Gateway`
* `503 Service Unavailable`
* `504 Gateway Timeout`

## Used by the calculator

`200`, `201`, `204`, `400`, `404`, `405`, `415`, and `500`.

## Check yourself

```quiz
Which family of status codes means the client can fix its request?
○ 2xx.
→ 2xx means the request worked.
○ 3xx.
→ 3xx means the answer is somewhere else, or unchanged.
◉ 4xx.
→ Right. A 4xx means the request was wrong, and the client can correct it.
○ 5xx.
→ 5xx means the server failed.
```

```quiz
Which code does the calculator return for a body that is not JSON?
○ 400 Bad Request.
→ 400 is for a body that is JSON but invalid, or a term outside its limits.
○ 404 Not Found.
→ 404 means the address names nothing that exists.
○ 500 Internal Server Error.
→ A bad body is the client's mistake, not a server failure.
◉ 415 Unsupported Media Type.
→ Right. The Content-Type is not application/json.
```

```quiz
Which code means the server's own code failed?
○ 400 Bad Request.
→ 400 means the client sent something wrong.
○ 404 Not Found.
→ 404 means the address names nothing that exists.
◉ 500 Internal Server Error.
→ Right. The calculator treats a 500 as a bug, and never as a success.
○ 503 Service Unavailable.
→ 503 means the server cannot take the request right now, for example during maintenance.
```
