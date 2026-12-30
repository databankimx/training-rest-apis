~~~paths
@all
# The Content-Type Check

The server now checks the body and `RequestId`, but it still doesn't check how the body arrived. The `Content-Type` header tells the server what kind of content the body holds. A request that says `text/plain`, or that sends no header at all, isn't JSON, however the text looks. The server should refuse it before it reads the body.

This check runs first, because the header decides whether reading the body makes sense. Its rules:

* The media type must be `application/json`.
* Parameters after a semicolon are allowed, such as `charset=utf-8`.
* Capital letters don't matter, so `Application/JSON` passes.

When the check fails, the endpoint answers `415 Unsupported Media Type`. The answer has `Success` set to `false` and the message `The Content-Type must be application/json.` in the `Errors` list. It has no `RequestId`, because the server didn't read the body.

A wrong header gets `415`, and a broken body gets `400`. The header describes the body, so a wrong header is a different problem from a body that won't parse.

The same error answer now appears in several places. The lesson One Shared Error Response brings them together.

@csharp
The header check goes in `Requests.cs`. It reads the media type, which is the part before any `;`, and compares it to `application/json` without regard to capitals:

```csharp
public static bool IsJson(HttpRequest request)
{
    string? mediaType = request.ContentType?.Split(';')[0].Trim();
    return string.Equals(mediaType, "application/json", StringComparison.OrdinalIgnoreCase);
}
```

If the header is missing, `ContentType` is `null`, and the `?.` operator makes the result `null` as well, so the check returns `false` instead of throwing an error.

`Test` calls the check before it reads the body:

```csharp
[HttpPost("test")]
public async Task<IActionResult> Test()
{
    if (!Requests.IsJson(Request))
    {
        return StatusCode(415, new ResponseBase { Success = false, Errors = new List<string> { "The Content-Type must be application/json." } });
    }
    var errors = new List<string>();
    // The body and RequestId checks follow, as in the last lesson.
}
```

`StatusCode` sets the number in the response, which `BadRequest` can't do, because `BadRequest` always sends `400`.

@python
The check is the first thing in the `test` function, before `request.body()` is called. The header name is lowercase in FastAPI, and the `.split(";")` removes any parameters:

```python
if request.headers.get("content-type", "").split(";")[0].strip().lower() != "application/json":
    return JSONResponse({"Success": False, "Errors": ["The Content-Type must be application/json."]}, status_code=415)
```

When the header is missing, `get` returns the empty string, and the empty string doesn't match, so the request fails.

@javascript
The check is the first thing in the `/test` route. `req.is` compares the header's media type with `application/json` and ignores parameters:

```javascript
if (!req.is("application/json")) {
  return res.status(415).json({ Success: false, Errors: ["The Content-Type must be application/json."] });
}
```

The `express.text` middleware at the top of the file reads every body as text before any route runs. So the header check happens before the body is parsed, but the text has already been read. That's acceptable here, because the middleware stops at 1 MB.

@all
## Run it

Stop the server if it's running, then start it again with the command for your language, and wait for its listening line.

@csharp
Click **Start server** in the lesson runner, or run `dotnet run` in the `ReferenceServer` folder in PowerShell 7.

@python
Click **Start server** in the lesson runner, or run `python -m ch01_reference_server.app` in your project folder in PowerShell 7.

@javascript
Click **Start server** in the lesson runner, or run `node server.js` in your project folder in PowerShell 7.

@all
Then, from a second PowerShell 7 window, send a good request with the header set:

```pwsh
curl.exe -i -X POST http://localhost:5000/test -H "Content-Type: application/json" -d '{"RequestId":"123ABC"}'
```

The first line should be `HTTP/1.1 200 OK`.

Next, send the same body with a `charset` parameter:

```pwsh
curl.exe -i -X POST http://localhost:5000/test -H "Content-Type: application/json; charset=utf-8" -d '{"RequestId":"123ABC"}'
```

This should also be `200 OK`, because the parameter doesn't change the media type.

Then say the body is plain text:

```pwsh
curl.exe -i -X POST http://localhost:5000/test -H "Content-Type: text/plain" -d '{"RequestId":"123ABC"}'
```

The first line should be `HTTP/1.1 415 Unsupported Media Type`. The body should have `Success` set to `false` and an `Errors` list that says `The Content-Type must be application/json.`

Last, leave the header out. Because `curl` sends `application/x-www-form-urlencoded` when you use `-d` without a header, this also fails the check:

```pwsh
curl.exe -i -X POST http://localhost:5000/test -d '{"RequestId":"123ABC"}'
```

This should be `415 Unsupported Media Type` with the same message.

Stop the server with Ctrl+C before you move on.
~~~
