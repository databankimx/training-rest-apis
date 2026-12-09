# Nesting

A URL can go one level deeper than a resource, to name something that belongs to one item. The calculator has one nested endpoint: the payment schedule of a single quote.

* `/loan-quotes/{id}/schedule` is the schedule of one quote.

The schedule belongs to the quote, and it doesn't exist without one. Putting it under the quote's URL says that. A caller who sees the path knows what it is for.

The calculator stops there. Nesting a second level, such as `/loan-quotes/{id}/schedule/rows/{n}`, makes every URL longer and harder to remember, and the calculator has no need for it. If you find yourself nesting deeper, ask whether the inner thing should be a resource of its own.
