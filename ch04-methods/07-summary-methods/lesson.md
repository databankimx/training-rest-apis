# Summary: Methods

This summary lists the methods. It has no explanations, so use the earlier steps for the reasons.

## Methods the calculator uses

* `GET`: read a ping, a quote, or a schedule. No body. Safe and idempotent.
* `POST`: create a quote, or calculate a payment. Has a body. Neither safe nor idempotent.
* `PUT`: replace a quote's terms. Has a body. Idempotent.
* `DELETE`: remove a quote. No body. Idempotent.

## Methods the calculator doesn't use

* `PATCH`: change part of the resource. Not guaranteed idempotent.

## Status codes for these methods

* `GET` finds the resource: `200 OK`. Missing: `404 Not Found`.
* `POST` creates a quote: `201 Created`. Calculates a payment: `200 OK`.
* `PUT` replaces a quote's terms: `200 OK`. Missing: `404 Not Found`.
* `DELETE` removes a quote: `204 No Content`. Missing: `404 Not Found`.

## Check yourself

```quiz
Which method replaces a quote's terms, and is idempotent but not safe?
○ GET.
→ GET is both safe and idempotent, and it doesn't replace anything.
○ PATCH.
→ PATCH changes part of a resource, and it is not guaranteed idempotent.
○ POST.
→ POST is neither safe nor idempotent, and it creates rather than replaces.
◉ PUT.
→ Right. Repeating a PUT with the same terms leaves the quote in the same state, but it changes the quote, so it is not safe.
```

```quiz
Why does calculate-payment use POST?
○ Because it stores the result.
→ The action design stores nothing.
◉ Because the loan terms travel in a body, and GET bodies have no defined meaning.
→ Right. The HTTP standard gives a GET request body no defined meaning, so the terms go in a POST body.
○ Because POST is the only method the server accepts.
→ The server accepts GET too, for the routes that use it.
```

```quiz
What does a second DELETE on the same quote return?
◉ 404 Not Found, and the quote is still gone.
→ Right. The status differs, but the end state is the same, which is what idempotent means.
○ 204 No Content, the same as the first.
→ The second call finds nothing to remove, so it does not return 204.
○ 500 Internal Server Error.
→ Finding nothing is a client-side fact, not a server failure.
○ 201 Created.
→ DELETE never creates anything.
```
