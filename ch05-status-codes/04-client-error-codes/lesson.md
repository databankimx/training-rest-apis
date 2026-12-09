# Client Error Codes

These codes say the request was wrong. The client can fix it, so the response should say how.

The calculator uses four of them:

* `400 Bad Request`: the body is missing or invalid, or a loan term is outside its limits. The `Errors` array says what to fix.
* `404 Not Found`: the address names nothing that exists, such as a quote that was never created or was already deleted.
* `405 Method Not Allowed`: the address exists, but not for this method. The response must also send an `Allow` header that lists the methods that are allowed.
* `415 Unsupported Media Type`: the body isn't JSON. Chapter 1 covered the `Content-Type` header that tells the server what the body is.

Two more codes come up in other APIs. The calculator doesn't use them.

* `401 Unauthorized` means the client hasn't proved who it is. `403 Forbidden` means it has, but isn't allowed to do this. The calculator has no sign-in, so neither applies. The separate authentication tutorial covers them.
* `409 Conflict` means the request clashes with the current state, such as creating a record that already exists.

A note on `400` and `422`. Some APIs return `422 Unprocessable Content` when the body is valid JSON but the values are wrong. The calculator returns `400` for both cases. That's simpler for a learner, and one code for one kind of mistake is easier to reason about.
