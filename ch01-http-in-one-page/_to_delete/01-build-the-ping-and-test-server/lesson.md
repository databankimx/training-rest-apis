# Build the Ping and Test Server

This chapter starts with a server, so you have something to call. You'll build the two core endpoints that every API in this tutorial has. Ping tells you the server is running. Test sends a request object and gets it back as a response, so you can see what a request and a response look like on the wire.

Build the version for your language. All three do the same thing, and the lessons in this chapter send their requests to `http://localhost:5000`, so every version uses that address.

## Before you start

* C#: the .NET 10 SDK. Check with `dotnet --version`.
* Python 3.10 or later, with `pip`. Check with `python --version`.
* Node.js 22 or later, with `npm`. Check with `node --version`.
* PowerShell 7 (`pwsh`). Every command in this tutorial uses it.

## Start the server

Each server runs in its own terminal and keeps running until you stop it with Ctrl+C. Start it from the course folder, the one that contains `ch01-http-in-one-page`.

### C#

```pwsh
dotnet run --project ch01-http-in-one-page\samples\csharp\ReferenceServer
```

### Python

```pwsh
cd ch01-http-in-one-page\samples\python
python -m pip install fastapi uvicorn
python -m ch01_reference_server.app
```

### JavaScript

```pwsh
cd ch01-http-in-one-page\samples\javascript
npm install
node ch01-reference-server/server.js
```

Wait until the server says it is listening, then open a second terminal for the checks below.

## Check it

Run these two commands in the second terminal:

```pwsh
curl.exe -i http://localhost:5000/ping
curl.exe -i -X POST http://localhost:5000/test -H "Content-Type: application/json" -d '{"RequestId":"123ABC"}'
```

Ping answers `200 OK` with a line of plain text that gives the time and says the server is online. Test answers `200 OK` with a body that repeats your `RequestId` and says the request succeeded:

```json
{"RequestId":"123ABC","Success":true,"Errors":[]}
```

If Test answers with a `400`, read the `Errors` array. It names the problem, and it also tells you which check failed.

## Read the code

Here is the server in each language. The C# server is four files, and each one is labeled with its path. The Python and JavaScript servers are one file each. Read the code for your language, then compare it with the other two. The routes, the status codes, and the response fields match in all three.

~~~examples readonly
```csharp
// ===== ReferenceServer/Program.cs
using LoanCalculator;

// The Chapter 01 reference server: Ping and Test only. It listens on http://localhost:5000, the address the lessons use.
var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://localhost:5000");

builder.Services.AddControllers().AddJsonOptions(options =>
{
    // Keep PascalCase property names on the wire, as the specification says.
    options.JsonSerializerOptions.PropertyNamingPolicy = null;
});

var app = builder.Build();
app.MapControllers();
app.Run();

// ===== ReferenceServer/Requests.cs
using System.Text.Json;
using Microsoft.AspNetCore.Http;

namespace LoanCalculator.Ch01.ReferenceServer;

// The request checks from Chapter 6, in the order that chapter gives. Each check adds its messages to the errors list,
// so one response reports every problem. Chapter 1 needs the body and the RequestId checks; Chapter 6 adds the rest.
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

// ===== ReferenceServer/Controllers/ApiControllerBase.cs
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

// ===== ReferenceServer/Controllers/CoreController.cs
using System.Globalization;
using LoanCalculator;
using Microsoft.AspNetCore.Mvc;

namespace LoanCalculator.Ch01.ReferenceServer.Controllers;

// The two core endpoints every API has (Chapter 0 specifies them, and Chapter 1 builds them): Ping and Test.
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
```javascript
// The reference server for the loan calculator in JavaScript, built on Express.
// Start it from the ch01-http-in-one-page/samples/javascript folder with `node ch01-reference-server/server.js`.
// It listens on http://localhost:5000, the address the lessons use. Its responses match the C# reference server.
import express from 'express';

const app = express();

// Read every body as text, so the checks below run in the order the specification gives.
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
~~~

## What to notice

* Ping is a `GET`, and it takes no body. Test is a `POST`, because it receives something the server will process.
* Test checks the `Content-Type` header before it reads the body. A request that isn't `application/json` gets a `415`, and the server never tries to parse it.
* `RequestId` is required. The server copies it into the response, so a caller can match each response to the request that produced it.
* Every error response has the same shape: `Success` is `false`, and `Errors` lists the problems. Chapter 6 explains why every response uses this shape.
* The JSON uses PascalCase names on the wire, even though each language writes its own properties in its own style.
