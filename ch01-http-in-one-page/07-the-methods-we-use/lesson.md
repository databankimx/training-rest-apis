# The Methods We Use

The method is the first word of the request's start line. It tells the server what the client wants done. The loan calculator uses four of them.

* `GET` reads something. `GET /ping` reads the status of the API, and `GET /loan-quotes/{id}` reads one quote. A `GET` has no body.
* `POST` sends a request object to the server, which then creates something or works something out. `POST /calculate-payment` sends the loan terms and gets back a payment. A `POST` carries a body.
* `PUT` replaces something with what you send. `PUT /loan-quotes/{id}` sends the loan terms and replaces one quote's terms. It carries a body, the same as a `POST`.
* `DELETE` removes something. `DELETE /loan-quotes/{id}` removes one quote. It carries no body, and it returns no body either.

Notice that the path names the thing, and the method names what you want to do to it. The same path can take more than one method. You'll see that in Chapter 2, when the quotes collection has both a `GET` and a `POST`.

The full rules for methods, including which ones are safe to repeat, come in Chapter 4.
