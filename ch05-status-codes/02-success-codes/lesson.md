# Success Codes

Four success codes cover the calculator and most APIs you'll build.

* `200 OK`: the request worked, and the body holds the answer. The calculator uses it for every successful read, for `PUT /loan-quotes/{id}`, and for `POST /calculate-payment`.
* `201 Created`: a new resource was made. The calculator uses it for `POST /loan-quotes`, and it sends a `Location` header with the new address, as Chapter 1 showed.
* `202 Accepted`: the request was received, but the work isn't finished. A long-running job would use this. The calculator finishes its arithmetic at once, so it doesn't use `202`.
* `204 No Content`: the request worked, and there's nothing to send back. The calculator uses it for `DELETE`, which has no body to return.

A success code tells the client it can stop worrying. The body, or the lack of one, tells it what happened.
