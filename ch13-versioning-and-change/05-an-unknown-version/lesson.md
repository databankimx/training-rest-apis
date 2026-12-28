# An Unknown Version

~~~paths
@all
A version the server doesn't have should be refused, not guessed at. If a caller asks for `/v3`, the server can't know what shape that caller expects, so answering with version 1 or version 2 would hand back the wrong thing without any warning. The honest answer is a `404 Not Found` that says which versions exist.

The same rule applies to the header. A header that asks for version 9 is a mistake in the caller's code, so the server answers `400 Bad Request` and says what it accepts. A header with no value, or no header at all, still gets version 1, as before.

A version in the address always wins over the header. A caller that sends `/v1` with an `API-Version: 9` header gets version 1, because the address is the more specific instruction. The header is only read on a route that has no version in its address.

@csharp
The middleware checks the version before the request reaches a controller:

```csharp
if (version is not ("1" or "2"))
{
    context.Response.StatusCode = 404;
    await context.Response.WriteAsJsonAsync(new { Success = false, Errors = new[] { $"There is no version v{version}. The supported versions are v1 and v2." } });
    return;
}
```

* `return` ends the request here, so no controller runs.
* The header check uses the same pattern, with a `400` status and the message `API-Version must be 1 or 2.`

@python
The middleware checks the version before the routes run:

```python
if version not in ("1", "2"):
    return rejected(404, None, [f"There is no version v{version}. The supported versions are v1 and v2."])
```

* Returning from the middleware ends the request here, so no route runs.
* The header check uses the same pattern, with a `400` status and the message `API-Version must be 1 or 2.`

@javascript
The middleware checks the version before the routes run:

```javascript
if (match[1] !== "1" && match[1] !== "2") {
  return rejected(res, 404, null, [`There is no version v${match[1]}. The supported versions are v1 and v2.`]);
}
```

* Returning from the middleware ends the request here, so no route runs.
* The header check uses the same pattern, with a `400` status and the message `API-Version must be 1 or 2.`

~~~

~~~paths
@all
## Try it

Ask for a version the server doesn't have. The answer is `HTTP/1.1 404 Not Found` and names version 1 and version 2:

```pwsh
curl.exe -i http://localhost:5000/v3/loan-quotes
```

Send a header that asks for version 9. The answer is `HTTP/1.1 400 Bad Request`:

```pwsh
curl.exe -i http://localhost:5000/loan-quotes -H "API-Version: 9"
```

Put a version in the address and send a bad header. The address wins, so the answer is `HTTP/1.1 200 OK`:

```pwsh
curl.exe -i http://localhost:5000/v1/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7 -H "API-Version: 9"
```

## Check it automatically

The check file has seventy-one tests. Three are new.

* The sixty-eighth checks that an unknown version in the address answers 404, and that the answer names the versions.
* The sixty-ninth checks that an unknown header value answers 400 with the exact message.
* The seventieth checks that a version in the address wins over a bad header.

The other sixty-eight are the checks from A Breaking Change Behind a New Version and the chapters before it.

@csharp
Run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 71`.

@python
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `71 passed`.

@javascript
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 71`.

~~~
