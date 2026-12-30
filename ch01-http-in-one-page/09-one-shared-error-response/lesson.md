~~~paths
@all
# One Shared Error Response

By now, every check builds its own error answer. The Content-Type check writes one, the body checks write two, and the RequestId check writes one more. Each one lists the same fields by hand, and each one could drift from the others. If you add a field to every error later, say a timestamp, you'd have to find every place and change each one.

This lesson gathers those answers into one helper. Every error in the API goes through it, so every error has the same shape: `RequestId`, `Success` set to `false`, and an `Errors` list.

The helper takes three things, in this order:

* The status code, such as `400` or `415`.
* The `RequestId`, or `null` when the request didn't give a usable one. The checks in this API run before `RequestId` is read, so most errors pass `null`. When the value is `null`, the helper leaves `RequestId` out of the answer, so every language sends the same JSON.
* The list of messages.

The order matches the Chapter 1 reference answers, so you'll see the same pattern in each language.

@csharp
The helper goes in a base class that every controller inherits from. The base class is abstract, so it can't answer a request on its own. Create `ReferenceServer\Controllers\ApiControllerBase.cs`:

```csharp
public abstract class ApiControllerBase : ControllerBase
{
    protected IActionResult Rejected(int status, string? requestId, List<string> errors) =>
        StatusCode(status, new ResponseBase { RequestId = requestId, Success = false, Errors = errors });
}
```

`StatusCode` sets the number in the answer, which `BadRequest` can't do for a `415`. The `ResponseBase` class from the earlier lessons keeps the fields in the right names, so the helper only has to fill them in.

`CoreController` now inherits from `ApiControllerBase`, so it can call `Rejected` directly. Each check that used to build its own answer now makes one call:

```csharp
return Rejected(415, null, new List<string> { "The Content-Type must be application/json." });
```

@python
The helper is a small function near the top of `app.py`, above the routes. It builds the same dictionary every time:

```python
def rejected(status, request_id, errors):
    body = {}
    if request_id is not None:
        body["RequestId"] = request_id
    body["Success"] = False
    body["Errors"] = errors
    return JSONResponse(body, status_code=status)
```

Each check in `test` now returns one call to the helper:

```python
return rejected(400, None, ["RequestId is required."])
```

@javascript
The helper is a small function near the top of `server.js`, above the routes. Like the Python version, it builds the same object every time:

```javascript
function rejected(res, status, requestId, errors) {
  const body = {};
  if (requestId !== null) body.RequestId = requestId;
  body.Success = false;
  body.Errors = errors;
  res.status(status).json(body);
}
```

Each check in the `/test` route now makes one call to the helper:

```javascript
return rejected(res, 400, null, ["RequestId is required."]);
```

@all
The success answer doesn't go through the helper, because it has no errors to report. The helper is only for the answers that say something went wrong.

Notice what the change does to the answers. Before, each check wrote its own answer, so the fields could drift apart. Now every error answer has `Success` set to `false` and an `Errors` list, and it has a `RequestId` only when the request gave one. A caller can read the same fields from every answer, whichever check failed.

## Run it

Stop the server if it's running, then start it again with the command for your language, and wait for its listening line.

@csharp
Click **Start server** in the lesson runner, or run `dotnet run` in the `ReferenceServer` folder in PowerShell 7.

@python
Click **Start server** in the lesson runner, or run `python -m ch01_reference_server.app` in your project folder in PowerShell 7.

@javascript
Click **Start server** in the lesson runner, or run `node server.js` in your project folder in PowerShell 7.

@all
Then, from a second PowerShell 7 window, send a good request:

```pwsh
curl.exe -i -X POST http://localhost:5000/test -H "Content-Type: application/json" -d '{"RequestId":"123ABC"}'
```

The first line should be `HTTP/1.1 200 OK`, and the body should repeat the `RequestId`.

Next, send a request with the wrong Content-Type:

```pwsh
curl.exe -i -X POST http://localhost:5000/test -H "Content-Type: text/plain" -d '{"RequestId":"123ABC"}'
```

The first line should be `HTTP/1.1 415 Unsupported Media Type`. The body should have `Success` set to `false` and the Content-Type message in the `Errors` list. It has no `RequestId`, because the request didn't give one.

Then leave out `RequestId`:

```pwsh
curl.exe -i -X POST http://localhost:5000/test -H "Content-Type: application/json" -d '{"Amount":10000}'
```

This should be `400 Bad Request`, with `Success` set to `false`, `RequestId is required.` in the `Errors` list, and no `RequestId` field.

Stop the server with Ctrl+C before you move on.
~~~
