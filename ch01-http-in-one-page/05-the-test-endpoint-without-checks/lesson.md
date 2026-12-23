~~~paths
@all
# The Test Endpoint, Without Checks

The Test endpoint takes a request object, reads its `RequestId`, and sends the same `RequestId` back. It's the simplest endpoint that reads a body, which makes it a good place to see what a server does with a body it doesn't expect.

Test is a `POST`, not a `GET`, because it receives a body that the server has to read. A `GET` only asks for something. Chapter 4 covers methods in full.

This version of Test trusts the body completely. It assumes the body is JSON and that `RequestId` is in it. You'll see what happens when those assumptions are wrong. The next lessons add the checks.

@csharp
Add `using System.Text.Json;` to the top of `ReferenceServer\Controllers\CoreController.cs`, beside the other `using` lines. The new method needs it to read JSON.

Then add this method below `Ping`:

```csharp
// POST /test reads the body and echoes the RequestId back. This version trusts the body completely.
[HttpPost("test")]
public async Task<IActionResult> Test()
{
    using var reader = new StreamReader(Request.Body);
    string text = await reader.ReadToEndAsync();
    using var document = JsonDocument.Parse(text);
    string? requestId = document.RootElement.GetProperty("RequestId").GetString();
    return Ok(new ResponseBase { RequestId = requestId, Success = true });
}
```

The method reads the body as text, parses it as JSON, and takes out `RequestId`. `ResponseBase` is the response type from the shared library, so the answer has the same shape the library defines.

Two lines trust the caller. `JsonDocument.Parse` assumes the body is valid JSON. `GetProperty` assumes `RequestId` is there. Neither assumption holds for every caller.

@python
The new function needs three more names. Add `import json` beside the other imports, and change the two `fastapi` imports to these:

```python
import json
```

```python
from fastapi import FastAPI, Request
from fastapi.responses import JSONResponse, PlainTextResponse
```

Then add this function below `ping`:

```python
# POST /test reads the body and echoes the RequestId back. This version trusts the body completely.
@app.post("/test")
async def test(request: Request):
    body = json.loads(await request.body())
    return JSONResponse({"RequestId": body["RequestId"], "Success": True, "Errors": []})
```

`request.body()` returns the body as bytes. `json.loads` turns those bytes into a Python value, and `body["RequestId"]` reads the field directly. If the field is missing, Python raises an error, and that error is what the caller sees.

@javascript
The new route needs the body as text, and the server doesn't read it that way yet. Add this line before the first route, so every request body is read as text:

```javascript
app.use(express.text({ type: () => true, limit: "1mb" }));
```

`type: () => true` tells Express to read the body whatever its `Content-Type` says. Then `JSON.parse` does the parsing, in the route.

Add this route below `ping`, and before `app.listen`:

```javascript
// POST /test reads the body and echoes the RequestId back. This version trusts the body completely.
app.post("/test", (req, res) => {
  const body = JSON.parse(req.body);
  res.json({ RequestId: body.RequestId, Success: true, Errors: [] });
});
```

`body.RequestId` reads the field directly. If the field is missing, JavaScript doesn't raise an error. It returns `undefined`, and the answer is built without it. That difference shows up in the results below.

@all
## Run it

Stop the server if it's running, then start it again with the command for your language, and wait for its listening line. Then send a good request from a second PowerShell 7 window:

```pwsh
curl.exe -i -X POST http://localhost:5000/test -H "Content-Type: application/json" -d '{"RequestId":"123ABC"}'
```

The first line should be `HTTP/1.1 200 OK`, and the body should repeat the `RequestId`:

```json
{"RequestId":"123ABC","Success":true,"Errors":[]}
```

Now send three bad requests. Each one breaks an assumption in a different way. First, a body with no `RequestId`:

```pwsh
curl.exe -i -X POST http://localhost:5000/test -H "Content-Type: application/json" -d '{"Amount":10000}'
```

Second, a body that isn't JSON:

```pwsh
curl.exe -i -X POST http://localhost:5000/test -H "Content-Type: application/json" -d '{"RequestId":'
```

Third, a body that is valid JSON but isn't an object:

```pwsh
curl.exe -i -X POST http://localhost:5000/test -H "Content-Type: application/json" -d '[1]'
```

Check the status line of each answer against your language's results below.

@csharp
Expect `500 Internal Server Error` for all three. The server fails on each request it should have refused, and the caller gets no hint about what went wrong.

@python
Expect `500 Internal Server Error` for all three. The server fails on each request it should have refused. The terminal shows the error, such as `KeyError: 'RequestId'`, but the caller sees only the 500.

@javascript
Expect `200 OK` for the missing `RequestId` and for the array, and the body has no `RequestId` in it. The caller believes the request worked, which is worse than a crash. Expect `500 Internal Server Error` for the body that isn't JSON.

@all
Neither result is what a caller needs. A bad request should get a `400` and an `Errors` list that names the problem. The fault isn't in one language. It's in this first version, which trusts the body. The next lesson adds the checks, in the order the design requires.

Stop the server with Ctrl+C before you move on.
~~~
