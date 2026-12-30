~~~paths
@all
# The RequestId Check

The Body Check made sure the body is a JSON object, but it doesn't look inside the object. This lesson checks the one field the API needs from every caller.

`RequestId` is the tag the caller puts on each request. The server sends it back in the response, so the caller can match each response to the request that caused it. Without it, a response can't be matched, so the spec makes it required on the Test endpoint. Later endpoints accept it when the caller sends one.

The check has three rules:

* `RequestId` must be present. A body without it fails.
* `RequestId` must be a string. A number such as `42` fails.
* `RequestId` can't be blank or only spaces. The value `"   "` fails.

When the check fails, the endpoint answers `400 Bad Request` with `Success` set to `false` and `RequestId is required.` in the `Errors` list. All three cases use that same message, so the caller sees one answer whichever rule it broke.

This check runs last, after the two body checks. By the time it runs, the body is a JSON object, so reading a field from it is safe.

@csharp
The check goes in `Requests.cs`, next to the body check. It takes the parsed body and the errors list, and it returns the value of `RequestId`, or `null` when the check fails:

```csharp
public static string? ReadRequestId(JsonElement body, List<string> errors)
{
    if (body.TryGetProperty("RequestId", out var element)
        && element.ValueKind == JsonValueKind.String
        && !string.IsNullOrWhiteSpace(element.GetString()))
    {
        return element.GetString();
    }
    errors.Add("RequestId is required.");
    return null;
}
```

`TryGetProperty` returns `false` when the field is missing, so a missing `RequestId` fails without throwing an error. `ValueKind` checks the type, which rejects a number. `IsNullOrWhiteSpace` rejects blank text.

The `Test` method calls the check after the body check, and it returns the same kind of `400` answer when the check fails:

```csharp
[HttpPost("test")]
public async Task<IActionResult> Test()
{
    var errors = new List<string>();
    var body = await Requests.ReadBodyAsync(Request, errors);
    if (body is null)
    {
        return BadRequest(new ResponseBase { Success = false, Errors = errors });
    }
    string? requestId = Requests.ReadRequestId(body.Value, errors);
    if (requestId is null)
    {
        return BadRequest(new ResponseBase { Success = false, Errors = errors });
    }
    return Ok(new ResponseBase { RequestId = requestId, Success = true });
}
```

@python
The check goes at the end of the `test` function, after the body check. `body.get("RequestId")` returns `None` when the field is missing, and the `isinstance` test rejects both `None` and a number:

```python
    request_id = body.get("RequestId")
    if not isinstance(request_id, str) or not request_id.strip():
        return JSONResponse({"Success": False, "Errors": ["RequestId is required."]}, status_code=400)
    return JSONResponse({"RequestId": request_id, "Success": True, "Errors": []})
```

`request_id.strip()` removes spaces from both ends, so a value of only spaces becomes empty and fails the `not` test.

@javascript
The check goes at the end of the `/test` route, after the body check. `body.RequestId` is `undefined` when the field is missing, and `typeof` rejects it along with numbers:

```javascript
  const requestId = body.RequestId;
  if (typeof requestId !== "string" || requestId.trim() === "") {
    return res.status(400).json({ Success: false, Errors: ["RequestId is required."] });
  }
  res.json({ RequestId: requestId, Success: true, Errors: [] });
```

`trim()` removes spaces from both ends, so a value of only spaces becomes empty and fails the check.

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
Then, from a second PowerShell 7 window, send a good request:

```pwsh
curl.exe -i -X POST http://localhost:5000/test -H "Content-Type: application/json" -d '{"RequestId":"123ABC"}'
```

The first line should be `HTTP/1.1 200 OK`, and the body should repeat the `RequestId`.

Next, leave `RequestId` out:

```pwsh
curl.exe -i -X POST http://localhost:5000/test -H "Content-Type: application/json" -d '{"Amount":10000}'
```

The first line should be `HTTP/1.1 400 Bad Request`. The body should have `Success` set to `false` and an `Errors` list that says `RequestId is required.`

Then send a number in place of the string:

```pwsh
curl.exe -i -X POST http://localhost:5000/test -H "Content-Type: application/json" -d '{"RequestId":42}'
```

This should also be `400 Bad Request` with the same message.

Last, send spaces only:

```pwsh
curl.exe -i -X POST http://localhost:5000/test -H "Content-Type: application/json" -d '{"RequestId":"   "}'
```

This should be `400 Bad Request` with the same message.

Stop the server with Ctrl+C before you move on.
~~~
