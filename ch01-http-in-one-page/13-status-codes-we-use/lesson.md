# Status Codes We Use

Every response starts with a line that holds a status code, such as `200 OK`. That number sits in the start line, in front of the headers and the body. A client can read it and know, before it reads anything else, whether the request worked.

The first digit of the code names its family:

* `2xx` means the request worked.
* `4xx` means the request was wrong, and the caller can fix it by changing the request.
* `5xx` means the server failed. That's a bug on the server's side, not the caller's.

Once you know the family, the rest of the number tells you the detail. The three codes this server sends are all you need for now:

* `200 OK`: the request worked, and the response has a body.
* `400 Bad Request`: the request was wrong. The `Errors` list says what to fix.
* `415 Unsupported Media Type`: the `Content-Type` header isn't `application/json`.

The framework sends one more code, `404 Not Found`, when the address matches no route at all, such as a typo like `/tset`. You didn't write that answer, because the framework produces it before your code runs.

Later in the tutorial, the API will also create a loan quote, and that answer uses `201 Created`. It also names where the new quote lives.

The lesson Status Codes lists every code this calculator uses, and the Status Codes chapter later in the tutorial explains the rest of each family.
