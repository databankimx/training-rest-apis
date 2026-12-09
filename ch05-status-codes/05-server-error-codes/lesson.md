# Server Error Codes

These codes say the server failed. The request may have been fine, so the client can try again later.

* `500 Internal Server Error` is an unexpected failure in the server's own code. In the calculator, that's a bug, and the spec says a `500` is never a success.
* `502 Bad Gateway` means a proxy in front of the server got a bad answer from the server behind it.
* `503 Service Unavailable` means the server is up but can't take the request now, for example during maintenance. It often comes with a `Retry-After` header that says when to try again.
* `504 Gateway Timeout` means a proxy gave up waiting for the server behind it.

The calculator returns only `500` on purpose. The others come from infrastructure around the calculator, and they show up when you deploy it behind a proxy. Chapter 16 covers the serverless equivalents.
