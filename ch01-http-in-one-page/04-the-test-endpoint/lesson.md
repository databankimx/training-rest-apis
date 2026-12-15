# The Test Endpoint, Without Checks

~~~paths
@all
Test is the second core endpoint. It takes a request object, reads the `RequestId` from it, and sends the same `RequestId` back. That's all it does, so it's the simplest endpoint that reads a body. You'll write it in two passes. This pass trusts the body completely, so you'll see what happens when a caller sends something unexpected. The next step adds the checks.

Test is a `POST`, not a `GET`. The method says what the request is for. A `GET` only reads, and Test receives a body that the server processes, so `POST` is the right method. Chapter 4 covers methods in full.

@csharp
**Replace** the contents of `ReferenceServer\Controllers\CoreController.cs` with this file. It keeps Ping and adds `Test`:

```csharp
using System.Globalization;
using System.Text.Json;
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
}
```

The new method reads the body as text, parses it as JSON, and pulls out `RequestId`. It returns the same `RequestId` in the answer. Two lines carry the design, and both are trusting: `JsonDocument.Parse` assumes the body is valid JSON, and `GetProperty` assumes `RequestId` exists. Neither assumption holds for every caller.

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


@app.get("/")
def index():
    return PlainTextResponse("Loan Calculator reference server. Try GET /ping.")


@app.get("/ping")
def ping():
    stamp = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    return PlainTextResponse(f"{stamp} - Loan Calculator is online")


# POST /test reads the body and echoes the RequestId back. This version trusts the body completely.
@app.post("/test")
async def test(request: Request):
    body = json.loads(await request.body())
    return JSONResponse({"RequestId": body["RequestId"], "Success": True, "Errors": []})


if __name__ == "__main__":
    uvicorn.run(app, host="localhost", port=5000)
```

The new `test` function reads the body and parses it with `json.loads`. Then it reads `body["RequestId"]` directly, which assumes the key exists.

Restart the server with `python -m ch01_reference_server.app`.

@javascript
**Replace** the contents of `server.js` with this file:

```javascript
// The reference server for the loan calculator in JavaScript, built on Express.
// Start it from your project folder with `node server.js`.
import express from "express";

const app = express();

// Read every body as text. JSON.parse turns the text into an object when we need it.
app.use(express.text({ type: () => true, limit: "1mb" }));

app.get("/", (req, res) => {
  res.type("text/plain").send("Loan Calculator reference server. Try GET /ping.");
});

app.get("/ping", (req, res) => {
  const stamp = new Date().toISOString().replace(/\.\d{3}Z$/, "Z");
  res.type("text/plain").send(`${stamp} - Loan Calculator is online`);
});

// POST /test reads the body and echoes the RequestId back. This version trusts the body completely.
app.post("/test", (req, res) => {
  const body = JSON.parse(req.body);
  res.json({ RequestId: body.RequestId, Success: true, Errors: [] });
});

app.listen(5000, "localhost", () => {
  console.log("Now listening on http://localhost:5000");
});
```

The first line of the new code reads every body as text, whatever its `Content-Type`. The route then calls `JSON.parse` and reads `body.RequestId` directly, with no checks.

Restart the server with `node server.js`.

@all
## Try it

Start the server with the command from your language's tab above, and wait for its listening message. Stop the old copy first with Ctrl+C if it's still running.

Then send a good request first. You can also press Send a request... in the source pane. It opens an editor with the request, where Generate RequestId fills in a new value, and the server's answer appears under the button:

```pwsh
curl.exe -i -X POST http://localhost:5000/test -H "Content-Type: application/json" -d '{"RequestId":"123ABC"}'
```

The response is `200 OK`, and the body repeats the `RequestId`:

```json
{"RequestId":"123ABC","Success":true,"Errors":[]}
```

Now send three bad requests. Each one breaks the design in a different way.

First, a body with no `RequestId`:

```pwsh
curl.exe -i -X POST http://localhost:5000/test -H "Content-Type: application/json" -d '{"Amount":10000}'
```

Second, a body that isn't JSON:

```pwsh
curl.exe -i -X POST http://localhost:5000/test -H "Content-Type: application/json" -d '{"RequestId":'
```

Third, a body that's valid JSON but not an object:

```pwsh
curl.exe -i -X POST http://localhost:5000/test -H "Content-Type: application/json" -d '[1]'
```

Look at what each server returns:

* C# and Python answer `500 Internal Server Error`. The server crashed on a request it should have refused.
* JavaScript answers `200 OK` for the missing `RequestId`, with no `RequestId` in the body. That's worse than a crash, because the caller believes the request worked.

Neither answer is what a caller needs. A bad request should get a `400` and an `Errors` list that names the problem. The fault isn't in one language. It's in the design of this first version, which trusts the body. The next step adds the checks, in the order the design requires.
~~~
