# The Status Codes Every Host Returns

The status code tells the caller what happened before it reads the body. The host chapters need these:

* 200 OK for a successful Ping, Test, or read.
* 201 Created for a new quote, with a `Location` header that names it.
* 400 Bad Request when the body is missing or invalid, when a `RequestId` that Test requires is missing, or when a loan term is outside its limits.
* 404 Not Found when the quote doesn't exist, or when the address doesn't.
* 415 Unsupported Media Type when the Content-Type isn't `application/json`.
* 500 Internal Server Error for an unexpected failure. This is a bug in the host, not a normal answer.

A framework may choose a different default. FastAPI, for example, answers 422 for a bad body unless the host changes it. The contract says 400, so each host has to produce 400 for the same problems, whatever its framework would do by default.

The same code must mean the same thing on every host. A 200 with `Success` set to `false` is wrong on every host, because 200 says the request worked.
