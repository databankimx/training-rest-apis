~~~paths
@all
# The Same Check in the URL

So far, `RequestId` has come in the body of a `POST`. The spec also defines a `GET` that takes it from the address: `GET /test/{RequestId}` returns the same response, with `RequestId` taken from the URL.

A `GET` has no body, so the body checks and the Content-Type check don't apply. The `RequestId` rule does. The address can't give a blank value, so `/test/%20` should fail the same way a blank body value does.

Rather than write that rule a second time, this step moves it into one function that both routes call. If the rule changes later, you change it in one place, and both routes follow.

@csharp
The function goes in `Requests.cs`, next to the body check. It takes a string and returns `true` when the string isn't blank:

```csharp
public static bool IsValidRequestId(string? value) => !string.IsNullOrWhiteSpace(value);
```

The body check in `ReadRequestId` now calls it, instead of holding the test itself. The new `TestByUrl` method in `CoreController` calls it too. `TestByUrl` is a `GET` route, so ASP.NET Core fills the `requestId` parameter from the address:

```csharp
[HttpGet("test/{requestId}")]
public IActionResult TestByUrl(string requestId)
{
    if (!Requests.IsValidRequestId(requestId))
    {
        return Rejected(400, null, new List<string> { "RequestId is required." });
    }
    return Ok(new ResponseBase { RequestId = requestId, Success = true });
}
```

The attribute `[HttpGet("test/{requestId}")]` tells ASP.NET Core that the part of the path after `test/` arrives as the `requestId` parameter. The name inside the braces must match the parameter name in the method.

@python
The function goes near `rejected` at the top of `app.py`. It checks that the value is text, and that it isn't only spaces:

```python
def valid_request_id(value):
    return isinstance(value, str) and value.strip() != ""
```

The `test` route now calls this function in place of its own test, and the new route calls it too. The path in `@app.get` contains `{request_id}`, which FastAPI passes to the function as a string:

```python
@app.get("/test/{request_id}")
def test_by_url(request_id: str):
    if not valid_request_id(request_id):
        return rejected(400, None, ["RequestId is required."])
    return JSONResponse({"RequestId": request_id, "Success": True, "Errors": []})
```

@javascript
The function goes near `rejected` at the top of `server.js`. It checks that the value is a string, and that it isn't only spaces:

```javascript
function isValidRequestId(value) {
  return typeof value === "string" && value.trim() !== "";
}
```

The `/test` route now calls this function in place of its own test. The new route follows the same pattern. The path `/test/:requestId` puts the value after `test/` into `req.params.requestId`:

```javascript
app.get("/test/:requestId", (req, res) => {
  const requestId = req.params.requestId;
  if (!isValidRequestId(requestId)) {
    return rejected(res, 400, null, ["RequestId is required."]);
  }
  res.json({ RequestId: requestId, Success: true, Errors: [] });
});
```

@all
An empty value doesn't reach the check at all. A request to `/test/` with nothing after the slash doesn't match the route, so the framework answers instead, and the answer depends on the platform. The check only ever sees text that the address actually supplied.

## Run it

Stop the server if it's running, then start it again with the command for your language, and wait for its listening line.

@csharp
Click **Start server** in the lesson runner, or run `dotnet run` in the `ReferenceServer` folder in PowerShell 7.

@python
Click **Start server** in the lesson runner, or run `python -m ch01_reference_server.app` in your project folder in PowerShell 7.

@javascript
Click **Start server** in the lesson runner, or run `node server.js` in your project folder in PowerShell 7.

@all
Then, from a second PowerShell 7 window, send a good request in the address:

```pwsh
curl.exe -i http://localhost:5000/test/123ABC
```

The first line should be `HTTP/1.1 200 OK`, and the body should repeat `123ABC` as `RequestId`.

Next, send a value that is only spaces. The `%20` is an encoded space, so the address contains the text `   ` after it is decoded:

```pwsh
curl.exe -i "http://localhost:5000/test/%20%20%20"
```

The first line should be `HTTP/1.1 400 Bad Request`, and the `Errors` list should say `RequestId is required.`

Last, confirm the body route still uses the same check with a good `POST`:

```pwsh
curl.exe -i -X POST http://localhost:5000/test -H "Content-Type: application/json" -d '{"RequestId":"123ABC"}'
```

This should be `200 OK`.

Stop the server with Ctrl+C before you move on.
~~~
