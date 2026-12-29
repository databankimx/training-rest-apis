# The Routes Every Host Answers

The host chapters build five routes, and every host answers them the same way:

* `GET /ping` answers one line of text, with a UTC timestamp and the name of the API.
* `POST /test` takes a request object and returns a response with the same `RequestId`.
* `GET /test/{RequestId}` returns the same response, with the `RequestId` taken from the address.
* `GET /loan-quotes/{id}` returns one quote.
* `POST /loan-quotes` creates a quote from the request base and the three loan terms, and answers 201 Created with a `Location` header that names the new quote.

Each route is identified by its method and its path. The placeholder in the path has a name that suits the framework, such as `{id}` in one host and `:quoteId` in another. The placeholder name is the host's choice. The address a client calls is the same on every host.

The full specification lists more routes, for listing, paging, accepting, changing, and deleting quotes, and for calculating a payment without storing it. Those belong to the earlier chapters on the single design. The host chapters keep to the five routes above, so each host has a manageable set to build and describe.

A description must match these routes exactly. One that leaves a route out is a gap. One that describes a route the host doesn't answer is a promise the host can't keep.
