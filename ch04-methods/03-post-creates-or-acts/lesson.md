# POST Creates or Acts

`POST` sends a body to the server, and the server does something with it. The calculator uses `POST` in two ways.

* `POST /loan-quotes` creates a quote. Each call adds a new quote with a new `Id`, so calling it twice gives you two quotes.
* `POST /calculate-payment` works out a payment and changes nothing. It still uses `POST`, because the loan terms are the body of the request.

The second case deserves a closer look. Nothing is saved, so `GET` might seem a better fit. But the HTTP standard doesn't give a `GET` request body any defined meaning, and some servers and proxies drop one. So the calculation takes its terms in a body, and it uses `POST`.

`POST` is neither safe nor idempotent. Sending the same `POST /loan-quotes` twice creates two quotes. Chapter 12 shows how to make a create safe to retry.
