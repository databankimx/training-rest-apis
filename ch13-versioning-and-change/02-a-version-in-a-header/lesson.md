# A Version in a Header

~~~paths
@all
A version in a header keeps the URL the same for every version. The caller sends `Api-Version: 1` with its request. A request with no header gets version 1.

The server checks the header before it does any work. A value it doesn't support, such as `3`, gets `400 Bad Request` with a message that says which versions exist. A client that sends a typo finds out at once, and nothing is created.

Which should you choose? A path version is easy to see in logs and in a browser's address bar. A header keeps the URL stable, so links and caches see one address. Many APIs use the path. This chapter teaches both so you can read either.

The complete files for this step are in the Complete files lesson after this one.

@csharp
The check is one method, and each route calls it before its own work:

```csharp
private IActionResult? VersionProblem()
{
    string header = Request.Headers["Api-Version"].ToString();
    if (header == "" || SupportedVersions.Contains(header))
    {
        return null;
    }
    return Rejected(400, null, new List<string> { "Api-Version must be 1." });
}
```

* An empty header means the caller didn't send one, so the server uses version 1.
* A route stops early when the method returns an error answer.

@python
The check runs first in each route:

```python
def version_problem(request: Request):
    header = request.headers.get("api-version")
    if header is not None and header not in SUPPORTED_VERSIONS:
        return rejected(400, None, ["Api-Version must be 1."])
    return None
```

* `request.headers.get` returns `None` when the caller didn't send the header.
* Each route starts with `problem = version_problem(request)` and returns it when it isn't `None`.

@javascript
The same check, written as a function that sends the answer itself:

```javascript
function badVersion(req, res) {
  const header = req.get("Api-Version");
  if (header !== undefined && !SUPPORTED_VERSIONS.includes(header)) {
    rejected(res, 400, null, ["Api-Version must be 1."]);
    return true;
  }
  return false;
}
```

* `req.get` returns `undefined` when the header is missing.
* Each route starts with `if (badVersion(req, res)) return;`.

Send `GET /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7` with the header `Api-Version: 1`. The answer is the seed quote. Then send the same request with `Api-Version: 3`. The answer is `400 Bad Request`, with the message `Api-Version must be 1.`
~~~
