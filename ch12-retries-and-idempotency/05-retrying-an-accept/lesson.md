# Retrying an Accept

~~~paths
@all
An accept has the same problem as a create. The client sends the accept, the server accepts the quote, and the response is lost. The client retries and gets `409 Conflict`, "already accepted." The client can't tell whether its first accept worked, and a `409` is an answer that looks like a failure.

With a key, the retry gets the original `201 Created` back, with the same `AcceptedAt` time. The replay check runs before every other check on the accept. The quote has changed since the first accept, so its ETag has changed too. If the replay ran after the `If-Match` check, a perfectly good retry would fail with `412 Precondition Failed`. Running it first means the retry gets the answer the first request got.

A key reused on a different quote is refused with `422`, using the same fingerprint check as creates. The fingerprint for an accept is the quote's `Id`.

The complete files for this step are in the Complete files lesson after this one.

@csharp
The accept route checks the key before it looks at the quote:

```csharp
string key = Request.Headers["Idempotency-Key"].ToString();
string fingerprint = "accept:" + id;
if (key != "" && Idempotency.TryGetValue(key, out var saved))
{
    if (saved.Fingerprint != fingerprint)
    {
        return Rejected(422, requestId, new List<string> { "This Idempotency-Key was used with a different request." });
    }
    Response.Headers.Location = saved.Location;
    return StatusCode(saved.Status, saved.Answer);
}
```

* The fingerprint is `accept:` plus the quote's `Id`, so a key from a create can't be used on an accept.
* The check comes before the 404, the 412 and the 409 checks, for the reason in the lesson above.

@python
The accept route checks for a saved answer before the quote lookup:

```python
key = request.headers.get("idempotency-key")
fingerprint = f"accept:{quote_id}"
if key is not None:
    saved = replay_answer(key, fingerprint)
    if saved is not None:
        return saved
quote = store.find(quote_id)
```

* The accept route saves its answer the same way the create route does, under the same key table.

@javascript
The accept route makes the same check first:

```javascript
const key = req.get("Idempotency-Key");
const fingerprint = `accept:${quoteId}`;
if (key !== undefined && idempotency.has(key)) {
  const replay = idempotency.get(key);
  if (replay.fingerprint !== fingerprint) return rejected(res, 422, requestId, ["This Idempotency-Key was used with a different request."]);
  return res.status(replay.status).set(replay.headers).json(replay.answer);
}
```

* The replay is sent with the status it was first given, so a retry gets `201`.

Send an accept for the seed quote with the headers `Idempotency-Key: lesson-accept-1` and `If-Match: "2a1eaf35788b6d36"`. The first answer is `201 Created`. Send it again with the same headers. The second answer is also `201 Created`, with the same `AcceptedAt`, and not `412`. To start from the seed data again, stop the server and start the lesson again.
~~~
