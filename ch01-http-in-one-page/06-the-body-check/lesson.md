~~~paths
@all
# The Body Check

The last lesson's Test endpoint trusted the body. It assumed the body was JSON, and it assumed `RequestId` was there. This lesson checks the body before the endpoint uses it.

The body checks run in a fixed order, and each one depends on the one before it:

* The body must be valid JSON. If it isn't, nothing else can be read.
* The body must be a JSON object, with curly braces. A `RequestId` lives inside an object, so an array or a bare number can't carry one.

When a check fails, the endpoint stops and answers `400 Bad Request`. The answer has `Success` set to `false`, and an `Errors` list that names the problem. The `Errors` list is always an array, even when it has one message in it.

The `RequestId` check comes in the next lesson, and that check is where the errors start to pile up. Here, each check stops the request at once, because the checks after it can't run.

@csharp
The body checks are reusable, and every endpoint added later needs them, so they go in their own file. Create `ReferenceServer\Requests.cs`. It needs two `using` lines at the top, for JSON and for the `HttpRequest` type, and it needs the namespace the controller already uses. The complete files sub-lesson shows the whole file. Its method is the one that matters here:

```csharp
public static async Task<JsonElement?> ReadBodyAsync(HttpRequest request, List<string> errors)
{
    using var reader = new StreamReader(request.Body, leaveOpen: true);
    string text = await reader.ReadToEndAsync();
    try
    {
        using var document = JsonDocument.Parse(text);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            errors.Add("The body must be a JSON object.");
            return null;
        }
        return document.RootElement.Clone();
    }
    catch (JsonException)
    {
        errors.Add("The body must be valid JSON.");
        return null;
    }
}
```

The method reads the body as text, then parses it. A body that isn't JSON raises a `JsonException`, and the method adds the message for that. A body that parses but isn't an object gets its own message. Either way the method returns `null`, which tells the caller to stop. `Clone` copies the parsed object, so the caller can use it after the document is disposed.

Now change `Test` in `ReferenceServer\Controllers\CoreController.cs` to use the method. Check that the top of that file has `using System.Text.Json;`, which the last lesson added. Then replace `Test` with this:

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
    string? requestId = body.Value.TryGetProperty("RequestId", out var element) && element.ValueKind == JsonValueKind.String
        ? element.GetString()
        : null;
    return Ok(new ResponseBase { RequestId = requestId, Success = true });
}
```

If the body check returns `null`, the method answers `400` with the errors. Otherwise it reads `RequestId`. This step doesn't require it yet, so a missing one comes back as `null`. The next lesson changes that.

@python
Replace the `test` function in `ch01_reference_server\app.py` with this one. The imports from the last lesson already cover it.

```python
@app.post("/test")
async def test(request: Request):
    try:
        body = json.loads(await request.body())
    except ValueError:
        return JSONResponse({"Success": False, "Errors": ["The body must be valid JSON."]}, status_code=400)
    if not isinstance(body, dict):
        return JSONResponse({"Success": False, "Errors": ["The body must be a JSON object."]}, status_code=400)
    return JSONResponse({"RequestId": body.get("RequestId"), "Success": True, "Errors": []})
```

The `try` block covers `json.loads`. When the body isn't JSON, `json.loads` raises a `ValueError`, and the function returns the message with a `400`. The next check, `isinstance(body, dict)`, rejects an array or a bare number in the same way. Only a JSON object gets past both checks.

`body.get("RequestId")` returns `None` when the field is missing. The next lesson turns that case into an error.

@javascript
Replace the `/test` route in `server.js` with this one. The middleware from the last lesson already reads the body as text.

```javascript
app.post("/test", (req, res) => {
  let body;
  try {
    body = JSON.parse(req.body);
  } catch {
    return res.status(400).json({ Success: false, Errors: ["The body must be valid JSON."] });
  }
  if (body === null || typeof body !== "object" || Array.isArray(body)) {
    return res.status(400).json({ Success: false, Errors: ["The body must be a JSON object."] });
  }
  res.json({ RequestId: body.RequestId ?? null, Success: true, Errors: [] });
});
```

`JSON.parse` sits inside a `try`, so a body that isn't JSON gets its message instead of a crash. The next check rejects `null`, arrays, and bare values, because `typeof` reports them as something other than an object.

`body.RequestId ?? null` returns `null` when the field is missing. The next lesson turns that case into an error.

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

Next, send a body that isn't JSON:

```pwsh
curl.exe -i -X POST http://localhost:5000/test -H "Content-Type: application/json" -d '{"RequestId":'
```

The first line should be `HTTP/1.1 400 Bad Request`. The body should have `Success` set to `false` and an `Errors` list that says the body must be valid JSON.

Then send an array:

```pwsh
curl.exe -i -X POST http://localhost:5000/test -H "Content-Type: application/json" -d '[1]'
```

This should also be `400 Bad Request`, with an `Errors` list that says the body must be a JSON object.

Last, send a valid object with no `RequestId`:

```pwsh
curl.exe -i -X POST http://localhost:5000/test -H "Content-Type: application/json" -d '{"Amount":10000}'
```

This one still gets `200 OK`, with `RequestId` set to `null`. That's the gap the next lesson, The RequestId Check, closes.

Stop the server with Ctrl+C before you move on.
~~~
