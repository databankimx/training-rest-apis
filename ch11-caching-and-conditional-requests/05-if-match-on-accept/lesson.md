# If-Match on Accept

~~~paths
@all
Caching helps reads. Writes need something else. Suppose one client reads a quote and sees it `Open`. While it's still thinking, another client accepts the quote. If the first client accepts too, the server has no way to tell that the quote changed underneath it. A plain `409 Conflict` says the quote is already accepted, but it doesn't say the first client was looking at an old version.

`If-Match` closes that gap. The client sends the ETag it last saw. If the quote's ETag is different now, the server answers `412 Precondition Failed` and accepts nothing. A request with no `If-Match` header works the same as before.

The server checks in this order: the quote must exist (404), its ETag must match if one was sent (412), and it must not already be accepted (409). The order matters. A client with an old ETag gets the 412 it needs to read the quote again, not a 409 that hides the change.

An accept also changes the quote, so the answer to it must not be reused from a cache. The accept answer says `Cache-Control: no-cache`, which tells every client to ask the server again.

The complete files for this lesson are in the Complete files lesson after this one.

@csharp
The accept route checks the header after it finds the quote, and before it checks for an earlier accept:

```csharp
string ifMatch = Request.Headers["If-Match"].ToString();
if (ifMatch != "" && ifMatch != QuoteEtag(quote))
{
    return Rejected(412, requestId, new List<string> { "The quote has changed since you last read it." });
}
```

* An empty `ifMatch` means the client didn't send the header, so the check is skipped.
* `Rejected` sends the usual error shape, here with status 412.

@python
The accept route compares the header with the quote's current ETag:

```python
tag = request.headers.get("if-match")
if tag is not None and tag != quote_etag(quote):
    return rejected(412, request_id, ["The quote has changed since you last read it."])
```

* `request.headers.get("if-match")` returns `None` when the header is missing, and the check is skipped.

@javascript
The accept route makes the same check:

```javascript
const tag = req.get("If-Match");
if (tag !== undefined && tag !== quoteEtag(quote)) return rejected(res, 412, requestId, ["The quote has changed since you last read it."]);
```

* `req.get` returns `undefined` when the header is missing, which is the test for "no header".

~~~

~~~paths
@all
## Try it

Start the server from the runner for this lesson. If a server was already running from an earlier lesson, stop it first, so the server that answers is running this lesson's code.

Accept the seed quote, and say which version you read by sending its ETag. The first accept answers `HTTP/1.1 200 OK`, and its headers include `Cache-Control: no-cache`:

```pwsh
curl.exe -i -X POST -H 'If-Match: "2a1eaf35788b6d36"' "http://localhost:5000/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7/acceptance"
```

Send the same request again. The quote changed when it was accepted, so its ETag is different now. The answer is `HTTP/1.1 412 Precondition Failed`, not `409 Conflict`:

```pwsh
curl.exe -i -X POST -H 'If-Match: "2a1eaf35788b6d36"' "http://localhost:5000/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7/acceptance"
```

Last, send an accept with no `If-Match` header. The quote is already accepted, so the answer is `409 Conflict`:

```pwsh
curl.exe -i -X POST "http://localhost:5000/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7/acceptance"
```

## Check it automatically

The check file has forty-three tests. Four are new.

* The fortieth checks that an accept with the current ETag succeeds.
* The forty-first checks that a stale ETag gets `412`, not `409`, even on an accepted quote.
* The forty-second checks that a second accept with no ETag still gets `409`.
* The forty-third checks that an accept answer says `Cache-Control: no-cache`.

The other thirty-nine are the checks from ETags on the List. The checks add quotes when they need them, so they don't depend on how many quotes the server starts with.

@csharp
Run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 43`.

@python
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `43 passed`.

@javascript
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 43`.

~~~

---
