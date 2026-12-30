# Summary: Versioning and Change

## What the server does now

* A version comes from the URL first, such as `/v1/loan-quotes` or `/v2/loan-quotes`. With no version in the URL, the `API-Version` header picks one. Version 1 is the default.
* A version in the URL wins over the header. A header value other than `1` or `2` answers `400`. A URL version the server doesn't have answers `404`, and the message names the versions that exist.
* Every quote answer has `TotalPaid` in every version, because adding a field is safe.
* Version 2 calls `MonthlyPayment` `PaymentAmount`. `fields` uses the names of the version it's asked through. `sort` still uses the stored name `MonthlyPayment`.
* Each version has its own ETag for the same quote, and every response carries `Vary: API-Version`.

## The rules to remember

* A new field is safe to add, because callers that don't read it aren't affected.
* A rename, a removal, or a change in meaning breaks callers, so it goes into a new version.
* The version in the address wins over the header, so a caller can always see which version it asked for.
* Refuse a version the server doesn't have. Don't answer with a different one.
* Send `Vary` on any answer whose body depends on the version, and give each version its own ETag, so caches and conditional reads keep the versions apart.
* Retire an old version on a date you announce. A real API would announce a removal date before it removed a version.

## Check yourself

```quiz
Which change is safe to ship without a new version?
○ Renaming MonthlyPayment to PaymentAmount in place.
→ A rename breaks any caller that reads the old name, so it needs a new version.
○ Removing the Status field from every answer.
→ A removed field breaks callers that read it, so it needs a new version.
◉ Adding TotalPaid to every answer.
→ Right. A caller that doesn't read the new field never notices it.
○ Changing what AnnualRate means from a percentage to a decimal.
→ A change in meaning breaks callers even when the name stays the same.
```

```quiz
A client calls /v1/loan-quotes and sends the header API-Version: 2. Which version answers?
○ Version 2, because the header is more specific than the address.
→ The address wins over the header, so the header is ignored here.
◉ Version 1, because the version in the address wins over the header.
→ Right. The address names the version for this request, so the header doesn't change the answer.
○ A 400 Bad Request, because the URL and the header disagree.
→ The server doesn't refuse a disagreement. The address simply wins.
○ A 404 Not Found, because the header and the address don't match.
→ A 404 means a route or version doesn't exist. Both of these exist, so the address wins.
```

```quiz
A client calls /v3/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7. What does the server answer?
○ 200 OK, using version 2 as the closest match.
→ The server doesn't guess a nearby version.
○ 400 Bad Request, because the version is unsupported.
→ That's the answer for an unsupported header value. An unknown version in the address gets 404.
○ 410 Gone, because version 3 was retired.
→ Nothing in this server marks version 3 as retired, so there's no version to answer for it.
◉ 404 Not Found, with a message that names version 1 and version 2.
→ Right. The server refuses a version it doesn't have, and the message says which versions exist.
```
