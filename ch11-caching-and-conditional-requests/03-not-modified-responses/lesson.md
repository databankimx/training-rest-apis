# Not Modified Responses

~~~paths
@all
A client that already has a copy can ask a smaller question. It sends the ETag of its copy in an `If-None-Match` header, and the server checks whether that ETag still matches the quote.

If it matches, the quote hasn't changed. The server has nothing new to send, so it answers `304 Not Modified` with no body. The client keeps the copy it already has.

If it doesn't match, the quote has changed. The server sends the whole quote with `200 OK`, along with the new ETag.

A 304 is the answer that makes caching worth the trouble. The client sends a short request, the server does a quick comparison, and no quote crosses the network.

The complete files for this lesson are in the Complete files lesson after this one.

@csharp
The quote route compares the client's ETag with the current one:

```csharp
string tag = QuoteEtag(quote);
if (Request.Headers["If-None-Match"].ToString() == tag)
{
    return StatusCode(304);
}
```

* `Request.Headers["If-None-Match"]` reads the header the client sent. When there's no header, the value is empty, the match fails, and the whole quote is sent.
* `StatusCode(304)` has no body, so the client gets only the status and the headers.

@python
The quote route makes the same comparison:

```python
tag = quote_etag(quote)
if request.headers.get("if-none-match") == tag:
    return Response(status_code=304, headers=headers)
```

* `request.headers.get` returns `None` when the header is missing, and `None` never equals a tag.
* `Response(status_code=304)` has no content, so the client receives no body.

@javascript
The quote route makes the same comparison:

```javascript
if (req.get("If-None-Match") === tag) return res.status(304).end();
```

* `req.get` reads a request header, whatever its capital letters.
* `res.status(304).end()` sends the status and the headers, and nothing else.

~~~

~~~paths
@all
## Try it

Start the server from the runner for this lesson. If a server was already running from an earlier lesson, stop it first, so the server that answers is running this lesson's code.

First send the seed quote's ETag back to the server. The server has nothing new, so it answers `HTTP/1.1 304 Not Modified`, with no body after the headers:

```pwsh
curl.exe -i -H 'If-None-Match: "2a1eaf35788b6d36"' "http://localhost:5000/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7"
```

Now send an ETag that doesn't match. The server sends the whole quote with `200 OK`:

```pwsh
curl.exe -i -H 'If-None-Match: "0000000000000000"' "http://localhost:5000/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7"
```

## Check it automatically

The check file has thirty-six tests. Three are new.

* The thirty-fourth checks that a matching ETag gets `304` with no body.
* The thirty-fifth checks that an old ETag, sent after the quote changed, gets the whole quote.
* The thirty-sixth checks that a request with no `If-None-Match` gets the whole quote.

The other thirty-three are the checks from An ETag for Each Quote. The checks add quotes when they need them, so they don't depend on how many quotes the server starts with.

@csharp
Run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 36`.

@python
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `36 passed`.

@javascript
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 36`.

~~~

---
