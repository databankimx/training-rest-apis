# The Same Check in the URL

~~~paths
@all
So far, Test is a `POST`. The caller puts the `RequestId` in the body, and the server reads it from there. That works, but the one value the call is about hides inside the body. This step adds a second way to ask the same question: `GET /test/{RequestId}`, where the value sits in the address.

The braces mark a placeholder. Replace `{RequestId}` with a real value, so `GET /test/123ABC` asks Test to answer for `123ABC`. The server takes the value from the path, and the method says what the call does.

## Safe methods

A method is *safe* when calling it doesn't change anything on the server. `GET` is safe. You can call `GET /test/123ABC` once or a hundred times, and the server ends up exactly as it started. Because a `GET` is safe, browsers, proxies, and caches can repeat it without worrying about side effects. That's why a browser can run a `GET` from the address bar, and why a browser asks before it resends a form that was `POST`ed.

A method is *idempotent* when repeating it has the same effect as doing it once. Every safe method is idempotent. `PUT` and `DELETE` are idempotent without being safe, because they change something, but repeating the change gives the same result. `POST` is neither, so a client that retries a `POST` after a timeout has to think about whether it might do the work twice.

Test doesn't change anything, so either method is a fair fit. The `GET` is the better fit, because the value it works on is part of the address. The `POST` stays, because it takes a whole request object in its body.

## Two doors into one answer

Both endpoints call the same function. The `POST` reads the `RequestId` from the body and passes it to that function. The `GET` reads it from the address and passes it to the same function. Neither one keeps its own copy of the rules, so the two can't drift apart. Think of the function as the room behind two doors.

The `GET` doesn't call the `POST` over the network. That would be a second request for every call, and the two answers could disagree without anyone noticing.

## Write the code

@csharp
**Replace** the contents of `ReferenceServer\Controllers\CoreController.cs` with this file. The new `TestByUrl` method takes the value from the path, and `Answer` is the shared function that both Test endpoints call:

```csharp
using System.Globalization;
using LoanCalculator;
using Microsoft.AspNetCore.Mvc;

namespace LoanCalculator.Ch01.ReferenceServer.Controllers;

// Ping, and the two Test endpoints. Both Test endpoints give the same answer.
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
        return Answer(requestId);
    }

    [HttpGet("test/{requestId}")]
    public IActionResult TestByUrl(string requestId) => Answer(requestId);

    // The one answer both Test endpoints give: the same RequestId, back as a successful response.
    private IActionResult Answer(string? requestId)
    {
        if (string.IsNullOrWhiteSpace(requestId))
        {
            return Rejected(400, null, new List<string> { "RequestId is required." });
        }
        return Ok(new ResponseBase { RequestId = requestId, Success = true });
    }
}
```

The attribute `[HttpGet("test/{requestId}")]` tells ASP.NET Core that the part of the path after `test/` arrives as the `requestId` parameter. The name inside the braces must match the parameter name in the method.

A blank value such as `%20`, which is a space, passes the route, so `Answer` gets a value to check. It rejects the blank value with the same `400` that the `POST` gives.

Restart the server with `dotnet run` from `ReferenceServer`.

@python
**Replace** the contents of `ch01_reference_server\app.py` with this file. The new `test_by_url` function takes the value from the path, and `test_answer` is the shared function that both Test endpoints call:

```python
"""The reference server for the loan calculator in Python, built on FastAPI.

Start it from your project folder with `python -m ch01_reference_server.app`.
It listens on http://localhost:5000.
"""
import json
from datetime import datetime, timezone

import uvicorn
from fastapi import FastAPI, Request
from fastapi.responses import JSONResponse, PlainTextResponse

# Without this setting, GET /test/ would redirect to /test. With it, a missing value gets a 404.
app = FastAPI(title="Loan Calculator", version="1.0", redirect_slashes=False)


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


def test_answer(request_id) -> JSONResponse:
    """The one answer both Test endpoints give: the same RequestId, back as a successful response."""
    if not (isinstance(request_id, str) and request_id.strip()):
        return rejected(400, None, ["RequestId is required."])
    return JSONResponse({"RequestId": request_id, "Success": True, "Errors": []})


@app.post("/test")
async def test(request: Request):
    if not is_json(request):
        return unsupported_type()
    try:
        body = json.loads(await request.body())
    except ValueError:
        return rejected(400, None, ["The body must be valid JSON."])
    if not isinstance(body, dict):
        return rejected(400, None, ["The body must be a JSON object."])
    return test_answer(body.get("RequestId"))


@app.get("/test/{request_id}")
def test_by_url(request_id: str):
    return test_answer(request_id)


if __name__ == "__main__":
    uvicorn.run(app, host="localhost", port=5000)
```

