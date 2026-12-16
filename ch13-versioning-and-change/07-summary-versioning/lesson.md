# Summary: Versioning and Change

## What the server does now

* The list, create and read routes answer under `/v1/` and `/v2/`, and under the unversioned paths for version 1.
* A version comes from the URL first, then from the `Api-Version` header, and version 1 is the default.
* A quote answer has `TotalPaid` in every version, because adding a field is safe.
* Version 2 calls `MonthlyPayment` `Payment`. Version 1 keeps the old name.
* A header value the server doesn't have answers `400`. A URL and a header that disagree answer `400`. A path with no route answers `404`.

## The rules to remember

* A new field is safe to add, because callers that don't read it aren't affected.
* A rename, a removal, or a change in meaning breaks callers, so it goes into a new version.
* Choose one way to say the version. A path is easy to see, and a header keeps the URL stable.
* When a URL and a header disagree, refuse the request. Don't guess.
* Send `Vary` on any answer whose body depends on the version, so caches keep the versions apart.
* Retire an old version on a date you announce. This chapter kept the unversioned paths so the earlier lessons still run. A real API would announce a removal date before it removed them.

## Check yourself

```quiz
Which change is safe to ship without a new version?
○ Renaming MonthlyPayment to Payment.
→ A rename breaks any caller that reads the old name, so it needs a new version.
○ Removing the Status field from every answer.
→ A removed field breaks callers that read it, so it needs a new version.
◉ Adding TotalPaid to every answer.
→ Right. A caller that doesn't read the new field never notices it.
○ Changing what AnnualRate means from a percentage to a decimal.
→ A change in meaning breaks callers even when the name stays the same.
```

```quiz
A client sends /v2/loan-quotes with the header Api-Version: 1. What does the server answer?
○ 200 OK, using version 2 because the URL is more specific.
→ The server refuses the mismatch instead of picking one, so this isn't the answer.
○ 200 OK, using version 1 because the header is more specific.
→ The server won't guess which version the caller meant, so it refuses the request.
○ 404 Not Found, because the path and header don't match.
→ A 404 means the route doesn't exist. This route exists, so the answer comes from the mismatch rule.
◉ 400 Bad Request, with a message that the URL and the header must match.
→ Right. The two names disagree, so the server refuses and says what to fix.
```

```quiz
A client calls /v3/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7. What does the server answer?
◉ 404 Not Found, because no route exists for version 3.
→ Right. No route was matched, so the server has no quote answer to give.
○ 400 Bad Request, because the version is unsupported.
→ That's the answer for an unsupported header value. A path with no route gets 404.
○ 200 OK, using version 2 as the closest match.
→ The server doesn't guess a nearby version.
○ 410 Gone, because version 3 was retired.
→ Nothing in this server marks version 3 as retired, so there's no route to answer for it.
```
