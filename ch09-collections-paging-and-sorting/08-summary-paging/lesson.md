# Summary: Paging

## What the list does now

* `GET /loan-quotes` answers with a list of quotes in Id order, unless `sort` names another field.
* `sort` takes `Id`, `Amount`, `AnnualRate`, `TermMonths`, or `MonthlyPayment`, and a leading minus sign reverses it. Any other name answers `400 Bad Request`.
* `page` and `pageSize` pick an offset page. A missing `pageSize` uses 10. A `pageSize` above 100 answers `400 Bad Request`.
* Every answer carries `TotalCount`, the number of quotes in all. An offset answer also carries `Page` and `PageSize`.
* `Next` holds the address of the following page, and it keeps the sort and the page size. On the last page, `Next` is `null`.
* `after` with a quote Id picks a cursor page, in Id order. A cursor answer has `Page` set to `null`, and its `Next` continues from the last quote on the page.
* `after` can't be combined with `page`, and it can't be combined with a `sort` other than `Id`. Either combination answers `400 Bad Request`.

## The rules to remember

* A page is only meaningful if the order stays the same, so every tie is broken by Id.
* Offset paging counts positions, so a change to the list can move quotes between pages. A cursor names a quote, so it stays put.
* Set a largest size, and refuse anything above it with `400 Bad Request`. Say which rule the value broke. Don't quietly change it.
* Send `page` or `after`, never both.
* A caller follows `Next` rather than building the address.

## What a real server would change

* This server keeps the quotes in memory and sorts the whole list on every request. A database does the sorting and paging for you. An index on the sort field lets it skip ahead without reading every row.
* Counting every row on every request can be slow in a large table. Many servers keep the count, or report an estimate and say so.
* The tie-break by Id matters in a database too. Without it, rows with the same amount can come back in any order, and pages can overlap or skip rows.
* Offset paging lets a caller jump to any page, but it gets slower deep into a large table. Cursor paging stays fast and stable, but the caller can only move from one page to the next.

## Check yourself

```quiz
A list holds 25 quotes, and the page size is 10. What does GET /loan-quotes?page=3&pageSize=10 answer?
○ Ten quotes, the same as page 1.
→ Page 1 holds the first ten. Page 3 starts 20 places in.
◉ Five quotes, with Page 3, PageSize 10, TotalCount 25, and Next set to null.
→ Right. Page 3 holds quotes 21 to 25, and there is no page after it.
○ 404 Not Found, because the list only goes up to page 2.
→ Page 3 exists. It's the last page, and the server answers it.
○ Ten quotes, with Next pointing to page 4.
→ Page 3 is the last page, so there's no page 4 to point to.
```

```quiz
A caller asks for GET /loan-quotes?pageSize=500, and the largest size is 100. What does the server answer?
○ 404 Not Found, because the page size doesn't exist.
→ The number the caller sent is the problem, not a missing page.
○ 200 OK, with 100 quotes.
→ Quietly capping the size hides the mistake. This server refuses the request instead.
○ 500 Internal Server Error.
→ That's a server failure. A bad number is the caller's to fix.
◉ 400 Bad Request, with an Errors message that names the range.
→ Right. A value above the largest size is refused, and the message says what the limit is.
```

```quiz
A caller reads page 2 with offset paging, and then a new quote is added at the front of the list. What can happen on the next request for page 3?
○ Nothing. Offsets always point to the same quotes.
→ An offset is a position, and the position of every quote moved.
○ The server answers 409 Conflict.
→ Nothing is wrong with the request, so there's no conflict.
◉ A quote the caller already saw can appear again on the next page.
→ Right. Every quote moved down one place, so the page boundary moved too.
○ The server adds the new quote to every page the caller has already read.
→ The server answers each request from the list as it is now. It doesn't go back to earlier pages.
```
