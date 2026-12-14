# Check the Body

~~~paths
@all
The previous step showed three failures: a crash, a crash, and a success that wasn't one. The fix is a set of checks that run in a fixed order, and that collect every problem they find. This step adds the body checks. The next step adds the `Content-Type` check.

The order matters. Each check depends on the one before it:

1. The body must be valid JSON. If it isn't, nothing else can be read.
2. The body must be a JSON object, with curly braces, and not an array or a bare number. A `RequestId` lives inside an object, so this check comes before the field check.
3. `RequestId` must be a string, and it can't be empty or only spaces. A blank `RequestId` would make the response impossible to match to its request.

Every check that fails adds its message to one `Errors` list, and the checks keep running after the first failure. A caller who sends three mistakes gets three messages back in one response, so they can fix all three at once.

@csharp
The checks are reusable, and every endpoint added later needs them. So they go in their own file, `Requests.cs`, and the controller calls them. **Create** `ReferenceServer\Requests.cs` with this file:

```csharp
using System.Text.Json;
using Microsoft.AspNetCore.Http;

namespace LoanCalculator.Ch01.ReferenceServer;

// Checks on the request body and RequestId. Each check adds its messages to the errors list,
// so one response reports every problem.
public static class Requests
{
    public static bool IsJson(HttpRequest request) =>
        request.ContentType is not null
        && request.ContentType.StartsWith("application/json", StringComparison.OrdinalIgnoreCase);

    // Reads the body and parses it. Returns null when the body isn't a JSON object, and adds the reason to the errors.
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

    // RequestId must be a string that isn't empty or only spaces.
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
}
```

The file has three methods:

* `ReadBodyAsync` reads the body, parses it, and checks that it's an object. It returns `null` when the body fails, and it adds the reason to `errors`. Returning `null` lets the caller stop early without guessing what the body held.
* `ReadRequestId` checks the field. It returns the value, or it adds the error and returns `null`.
* `IsJson` checks the `Content-Type` header. The controller doesn't use it yet. You'll use it in the next step.

**Replace** the contents of `ReferenceServer\Controllers\CoreController.cs` with this file. It keeps Ping and rewrites `Test` to use the checks:

```csharp
using System.Globalization;
using LoanCalculator;
using Microsoft.AspNetCore.Mvc;

namespace LoanCalculator.Ch01.ReferenceServer.Controllers;

// A controller groups the endpoints for one part of the API. Each public method answers one request.
public sealed class CoreController : ControllerBase
{
    // GET / answers with a short hint, so a browser has something to show.
    [HttpGet("")]
    public ContentResult Index() =>
        Content("Loan Calculator reference server. Try GET /ping.", "text/plain");

    // GET /ping answers with the current time and the words "online".
    [HttpGet("ping")]
    public ContentResult Ping()
    {
        string stamp = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        return Content($"{stamp} - Loan Calculator is online", "text/plain");
    }

    // POST /test checks the body before it uses it. Every problem goes into one Errors list.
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
        if (errors.Count > 0)
        {
            return BadRequest(new ResponseBase { RequestId = requestId, Success = false, Errors = errors });
        }
        return Ok(new ResponseBase { RequestId = requestId, Success = true });
    }
}
```

The controller now reads the checks in order. If the body fails, it returns `400` and stops. If `RequestId` fails, it returns `400` with the problem. Only a request that passes every check gets a `200`.

Restart the server with `dotnet run` from `ReferenceServer`.

@python
**Replace** the contents of `ch01_reference_server\app.py` with this file:

