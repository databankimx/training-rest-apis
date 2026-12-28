# Summary: Retries and Idempotency

## What the server does now

* A create or an accept with an `Idempotency-Key` saves its answer under that key, and a retry with the same key gets the saved answer back.
* A reused key whose request differs from the first one answers `422 Unprocessable Entity`.
* Each client may make 20 creates in any 60-second window, and the `CREATE_LIMIT` environment variable changes the 20. A client is named by its `X-Client-Id` header. Past its limit, the server answers `429 Too Many Requests` with a `Retry-After` header in seconds.
* Replays are checked before the limit and before the ETag check, so a retry is never refused for a reason that doesn't apply to it.

## The rules to remember

* `POST` isn't safe to repeat by default. A key makes a repeat safe, because the server can tell it's the same request.
* A key has to match its request. Check the body, or the fingerprint, before replaying an answer.
* Replays create nothing, so they don't count against a limit.
* `429` and `503` both mean "try again later." `Retry-After` says when. The server in this chapter sends `429`. A `503` means the server is unavailable, such as during a restart, and it can carry `Retry-After` too.
* Keys are kept in memory, so they're lost on restart and never expire. A real API would expire them after a set time.

## Check yourself

```quiz
A client's POST times out, and it doesn't know whether the quote was created. What should it do?
○ Send a new request with a new key, so the server treats it as new.
→ A new key is a new request, so the server may create a second quote.
◉ Send the same request again with the same Idempotency-Key.
→ Right. The server returns the saved answer for that key, and no second quote is made.
○ Send the same request again with no key.
→ Without a key, the server has nothing to match, so it creates a second quote.
○ Give up, since POST can't be retried.
→ POST can be retried safely with a key. Giving up might leave a quote the client never saw.
```

```quiz
A reused key arrives with a different body. What does the server answer?
○ 201 Created, with the quote from the first request.
→ That's the silent replay the fingerprint check prevents. The client would think its new request succeeded.
○ 201 Created, with a new quote for the new body.
→ That ignores the key. The key already belongs to another request.
○ 409 Conflict.
→ A 409 is for a state conflict, such as an accepted quote. This is a key that doesn't match its request.
◉ 422 Unprocessable Entity, with a message that the key was used with a different request.
→ Right. The request can't be done as sent, and the message says why.
```

```quiz
Why does the server check for a replay before it applies the rate limit?
◉ A replay creates nothing, so it shouldn't count against the limit or be refused by it.
→ Right. A retry that already has an answer is no new work, and refusing it would be a false "wait."
○ A 429 can't carry a Retry-After header on a replay.
→ It can, but a replay shouldn't be refused in the first place.
○ Keys expire before the limit applies, so replays are rare.
→ Keys in this chapter never expire. The order is about the work, not the expiry.
○ The rate limit applies only to accepts, not creates.
→ The limit in this chapter applies to creates.
```