The path `"/test/{request_id}"` tells FastAPI that the part of the path after `test/` arrives as the `request_id` argument. The name inside the braces must match the argument name.

Restart the server with `python -m ch01_reference_server.app`.

@javascript
**Replace** the contents of `server.js` with this file. The new `app.get` line takes the value from the path, and `testAnswer` is the shared function that both Test routes call:

```javascript
// The reference server for the loan calculator in JavaScript, built on Express.
// Start it from your project folder with `node server.js`.
// It listens on http://localhost:5000.
import express from "express";

const app = express();

// Read every body as text, so the checks can run before any parsing.
app.use(express.text({ type: () => true, limit: "1mb" }));

function isJson(req) {
  return (req.headers["content-type"] ?? "").toLowerCase().startsWith("application/json");
}

function rejected(res, status, requestId, errors) {
  const body = {};
  if (requestId !== null) body.RequestId = requestId;
  body.Success = false;
  body.Errors = errors;
  res.status(status).json(body);
}

app.get("/", (req, res) => {
  res.type("text/plain").send("Loan Calculator reference server. Try GET /ping.");
});

app.get("/ping", (req, res) => {
  const stamp = new Date().toISOString().replace(/\.\d{3}Z$/, "Z");
  res.type("text/plain").send(`${stamp} - Loan Calculator is online`);
});

// The one answer both Test endpoints give: the same RequestId, back as a successful response.
function testAnswer(res, requestId) {
  if (typeof requestId !== "string" || requestId.trim() === "") {
    return rejected(res, 400, null, ["RequestId is required."]);
  }
  res.json({ RequestId: requestId, Success: true, Errors: [] });
}

app.post("/test", (req, res) => {
  if (!isJson(req)) {
    return rejected(res, 415, null, ["The Content-Type must be application/json."]);
  }
  let body;
  try {
    body = JSON.parse(req.body ?? "");
  } catch {
    return rejected(res, 400, null, ["The body must be valid JSON."]);
  }
  if (body === null || typeof body !== "object" || Array.isArray(body)) {
    return rejected(res, 400, null, ["The body must be a JSON object."]);
  }
  return testAnswer(res, body.RequestId);
});

app.get("/test/:requestId", (req, res) => testAnswer(res, req.params.requestId));

app.listen(5000, "localhost", () => {
  console.log("Now listening on http://localhost:5000");
});
```

The route `'/test/:requestId'` tells Express that the part of the path after `test/` arrives in `req.params.requestId`. The name after the colon must match the name you read from `req.params`.

Restart the server with `node server.js`.

@all
## Try it in the browser

Start the server with the command from your language's tab above, and wait for its listening message. If an old copy is still running, stop it first with Ctrl+C.

Open a browser and type this into the address bar:

```
http://localhost:5000/test/123ABC
```

The page shows the answer as text:

```json
{"RequestId":"123ABC","Success":true,"Errors":[]}
```

A browser doesn't show the status code, so use `curl.exe -i` to see it. The `-i` switch includes the headers in the output, and the first line holds the status:

```pwsh
curl.exe -i http://localhost:5000/test/123ABC
```

Now try a blank value. The `%20` is a space, and quoting the address keeps PowerShell from changing it:

```pwsh
curl.exe -i "http://localhost:5000/test/%20"
```

The answer is `400 Bad Request`, with the same message the `POST` gives for a missing `RequestId`.

Finally, leave out the value entirely:

```pwsh
curl.exe -i http://localhost:5000/test/
```

The answer is `404 Not Found`. The path `/test/` has no value, so no route matches it. The server doesn't guess, and it doesn't send you to another address.

The request editor in the source pane still sends a `POST`, so it works the same as before. Use the browser or `curl` to try the `GET`.
~~~
