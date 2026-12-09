# PUT and PATCH: Not Used Here

The calculator has no endpoint that changes a quote after it's created, so it doesn't use `PUT` or `PATCH`. You'll meet both in other APIs, so this step explains them.

* `PUT` replaces the whole resource with the body you send. If the body leaves out a field, that field is gone. Sending the same `PUT` twice leaves the resource in the same state.
* `PATCH` changes only the fields in the body. The rest of the resource stays as it was. Whether a `PATCH` can be repeated safely depends on what it does, so it's neither safe nor guaranteed idempotent.

Suppose the calculator let you change a quote's rate. A `PUT` would send the whole quote, including the amount and the term, even if only the rate changed. A `PATCH` would send just the rate. Both are valid designs, and the one you pick depends on whether the caller has the whole resource at hand.

The calculator avoids the question by making quotes immutable. You create one, read it, and delete it. Chapter 6 returns to request bodies, and it shows where a change would need one of these methods.
