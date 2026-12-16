# Summary: Paging

## What the server does now

* `GET /loan-quotes` answers with a list of quotes in Id order, unless `sort` names another field.
* `sort` takes `Id`, `Amount`, `AnnualRate`, `TermMonths`, or `MonthlyPayment`, and a minus sign reverses it. Any other field answers `400`.
* A `page` and `pageSize` pick an offset page, with a page, page size, and total count. A missing `pageSize` uses 10, and a value above 100 answers `400`.
* Each offset page names the next one in `Next`, and in a `Link` header. The last page has no next.
* An `after` with a quote Id picks a cursor page, and `NextCursor` names the last quote on the page.

## The rules to remember

* A page is only meaningful if the order stays the same, so every tie is broken by Id.
* Offset paging counts positions, so a change to the list can move quotes between pages. Cursor paging names a quote, so it stays put.
* Refuse a bad value with `400 Bad Request`, and say which rule it broke. Don't quietly change it.
* Send `page` or `after`, never both.

## Check yourself

```quiz
A list holds 25 quotes, and the page size is 10. What does page 3 answer?
○ Ten quotes, the same as page 1.
→ Page 1 starts at the first quote. Page 3 starts 20 places in.
○ Two quotes, the last two.
→ Page 3 holds the 21st to the 25th quote, so that's five.
○ 404 Not Found, because the list only goes up to page 2.
→ Page 3 exists. It's the last page, and the server answers it.
◉ Five quotes, the last five, with Next set to null.
→ Right. Page 3 holds quotes 21 to 25, and there is no page after it.
```

```quiz
A caller asks for a page size of 500, and the maximum is 100. What does the server answer?
◉ 400 Bad Request, with an Errors message that names the maximum.
→ Right. A value above the maximum is refused, and the message says what the limit is.
○ 404 Not Found, because the page size doesn't exist.
→ The page exists. The number the caller sent is the problem.
○ 500 Internal Server Error.
→ That's a server failure. A bad number is the caller's to fix.
○ 204 No Content.
→ 204 means the request worked and there's nothing to send back. Here the request was refused.
```

```quiz
A caller reads page 2 with offset paging, and a new quote is added at the front of the list. What can happen on the next request?
○ Nothing. Offsets always point to the same quotes.
→ The offset is a position, and the position of every quote moved.
○ The server answers 409 Conflict.
→ Nothing is wrong with the request, so there's no conflict.
◉ A quote the caller already saw can appear again on the next page.
→ Right. Every quote moved down one place, so the page boundary has moved too.
○ The server adds the new quote to every page the caller has already read.
→ The server answers each request from the list as it is now. It doesn't go back to earlier pages.
```
