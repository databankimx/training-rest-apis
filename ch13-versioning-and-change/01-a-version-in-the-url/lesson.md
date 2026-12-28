# A Version in the URL

~~~paths
@all
Every API reaches a point where a field has to change. A caller that depends on the old name breaks, and the caller's owner may not hear about it until something fails. A version gives the two groups separate doors. Callers that need the old shape use one address, and callers that want the new shape use another.

The version goes in the address, as in `/v1/loan-quotes` and `/v2/loan-quotes`. Both addresses lead to the same store, so a quote made through one can be read through the other. Only the shape of an answer can differ between versions, and the lessons ahead change that shape. This lesson adds the two doors and nothing else.

The version is taken out of the address before the routes run. The routes don't need to know about versions to serve both doors, and the version stays on the request for the lessons that need it.

@csharp
The middleware reads the version from the start of the path and removes it:

```csharp
var match = Regex.Match(context.Request.Path.Value ?? "", @"^/v(\d+)(?=/|$)");
context.Request.Path = rest.Length == 0 ? "/" : rest;
```

* The pattern matches `/v` followed by digits, and only at the start of the path.
* The middleware runs before routing, so the controllers see `/loan-quotes` and never the version.

@python
The middleware does the same job for FastAPI:

```python
match = re.match(r"^/v(\d+)(?=/|$)", path)
if match:
    request.scope["path"] = path[match.end():] or "/"
```

* `re.match` only looks at the start of the path, so a version can't appear in the middle of an address.
* The version is saved on the request state, where the routes can read it later.

@javascript
The middleware does the same job for Express:

```javascript
const match = /^\/v(\d+)(?=\/|$)/.exec(req.url);
req.url = req.url.slice(match[0].length) || "/";
```

* The pattern only matches at the start of the address, so a version can't appear in the middle.
* The version is saved on `res.locals`, where the routes can read it later.

~~~

~~~paths
@all
## Try it

Start the server from the runner for this lesson. Read the seed quote through the version one door and the version two door. Both answers are `HTTP/1.1 200 OK` and have the same body:

```pwsh
curl.exe -i http://localhost:5000/v1/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7
curl.exe -i http://localhost:5000/v2/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7
```

Create a quote through the version two door. The answer is `HTTP/1.1 201 Created`, with a `Location` header that names the quote:

```pwsh
curl.exe -i -X POST http://localhost:5000/v2/loan-quotes -H "Content-Type: application/json" -d '{"Amount":10000,"AnnualRate":0.06,"TermMonths":12}'
```

## Check it automatically

The check file has fifty-eight tests. Three are new.

* The fifty-sixth checks that the version one list answers with an array of quotes.
* The fifty-seventh checks that a quote made under version two is read under version one.
* The fifty-eighth checks that both doors give the same quote.

The other fifty-five are the checks from Retrying an Accept and the chapters before it. The checks add quotes when they need them, so they don't depend on how many quotes the server starts with.

@csharp
Run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 58`.

@python
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `58 passed`.

@javascript
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 58`.

~~~
