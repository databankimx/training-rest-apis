# Summary: Filtering and Partial Responses

## What the server does now

* `GET /loan-quotes` takes filters: `Status`, `TermMonths`, `minAmount`, `maxAmount`, `minMonthlyPayment`, and `maxMonthlyPayment`.
* Filters combine with AND, and a filter that matches nothing answers with an empty list.
* `fields` returns only the named fields for each quote, and `Id` is always included.
* Filtering runs first, then sorting, then paging. `TotalCount` counts the filtered list, and `Next` keeps the filters.
* An unknown query name or field name answers `400 Bad Request`, and so does a range that breaks its rule.

## The rules to remember

* A filter only removes quotes, so adding one never brings a quote back.
* Check names against a list, so a typo gets an error and not a silent result.
* Filter first, then sort, then page. Paging before filtering gives short or empty pages.
* Keep `Id` in every partial answer, so each part of it can be tied back to its quote.

## Check yourself

```quiz
A caller asks for Status=Closed. What does the server answer?
○ 404 Not Found, because nothing matches.
→ The list exists. Nothing in it matches, and that's an empty answer.
◉ 200 OK, with an empty Quotes list.
→ Right. A filter with no matches is a valid answer, not an error.
○ 400 Bad Request, because Closed isn't a status the server knows.
→ Status is a free text filter. A value that matches nothing is an empty answer.
○ 204 No Content.
→ 204 means there's no body to send. This answer has a body, with an empty list in it.
```

```quiz
A caller sends Color=red with its request. What does the server answer?
○ 200 OK, with every quote, because the unknown name is ignored.
→ That's the silent failure the allowed list prevents. The caller would never know its filter was dropped.
○ 404 Not Found.
→ The list is there. The problem is a name in the query.
○ 500 Internal Server Error.
→ That's a server failure. An unknown name is the caller's to fix.
◉ 400 Bad Request, with an Errors message that names the parameter.
→ Right. Unknown query names are refused, and the message says which one.
```

```quiz
A caller sends fields=Amount. Which fields come back for each quote?
◉ Id and Amount only.
→ Right. Id is always included, so each amount can be tied to its quote.
○ Amount only.
→ Id is always kept, so the caller can tell which quote the amount belongs to.
○ Every field.
→ Partial responses return only the named fields, plus Id.
○ Amount and Status.
→ Status wasn't asked for, so it isn't sent.
```
