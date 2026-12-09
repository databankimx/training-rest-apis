# What Goes in a Body

A body is optional. The calculator's requests and responses use JSON objects, and the two places a body appears are these:

* A `POST` or a `PUT` sends a request object, such as the loan terms, in its body.
* Most responses send a response object back in theirs.

A `GET` and a `DELETE` send no body. Their addresses say what they want, so there is nothing to add. A `204 No Content` response has no body either.

The body and its `Content-Type` go together. A body in JSON has `Content-Type: application/json`, and the server reads the body as JSON because the header says so. Chapter 1 covered that header, and the next step shows what happens when it's wrong.
