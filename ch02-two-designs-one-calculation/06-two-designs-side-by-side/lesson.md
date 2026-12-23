# Two Designs Side by Side

The loan calculator can be built as an action or as a resource, and both designs give the same numbers. The difference is what the server keeps. This step lays the two side by side, so you can see the trade-off before the resource design is built in the chapters that follow.

The action design is the one you built in this chapter:

* `POST /calculate-payment` takes the loan terms and returns the payment.
* Nothing is stored. The server forgets the request as soon as it answers.
* To check a result later, the caller sends the same terms again, and gets the same answer.

The resource design treats each loan as a thing the server keeps, called a quote:

* `POST /loan-quotes` creates a quote, and the answer is `201 Created` with a `Location` header that says where it is.
* `GET /loan-quotes/{id}` reads a quote back.
* `PUT /loan-quotes/{id}` changes a quote's terms and works out the payment again.
* `DELETE /loan-quotes/{id}` removes a quote.

The table puts the two side by side:

| | Action design | Resource design |
|---|---|---|
| Main request | `POST /calculate-payment` | `POST /loan-quotes` |
| What the server keeps | Nothing | Each quote, until the server stops |
| Reading a result later | Send the same terms again | `GET /loan-quotes/{id}` |
| Changing the terms | Send new terms | `PUT /loan-quotes/{id}` |
| Removing a result | Nothing to remove | `DELETE /loan-quotes/{id}` |
| Answer for a new thing | `200 OK` with the payment | `201 Created` with a `Location` header |

Both designs use the same library function for the payment. A loan of 10000 at 0.06 for 12 months gives `860.66` either way, so you can compare the requests and the answers side by side.

The resource design gets its own lessons later in this tutorial, starting with how resources are named. Until then, the calculation you built in this chapter is the action design.
