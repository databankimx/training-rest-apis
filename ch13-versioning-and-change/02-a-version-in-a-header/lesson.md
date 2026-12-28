# A Version in a Header

~~~paths
@all
A version in the address is easy to see, but it changes the address. Some APIs keep one address and let the caller name the version in a header. The quote API does that too. The `API-Version` header picks the version on the plain `/loan-quotes` routes. Without the header, the server uses version 1, so existing callers keep working.

When both an address version and a header are present, the address wins. It's the more specific of the two, and the checks at the end of this lesson show that.

A header that changes the answer needs one more thing. A cache, such as a shared proxy, stores answers by address. If it keeps a version 1 answer for `/loan-quotes/{id}`, it could hand that answer to a caller who asked for version 2. The `Vary` header prevents that. It names the request header the answer depends on, so a cache keeps a separate copy for each value of that header.

@csharp
The middleware reads the header when the address has no version, and it answers with a `Vary` header:

```csharp
var header = context.Request.Headers["API-Version"].ToString();
context.Items["ApiVersion"] = header is "1" or "2" ? header : "1";
context.Response.Headers["Vary"] = "API-Version";
```

* A header that isn't `1` or `2` falls back to version 1, for now.
* `Vary` is set before the request continues, so every answer carries it.

@python
The middleware reads the header when the address has no version, and it adds a `Vary` header to the answer:

```python
header = request.headers.get("api-version")
version = header if header in ("1", "2") else "1"
response.headers["Vary"] = "API-Version"
```

* A header that isn't `1` or `2` falls back to version 1, for now.
* `Vary` is added to the answer after the route has run, so every answer carries it.

@javascript
The middleware reads the header when the address has no version, and it adds a `Vary` header to the answer:

```javascript
const header = req.get("API-Version");
res.locals.apiVersion = header === "1" || header === "2" ? header : "1";
res.set("Vary", "API-Version");
```

* A header that isn't `1` or `2` falls back to version 1, for now.
* `res.set` adds the header before the route runs, so every answer carries it.

~~~

~~~paths
@all
## Try it

Start the server from the runner for this lesson. Read the seed quote with the header and no version in the address. The answer is `HTTP/1.1 200 OK`, and its headers include `Vary: API-Version`:

```pwsh
curl.exe -i http://localhost:5000/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7 -H "API-Version: 2"
```

Now put a version in the address and send the header too. The answer is still `HTTP/1.1 200 OK`. The address decides, so the header has no effect:

```pwsh
curl.exe -i http://localhost:5000/v1/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7 -H "API-Version: 2"
```

## Check it automatically

The check file has sixty-one tests. Three are new.

* The fifty-ninth checks that a header picks version two for a quote read.
* The sixtieth checks that the answer says it depends on the header with `Vary: API-Version`.
* The sixty-first checks that a version in the address wins over the header.

The other fifty-eight are the checks from A Version in the URL and the chapters before it. The checks add quotes when they need them, so they don't depend on how many quotes the server starts with.

@csharp
Run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 61`.

@python
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `61 passed`.

@javascript
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 61`.

~~~
