# An Idempotency Key on Create

~~~paths
@all
An idempotency key is a value the client picks and sends in an `Idempotency-Key` header. The client uses the same key for every attempt at the same request. The first attempt creates the quote and the server saves the answer under that key. Any later attempt with that key gets the saved answer back, and no second quote is created.

The server reads the key after it checks the body, so a request that fails validation is never saved. A saved answer has the same status, `Location` and body as the first one, so the client can't tell the replay from the original.

This step replays by key alone. It doesn't yet check that the body matches. The next step adds that check, and the reason for it is what goes wrong without it.

The complete files for this step are in the Complete files lesson after this one.

@csharp
The store holds each saved answer with its status and `Location`:

```csharp
private static readonly Dictionary<string, (int Status, object Answer, string Location)> Idempotency = new();
```

The create route checks the store before it creates anything:

```csharp
string key = Request.Headers["Idempotency-Key"].ToString();
if (key != "" && Idempotency.TryGetValue(key, out var saved))
{
    Response.Headers.Location = saved.Location;
    return StatusCode(saved.Status, saved.Answer);
}
```

* `Request.Headers["Idempotency-Key"]` is empty when the client sent no key, and the route then works as it did before.
* A saved answer goes back with its status and `Location`, and no quote is made.

@python
The store holds each saved answer:

```python
IDEMPOTENCY: dict[str, dict] = {}


def replay_answer(key: str):
    saved = IDEMPOTENCY.get(key)
    if saved is None:
        return None
    return JSONResponse(saved["answer"], status_code=saved["status"], headers=saved["headers"])
```

The create route checks for a saved answer, then saves the answer it makes:

```python
key = request.headers.get("idempotency-key")
if key is not None:
    saved = replay_answer(key)
    if saved is not None:
        return saved
...
if key is not None:
    IDEMPOTENCY[key] = {"answer": answer, "status": 201, "headers": headers}
```

* `request.headers.get` returns `None` when the client sent no key.
* The replay happens before `store.add`, so a replay never makes a quote.

@javascript
The store holds each saved answer in a `Map`:

```javascript
const idempotency = new Map();
```

The create route checks the map before it creates anything:

```javascript
const key = req.get("Idempotency-Key");
if (key !== undefined && idempotency.has(key)) {
  const replay = idempotency.get(key);
  return res.status(replay.status).set(replay.headers).json(replay.answer);
}
```

* `req.get` returns `undefined` when the client sent no key.
* The saved answer is sent back exactly as it was first sent.

Send the request above, with the header `Idempotency-Key: lesson-key-1`. Send it again. The two answers have the same `Id`, and the list's `TotalCount` goes up by one, not two.
~~~
