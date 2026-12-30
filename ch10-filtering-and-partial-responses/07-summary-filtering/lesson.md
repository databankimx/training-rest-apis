# Summary: Filtering and Partial Responses

## What the list does now

* `GET /loan-quotes` takes four filters: `Status`, which must be `Open` or `Accepted`; `TermMonths`, which must be a whole number; `AmountMin`, and `AmountMax`, which must be numbers.
* `AmountMin` and `AmountMax` are inclusive, so a quote at exactly the bound is kept. A minimum above the maximum answers `400 Bad Request`.
* Filters combine with AND. A filter with no matches answers `200 OK` with an empty `Quotes` list and a `TotalCount` of 0.
* `fields` names the fields each quote shows in the list, such as `fields=Amount,Status`. `Id` is always included, and an unknown or blank `fields` value answers `400 Bad Request`.
* The list runs in one order: filter, then sort, then page. `TotalCount` counts the matches, and `Next` keeps the filters, the sort, the page size, and the `fields` value.
* An unknown query name answers `400 Bad Request` and names the parameter.
* The single-quote route still answers with every field.

## The rules to remember

* A filter only removes quotes, so adding one can never bring a quote back.
* Check names against a list, so a typo gets an error and not a silent result.
* Filter first, then sort, then page. Paging before filtering gives short or empty pages, and a `TotalCount` that counts only the page.
* Keep `Id` in every partial answer, so each value can be tied back to its quote.
* Refuse a range that can't match anything, so the caller learns about the mistake.

## What a real server would change

* This server keeps the quotes in memory and filters the whole list on every request. A database filters with a `WHERE` clause, so it reads only the matching rows.
* An index on a filter column lets the database find matches without reading every row. Without one, a filter on a large table is a full scan.
* A database can select only the named columns, so `fields` can cut the data at the source, not after the rows are loaded.
* A cursor works with filters only if the filter and the Id order use the same index. Otherwise the database has to scan to find the next page.
* Filters that accept free text need care. Matching a name or a note can be slow, and it can match more than the caller meant.

## Check yourself

```quiz
A caller asks for AmountMin=500000, and no quote is that large. What does the server answer?
○ 404 Not Found, because no quote matches.
→ The list exists, and it just has no matches in that range.
◉ 200 OK, with an empty Quotes list and TotalCount set to 0.
→ Right. A filter with no matches is a valid answer, not an error.
○ 400 Bad Request, because no quote is that large.
→ A number the server can read is valid, even when no quote matches it.
○ 204 No Content.
→ 204 means there's no body. This answer has a body, with an empty list in it.
```

```quiz
A caller sends Color=red with its request. What does the server answer?
◉ 400 Bad Request, with an Errors message that names the parameter.
→ Right. Unknown query names are refused, and the message says which one.
○ 200 OK, with every quote, because the unknown name is ignored.
→ That's the silent failure the allowed list prevents. The caller would never know its filter was dropped.
○ 404 Not Found.
→ The list is there. The problem is a name in the query.
○ 500 Internal Server Error.
→ That's a server failure. An unknown name is the caller's to fix.
```

```quiz
A caller sends fields=Amount. Which fields come back for each quote?
○ Amount only.
→ Id is always kept, so the caller can tell which quote each amount belongs to.
○ Every field.
→ Partial responses return only the named fields, plus Id.
○ Amount and Status.
→ Status wasn't asked for, so it isn't sent.
◉ Id and Amount only.
→ Right. Id is always included, so each amount can be tied to its quote.
```