```python
"""The reference server for the loan calculator in Python, built on FastAPI.

Start it from your project folder with `python -m ch01_reference_server.app`.
"""
import json
from datetime import datetime, timezone

import uvicorn
from fastapi import FastAPI, Request
from fastapi.responses import JSONResponse, PlainTextResponse

app = FastAPI(title="Loan Calculator", version="1.0")


def rejected(status: int, request_id: str | None, errors: list) -> JSONResponse:
    """Builds an error response. Success is always false, and Errors always lists the problems."""
    body = {}
    if request_id is not None:
        body["RequestId"] = request_id
    body["Success"] = False
    body["Errors"] = errors
    return JSONResponse(body, status_code=status)


@app.get("/")
def index():
    return PlainTextResponse("Loan Calculator reference server. Try GET /ping.")


@app.get("/ping")
def ping():
    stamp = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    return PlainTextResponse(f"{stamp} - Loan Calculator is online")


# POST /test checks the body before it uses it. Every problem goes into one Errors list.
@app.post("/test")
async def test(request: Request):
    errors = []
    try:
        body = json.loads(await request.body())
    except ValueError:
        return rejected(400, None, ["The body must be valid JSON."])
    if not isinstance(body, dict):
        return rejected(400, None, ["The body must be a JSON object."])
    request_id = body.get("RequestId")
    if not (isinstance(request_id, str) and request_id.strip()):
        return rejected(400, None, ["RequestId is required."])
    return JSONResponse({"RequestId": request_id, "Success": True, "Errors": errors})


if __name__ == "__main__":
    uvicorn.run(app, host="localhost", port=5000)
```

The new `rejected` function builds every error response in one place. Each error has the same shape: `Success` is `false`, and `Errors` lists the problems. Every check in `test` appends its reason through `rejected` and returns at once.

Restart the server with `python -m ch01_reference_server.app`.

@javascript
**Replace** the contents of `server.js` with this file:

```javascript
// The reference server for the loan calculator in JavaScript, built on Express.
// Start it from your project folder with `node server.js`.
import express from 'express';

const app = express();

// Read every body as text. JSON.parse turns the text into an object when we need it.
app.use(express.text({ type: () => true, limit: '1mb' }));

// Builds an error response. Success is always false, and Errors always lists the problems.
function rejected(res, status, requestId, errors) {
  const body = {};
  if (requestId !== null) body.RequestId = requestId;
  body.Success = false;
  body.Errors = errors;
  res.status(status).json(body);
}

app.get('/', (req, res) => {
  res.type('text/plain').send('Loan Calculator reference server. Try GET /ping.');
});

app.get('/ping', (req, res) => {
  const stamp = new Date().toISOString().replace(/\.\d{3}Z$/, 'Z');
  res.type('text/plain').send(`${stamp} - Loan Calculator is online`);
});

// POST /test checks the body before it uses it. Every problem goes into one Errors list.
app.post('/test', (req, res) => {
  let body;
  try {
    body = JSON.parse(req.body ?? '');
  } catch {
    return rejected(res, 400, null, ['The body must be valid JSON.']);
  }
  if (body === null || typeof body !== 'object' || Array.isArray(body)) {
    return rejected(res, 400, null, ['The body must be a JSON object.']);
  }
  const requestId = body.RequestId;
  if (typeof requestId !== 'string' || requestId.trim() === '') {
    return rejected(res, 400, null, ['RequestId is required.']);
  }
  res.json({ RequestId: requestId, Success: true, Errors: [] });
});

app.listen(5000, 'localhost', () => {
  console.log('Now listening on http://localhost:5000');
});
```

The `rejected` function does the same job it does in Python. The `/test` route runs the same three checks, in the same order, and reports the same messages.

Restart the server with `node server.js`.

@all
## Try it

Start the server with the command from your language's tab above, and wait for its listening message. Stop the old copy first with Ctrl+C if it's still running.

Then send the good request, which still works:

```pwsh
curl.exe -i -X POST http://localhost:5000/test -H "Content-Type: application/json" -d '{"RequestId":"123ABC"}'
```

Then the bad ones. Each should return `400 Bad Request` with an `Errors` list:

```pwsh
curl.exe -i -X POST http://localhost:5000/test -H "Content-Type: application/json" -d '{"Amount":10000}'
curl.exe -i -X POST http://localhost:5000/test -H "Content-Type: application/json" -d '{"RequestId":'
curl.exe -i -X POST http://localhost:5000/test -H "Content-Type: application/json" -d '[1]'
```

The missing `RequestId` returns this body:

```json
{"Success":false,"Errors":["RequestId is required."]}
```

The `Errors` array is the same shape every time, and it's never `null`. A caller can always loop over it.

Notice what's missing from the `RequestId` in the error body. When the request has no usable `RequestId`, the server can't copy one back, so the field is left out. The response carries the `RequestId` only when the request had one.
~~~
