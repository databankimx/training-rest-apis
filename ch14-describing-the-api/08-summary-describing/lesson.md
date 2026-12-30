# Summary: Describing the API

## What the description covers

* Every route the course has built: the home page, the ping, the two Test routes, the payment calculation, and every quote route.
* Each quote route appears under `/v1` and `/v2`. The unversioned addresses answer as version 1 but aren't listed.
* Version 2 names the payment `PaymentAmount`. Sorting still uses the stored name, `MonthlyPayment`.
* The read answer documents `ETag`, `Cache-Control`, and `Vary`. The create route documents `Location`, and the 429 answer documents `Retry-After`.
* The page at `/docs` reads the description, so it always shows what the description says.

## The rules to remember

* Describe each shape once, and point every route that uses it at that one description.
* Give each example real data. An example that drifts from the server fails the check.
* Document every code a route can really send, and no others.
* Keep the description and the server together. A change to one is a change to the other.
* A check that compares the description with real answers catches the mismatch before a caller does.

## Check yourself

```quiz
Which address does the description list for reading a quote under version 2?
○ /loan-quotes/{quote_id}
→ Unversioned addresses aren't listed in the description.
○ /v2/quotes/{quote_id}
→ The quotes live under /loan-quotes, not /quotes.
◉ /v2/loan-quotes/{quote_id}
→ Right. The version comes first, then the route it belongs to.
○ /loan-quotes/v2/{quote_id}
→ The version comes first in the address, not after the route name.
```

```quiz
Why do the version 2 examples show PaymentAmount?
○ The stored quote renames MonthlyPayment.
→ The stored quote keeps its own name, and only the answer changes.
◉ The description shows the name that version 2 callers receive.
→ Right. Each version's examples show the names that version sends.
○ PaymentAmount is the new field to sort by.
→ Sorting still uses the stored name MonthlyPayment.
○ Swagger UI requires that name.
→ Swagger UI shows whatever names the description gives.
```

```quiz
What does a documented 304 Not Modified mean for a read?
○ The quote was deleted.
→ A deleted quote answers 404, not 304.
○ The quote was accepted.
→ Accepting a quote answers with the accepted quote, not 304.
○ The server has no answer for that Id.
→ No answer for an Id is a 404.
◉ The copy the caller sent still matches the quote's ETag, so the body is empty.
→ Right. The caller already has the current quote, so the server sends no body.
```
