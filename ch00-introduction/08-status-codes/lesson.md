# Status Codes

A response object can come back with any HTTP status code. The status code and the body are separate things. The body is JSON, and the status code is part of the HTTP response around it. Each platform lets you set the status on its own, so a response can say "created" or "not found" even though its body is still a response object.

That separation is useful. A caller can branch on the status code without reading the body at all, and the body's `Success` field agrees with the status: 2xx means `true`, and 4xx means `false`.

## The codes

| Scenario | Status code |
|---|---|
| `GET /ping` answers | 200 OK |
| `POST /test` with a valid request | 200 OK |
| `GET /test/{RequestId}` with a valid value | 200 OK |
| `POST /loan-quotes` creates a quote | 201 Created, with a `Location` header |
| `GET /loan-quotes` or `GET /loan-quotes/{id}` finds the quote | 200 OK |
| `GET /loan-quotes/{id}/schedule` returns the schedule | 200 OK |
| `POST /calculate-payment` returns the result | 200 OK |
| `PUT /loan-quotes/{id}` changes the quote's terms | 200 OK |
| `DELETE /loan-quotes/{id}` removes the quote | 204 No Content |
| `POST /loan-quotes/{id}/acceptance` accepts an open quote | 200 OK |
| `POST /loan-quotes/{id}/acceptance` for a quote that's already accepted | 409 Conflict |
| `PUT /loan-quotes/{id}` for an accepted quote | 409 Conflict |
| The body is missing, or isn't valid JSON | 400 Bad Request |
| `RequestId` is missing or empty | 400 Bad Request |
| A loan term is outside its limits | 400 Bad Request |
| `{id}` doesn't match any quote | 404 Not Found |
| The URL matches no route | 404 Not Found |
| The route exists, but not for this method (for example, `PUT /loan-quotes`) | 405 Method Not Allowed |
| The Content-Type isn't `application/json` | 415 Unsupported Media Type |
| The server hits an unexpected error | 500 Internal Server Error |

## Notes on the table

A `204 No Content` response has no body, so it has no `Success` or `Errors` fields. There's nothing to put in them.

The 404 for an unknown URL, the 405 for a wrong method, and the 415 for a wrong content type come from the framework on each platform, not from your code. Your code produces the others. The lesson for each platform shows which is which.

A 500 means a bug. Your code should never return a 500 on purpose, and a 500 is never a success, even when the request was reasonable.
