# The Methods We Use

The method is the first word of the request's start line. It tells the server what the client wants done. The loan calculator uses four of them. This chapter uses `GET` and `POST`. The other two arrive in Chapter 2.

* `GET` reads something. `GET /ping` reads the status of the API, and `GET /test/{RequestId}` reads back the answer for one `RequestId`. A `GET` has no body.
* `POST` sends a request object to the server, which then creates something or works something out. `POST /test` sends a request object and gets back its answer. A `POST` carries a body.
* `PUT` replaces something with what you send. `PUT /loan-quotes/{id}` (Chapter 2) sends the loan terms and replaces one quote's terms. It carries a body, the same as a `POST`.
* `DELETE` removes something. `DELETE /loan-quotes/{id}` (Chapter 2) removes one quote. It carries no body, and it returns no body either.

Notice that the path names the thing, and the method names what you want to do to it. The same path can take more than one method. You'll see that in Chapter 2, when the quotes collection has both a `GET` and a `POST`.

The previous step explained why `GET` is safe. The full rules for methods, including which ones are idempotent, come in Chapter 4.
