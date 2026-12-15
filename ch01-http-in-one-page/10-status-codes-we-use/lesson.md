# Status Codes We Use

The status code is the number in the response's start line, and it comes before the body. A client can read it and know, before reading anything else, whether the request worked.

The first digit tells you the family:

* `2xx` means the request worked.
* `4xx` means the request was wrong, and the caller can fix it.
* `5xx` means the server failed. That's a bug on the server's side.

The server you built in this chapter uses four codes:

* `200 OK`: the request worked, and the response has a body.
* `400 Bad Request`: the request was wrong. The `Errors` array says what to fix.
* `404 Not Found`: the URL names something that doesn't exist, such as `GET /test/` with no value after it.
* `415 Unsupported Media Type`: the `Content-Type` header isn't `application/json`.

`201 Created` arrives in Chapter 2, when a new quote is created. That response also says where the quote is.

Chapter 0 lists every status code for the calculator, and Chapter 5 explains the rest of the family.
