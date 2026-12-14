# Shared Errors and the Content-Type Check

~~~paths
@all
The server now checks the body, but one check is still missing. The `Content-Type` header tells the server how to read the body. A request that says `text/plain` isn't JSON, however it's written, and the server should refuse it before it tries to parse it.

This step adds that check. It runs first, before the body is read, because the header decides whether reading the body makes any sense. It also moves the error response into one shared place, so every endpoint in the API builds its errors the same way.

@csharp
Every controller in this API needs the same error responses, so the shared code goes in a base class. **Create** `ReferenceServer\Controllers\ApiControllerBase.cs` with this file:

```csharp
using LoanCalculator;
using Microsoft.AspNetCore.Mvc;

namespace LoanCalculator.Ch01.ReferenceServer.Controllers;

// The shared responses for every controller. Each error answer is a response base with Success set to false.
public abstract class ApiControllerBase : ControllerBase
{
    protected IActionResult Rejected(int status, string? requestId, List<string> errors) =>
        StatusCode(status, new ResponseBase { RequestId = requestId, Success = false, Errors = errors });

    protected IActionResult RejectUnsupportedType() =>
        Rejected(415, null, new List<string> { "The Content-Type must be application/json." });
}
```

`ApiControllerBase` is an abstract class, which means it can't answer requests on its own. Other controllers inherit from it and get two helpers:

* `Rejected` builds the error response. It takes the status, the `RequestId` if there is one, and the list of errors. Every error in the API goes through it.
* `RejectUnsupportedType` answers `415 Unsupported Media Type`, with a message that says what the header needs.

**Replace** the contents of `ReferenceServer\Controllers\CoreController.cs` with this file. It now inherits from `ApiControllerBase`, and `Test` checks the header first:

```csharp
using System.Globalization;
using LoanCalculator;
using Microsoft.AspNetCore.Mvc;

namespace LoanCalculator.Ch01.ReferenceServer.Controllers;

// Ping and Test, the two core endpoints.
public sealed class CoreController : ApiControllerBase
{
    [HttpGet("")]
    public ContentResult Index() =>
        Content("Loan Calculator reference server. Try GET /ping.", "text/plain");

    [HttpGet("ping")]
    public ContentResult Ping()
    {
        string stamp = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        return Content($"{stamp} - Loan Calculator is online", "text/plain");
    }

    [HttpPost("test")]
    public async Task<IActionResult> Test()
    {
        if (!Requests.IsJson(Request))
        {
            return RejectUnsupportedType();
        }
        var errors = new List<string>();
        var body = await Requests.ReadBodyAsync(Request, errors);
        if (body is null)
        {
            return Rejected(400, null, errors);
        }
        string? requestId = Requests.ReadRequestId(body.Value, errors);
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        return Ok(new ResponseBase { RequestId = requestId, Success = true });
    }
}
```

The `Test` method runs the checks in the order the design gives: the type, then the body, then the `RequestId`. The header check comes first because the other two checks assume the body is JSON.

Restart the server with `dotnet run` from `ReferenceServer`.

@python
**Replace** the contents of `ch01_reference_server\app.py` with this file:

```python
"""The reference server for the loan calculator in Python, built on FastAPI.

Start it from the ch01-http-in-one-page/samples/python folder with `python -m ch01_reference_server.app`.
It listens on http://localhost:5000, the address the lessons use. Its responses match the C# reference server.
"""
import json
from datetime import datetime, timezone

import uvicorn
from fastapi import FastAPI, Request
from fastapi.responses import JSONResponse, PlainTextResponse

app = FastAPI(title="Loan Calculator", version="1.0")


def is_json(request: Request) -> bool:
    return request.headers.get("content-type", "").lower().startswith("application/json")


def rejected(status: int, request_id: str | None, errors: list) -> JSONResponse:
    body = {}
    if request_id is not None:
        body["RequestId"] = request_id
    body["Success"] = False
    body["Errors"] = errors
    return JSONResponse(body, status_code=status)


def unsupported_type() -> JSONResponse:
    return rejected(415, None, ["The Content-Type must be application/json."])


@app.get("/")
def index():
    return PlainTextResponse("Loan Calculator reference server. Try GET /ping.")


@app.get("/ping")
def ping():
    stamp = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    return PlainTextResponse(f"{stamp} - Loan Calculator is online")


@app.post("/test")
async def test(request: Request):
    if not is_json(request):
        return unsupported_type()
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

The file now has two additions. `is_json` reads the `Content-Type` header, and `unsupported_type` builds the `415` response through the same `rejected` function the other checks use. `test` checks the type before it reads anything.

Restart the server with `python -m ch01_reference_server.app`.

@javascript
**Replace** the contents of `server.js` with this file:

```javascript
// The reference server for the loan calculator in JavaScript, built on Express.
// Start it from the ch01-http-in-one-page/samples/javascript folder with `node ch01-reference-server/server.js`.
// It listens on http://localhost:5000, the address the lessons use. Its responses match the C# reference server.
import express from 'express';

const app = express();

// Read every body as text, so the checks can run before any parsing.
app.use(express.text({ type: () => true, limit: '1mb' }));

function isJson(req) {
  return (req.headers['content-type'] ?? '').toLowerCase().startsWith('application/json');
}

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

app.post('/test', (req, res) => {
  if (!isJson(req)) {
    return rejected(res, 415, null, ['The Content-Type must be application/json.']);
  }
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

`isJson` reads the header, and the `/test` route calls it first. A `415` goes through the same `rejected` function as the other errors.

Restart the server with `node server.js`.

@all
## Try it

Start the server with the command from your language's tab above, and wait for its listening message. Stop the old copy first with Ctrl+C if it's still running.

Then send a request with the wrong type. The body is valid, but the header says it's plain text:

```pwsh
curl.exe -i -X POST http://localhost:5000/test -H "Content-Type: text/plain" -d '{"RequestId":"123ABC"}'
```

The start line should say `415 Unsupported Media Type`, and the body should say what the header needed:

```json
{"Success":false,"Errors":["The Content-Type must be application/json."]}
```

The server doesn't read the body at all in this case. Its answer depends only on the header, which is the point of checking first.

Send the good request once more, and check that it still returns `200 OK`:

```pwsh
curl.exe -i -X POST http://localhost:5000/test -H "Content-Type: application/json" -d '{"RequestId":"123ABC"}'
```

## What you built

Your server now answers Ping and Test. Every error goes through one response shape, and every check runs in the order the design gives. The finished version of these files is in `ch01-http-in-one-page\samples`. Compare your files with those, and fix any differences before you go on.

The rest of this chapter explains the HTTP parts that this server uses.
~~~
