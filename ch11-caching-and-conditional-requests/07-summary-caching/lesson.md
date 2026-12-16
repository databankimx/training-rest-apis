# Summary: Caching and Conditional Requests

## What the server does now

* Quote reads and list reads send `Cache-Control: max-age=60`, so a client may keep a copy for a minute.
* Each quote has an `ETag` built from its fields, and each list has an `ETag` built from its answer.
* A matching `If-None-Match` on a read answers `304 Not Modified` with no body.
* An accept with `If-Match` goes through only when the ETag still matches, and otherwise answers `412 Precondition Failed`.
* An accept without `If-Match` works as it did before.

## The rules to remember

* `max-age` is a promise about time. The ETag says whether a copy is still the right one.
* An ETag has to change whenever a field a client can see changes.
* Check the ETag on writes. A cache can be stale, and `If-Match` keeps a stale copy from changing the data.
* The order of checks matters. Find the resource first (404), then check the ETag (412), then check the business rules (409).

## Check yourself

```quiz
A client sends If-None-Match with the current ETag for a quote. What does the server answer?
○ 200 OK, with the whole quote, because the client asked for it.
→ That's the answer when the ETag doesn't match. A matching one skips the body.
○ 201 Created, with a Location header.
→ Created is for new things. Nothing new was created here.
◉ 304 Not Modified, with no body.
→ Right. The client's copy is current, so the server says so and sends nothing more.
○ 412 Precondition Failed.
→ 412 is for If-Match on a write that doesn't match. If-None-Match on a read gets a 304.
```

```quiz
A client accepts a quote with If-Match set to an ETag it read earlier. Someone accepted the quote after that read. What does the server answer?
◉ 412 Precondition Failed, because the ETag no longer matches the quote.
→ Right. The change is exactly what this check is for.
○ 409 Conflict, because the quote is already accepted.
→ The 409 is the answer when no If-Match was sent. The ETag check runs first, so the client hears about the change.
○ 304 Not Modified, because nothing new was sent.
→ 304 is only for reads with If-None-Match.
○ 200 OK, because the accept was already done.
→ Nothing is replayed. The server doesn't answer 200 for an accept that didn't happen this time.
```

```quiz
Why does the seed quote have the same ETag in all three servers?
○ Because the servers share one database for their ETags.
→ The servers don't share storage. Each one builds the same text and hashes it.
◉ Because each server builds the fingerprint from the same fields, written with the same decimal places.
→ Right. Matching text gives matching hashes. The number formats are the part that's easy to get wrong.
○ Because an ETag is the same for every quote, whatever its fields.
→ No. A changed field gives a different ETag, which is the whole point.
○ Because 2a1eaf35788b6d36 is a default value the servers use.
→ There's no default. The value comes from hashing the quote's fields.
```
