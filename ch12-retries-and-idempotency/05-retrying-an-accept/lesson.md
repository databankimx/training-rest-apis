# Retrying an Accept

~~~paths
@all
An accept is a `POST` too, so it has the same problem as a create. The client sends the accept, and the answer is lost on the way back. The client doesn't know whether the quote was accepted, so it sends the accept again.

Without a key, the retry gets `409 Conflict`, because the first accept already changed the quote. The client reads that as a failure, but the accept worked. A key fixes this. The first accept saves its `200 OK` under the key, and a retry with the same key gets that saved answer back.

The replay check runs before the other checks on an accept. By the time a retry arrives, the quote has changed, so its ETag is different and it is already accepted. If the replay ran after those checks, the retry would fail for reasons that came from its own first attempt. Running the replay first means a retry always gets the original answer.

The saved accept is tied to its quote as well as to its key. The server saves each accept under the quote's `Id` and the key together. The same key sent with a different quote isn't a replay, so it doesn't return the wrong quote.

@csharp
The accept route looks for a saved answer before it looks up the quote:

```csharp
if (SavedAnswers.TryGetValue(AcceptKey(id, key), out var saved))
{
    Response.Headers["Cache-Control"] = "no-cache";
    return StatusCode(saved.Status, saved.Body);
}
```

* `AcceptKey` joins the quote's `Id` and the key into one name, so the saved answer belongs to that quote only.
* The replay sends `Cache-Control: no-cache` too, the same as the first answer.

@python
The accept route checks for a saved answer before it looks up the quote:

```python
saved = SAVED_ANSWERS.get(accept_key(quote_id, key))
if saved is not None:
    return JSONResponse(saved["Body"], status_code=saved["Status"], headers=saved["Headers"])
```

* `accept_key` joins the quote's `Id` and the key into one name, so the saved answer belongs to that quote only.
* The saved headers include `Cache-Control: no-cache`, so the replay has it too.

@javascript
The accept route checks for a saved answer before it looks up the quote:

```javascript
const saved = SAVED_ANSWERS.get(acceptKey(req.params.id, key));
if (saved) return res.status(saved.status).set(saved.headers).json(saved.body);
```

* `acceptKey` joins the quote's `Id` and the key into one name, so the saved answer belongs to that quote only.
* The saved headers include `Cache-Control: no-cache`, so the replay has it too.

~~~

~~~paths
@all
## Try it

Start the server from the runner for this lesson. Accept the seed quote with the key `demo-accept-1`. The answer is `HTTP/1.1 200 OK`, and its headers include `Cache-Control: no-cache`:

```pwsh
curl.exe -i -X POST "http://localhost:5000/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7/acceptance" -H "Idempotency-Key: demo-accept-1"
```

Send the same accept with the same key again. The quote is already accepted, but the answer is `HTTP/1.1 200 OK` with the same body as before:

```pwsh
curl.exe -i -X POST "http://localhost:5000/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7/acceptance" -H "Idempotency-Key: demo-accept-1"
```

Last, send an accept with no key. The answer is `HTTP/1.1 409 Conflict`, because nothing ties this request to the first accept:

```pwsh
curl.exe -i -X POST "http://localhost:5000/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7/acceptance"
```

## Check it automatically

The check file has fifty-five tests. Three are new.

* The fifty-third checks that a retry of an accept gets the original `200`, with the same body and `Cache-Control: no-cache`.
* The fifty-fourth checks that a plain accept after a keyed accept still answers `409`, while the keyed retry answers `200`.
* The fifty-fifth checks that a retry with a stale ETag still gets the original `200`.

The other fifty-two are the checks from Too Many Requests, with Retry-After and the chapter before it. The checks add quotes when they need them, so they don't depend on how many quotes the server starts with.

@csharp
Run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 55`.

@python
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `55 passed`.

@javascript
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 55`.

~~~
