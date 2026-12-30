# Summary: Caching and Conditional Requests

## What the server does now

* A quote answer and a list answer carry `Cache-Control: max-age=60`, which says how long a client may keep its copy.
* A quote answer carries an `ETag`, a 16-character fingerprint of the quote's fields in quotation marks. A list answer carries an `ETag` of its own, a fingerprint of the whole answer.
* A `GET` with an `If-None-Match` that matches the current ETag answers `304 Not Modified` with no body.
* An accept with an `If-Match` that doesn't match the quote's current ETag answers `412 Precondition Failed`, and accepts nothing.
* The accept checks run in order: the quote must exist (404), its ETag must match if one was sent (412), and it must not already be accepted (409).
* An accept answer carries `Cache-Control: no-cache`, so a client asks the server again before it reuses that answer.

## The rules to remember

* An ETag changes when the content changes, and that's the only thing that should change it.
* A client only compares an ETag with the server that gave it.
* A 304 has no body, so the client must keep the copy it already has.
* A cache is a promise by the server. Set `max-age` to a time you're willing to keep a stale copy for.
* Check the quote exists before you compare its ETag, and compare the ETag before you refuse for a state change.

## What a real server would change

* Browsers, proxies, and content delivery networks cache answers too. They read the same headers, so a correct `Cache-Control` helps every cache between the client and the server.
* A database usually keeps a version number or a last-changed time on each row. The server can build the ETag from that, so it doesn't need to read the fields and hash them on every request.
* A real server would also check `If-Match` on `PUT` and `DELETE`, so a client can't overwrite or delete a change it hasn't seen.
* `Vary` tells caches which request headers change the answer, so a cache doesn't hand out one client's answer to another.
* Large answers can be compressed, and an ETag must then describe the compressed form too.

## Check yourself

```quiz
A client sends If-None-Match with the current ETag of a quote. What does the server answer?
○ 200 OK, with the whole quote and a new ETag.
→ The ETag still matches, so the server has nothing new to send.
○ 412 Precondition Failed.
→ A 412 is for an If-Match that doesn't match. This header is If-None-Match, and it does match.
◉ 304 Not Modified, with no body.
→ Right. The client keeps its copy, and nothing crosses the network.
○ 404 Not Found.
→ The quote exists, so there's nothing missing.
```

```quiz
A client sends an accept with an If-Match ETag that was current before someone else accepted the quote. What does the server answer?
◉ 412 Precondition Failed, and the quote stays as it is.
→ Right. The quote changed, so the client must read it again before it accepts.
○ 409 Conflict, because the quote is already accepted.
→ The 412 check runs first. The 409 would hide the change from a client that read an old version.
○ 200 OK, because the accept succeeds.
→ The accept only goes through when the quote is still the version the client read.
○ 304 Not Modified.
→ 304 is only for GET requests with If-None-Match.
```

```quiz
Why does the accept answer say Cache-Control: no-cache?
○ So that the server can skip the quote's ETag check.
→ The ETag check runs whatever the cache header says.
◉ Because an accept changes the quote, so a copy of its answer shouldn't be reused without asking.
→ Right. The client should check with the server before it uses the answer again.
○ Because accepts can't be cached by any server.
→ Any cache can store an answer unless the answer says not to. no-cache asks clients to check first.
○ So that the answer is smaller.
→ Cache headers don't change the size of the body.
```
