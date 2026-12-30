# Telling Clients How Long to Keep a Copy

~~~paths
@all
A client that reads the same quote every minute gets the whole quote every minute. Most of the time nothing has changed, so most of those answers repeat what the client already has.

The `Cache-Control` header is how the server says how long a copy stays good. `Cache-Control: max-age=60` means "you may keep this answer for 60 seconds, and you needn't ask again until then."

Sixty seconds is a choice, not a rule. A quote's terms rarely change, so a short wait saves requests without leaving a copy stale for long. Each server keeps the number in one place, so it's easy to find and change.

Nothing about the quotes changes in this lesson. The answers hold the same data as before. Only the headers are new.

The complete files for this lesson are in the Complete files lesson after this one.

@csharp
The quote route and the list route each set the header before they answer:

```csharp
Response.Headers["Cache-Control"] = "max-age=60";
```

* `Response.Headers` holds the headers the server sends with an answer.
* The header is set at the top of the list route, so every answer from that route carries it.

@python
The quote route passes the header to its answer. The list route passes the same header in both of its answers:

```python
CACHE_HEADERS = {"Cache-Control": "max-age=60"}
return JSONResponse(envelope(request_id, **quote), headers=CACHE_HEADERS)
```

* `headers` is a dictionary of extra headers for the answer.
* The dictionary is defined once, near the top of the file, so the number is in one place.

@javascript
Both routes set the header before they answer:

```javascript
const CACHE_HEADERS = { "Cache-Control": "max-age=60" };
res.set(CACHE_HEADERS);
```

* `res.set` adds headers to the answer.
* The constant sits near the top of the file, so the number is in one place.

~~~

~~~paths
@all
## Try it

Start the server from the runner for this lesson. If a server was already running from an earlier lesson, stop it first, so the server that answers is running this lesson's code.

Ask for one quote, and show the headers as well as the body. Look for a `Cache-Control` line that says `max-age=60`. Some servers print the header name in lowercase, so the letters may differ:

```pwsh
curl.exe -i "http://localhost:5000/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7"
```

The body is the same quote as before. Only the headers are new.

## Check it automatically

The check file has thirty tests. Two are new.

* The twenty-ninth checks that a quote answer says `max-age=60`.
* The thirtieth checks that a list answer says `max-age=60`.

The other twenty-eight are the checks from Partial Responses. The checks add quotes when they need them, so they don't depend on how many quotes the server starts with.

@csharp
Run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 30`.

@python
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `30 passed`.

@javascript
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 30`.

~~~

---
