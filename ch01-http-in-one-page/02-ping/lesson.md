# Ping

Ping is the simplest endpoint in the API. It takes no body and answers with one line of text that says the server is online. Because it's so small, it lets you check every part of the setup before any calculation enters the picture: the address, the routing, and the response.

## C#

**Replace** the contents of `ReferenceServer\Program.cs` with this file:

```csharp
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
```

The file does four jobs, and each one is a design decision:

* `UseUrls` fixes the address at `http://localhost:5000`. Every lesson sends its requests there, so a server on another port would break them all.
* `AddControllers` turns on the controller system, the part of ASP.NET Core that finds the methods that answer requests.
* `AddJsonOptions` keeps property names in PascalCase, such as `RequestId`. The specification names the fields in PascalCase, so the wire format has to match it. Without this setting, C# would send `requestId`.
* `MapControllers` connects each route to the controller method that answers it. `Run` starts the server and keeps it running until you stop it.

**Create** `ReferenceServer\Controllers\CoreController.cs` with this file:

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
}
```

Each part of this file also makes a design choice:

* The namespace matches the folder, as C# expects. It starts with `LoanCalculator` so the controller can see the shared types, and it includes `Ch01` so this copy never clashes with another chapter's server.
* `CoreController` is a class that groups endpoints. Its methods answer the requests. A new part of the API gets a new controller, and the routes stay easy to find.
* `[HttpGet("ping")]` says that `GET /ping` runs `Ping`. The route lives next to the method that answers it, so the two can't drift apart.
* `Ping` answers with `text/plain`, not JSON. The answer is for a person or a monitor to read, not for a program to parse.

**Run** the server from the `ReferenceServer` folder:

```pwsh
dotnet run
```

Wait until the output says it's listening on `http://localhost:5000`.

## Python

**Create** `ch01_reference_server\app.py` with this file:

```python
"""The reference server for the loan calculator in Python, built on FastAPI.

Start it from the ch01-http-in-one-page/my-server folder with `python -m ch01_reference_server.app`.
"""
from datetime import datetime, timezone

import uvicorn
from fastapi import FastAPI
from fastapi.responses import PlainTextResponse

app = FastAPI(title="Loan Calculator", version="1.0")


@app.get("/")
def index():
    return PlainTextResponse("Loan Calculator reference server. Try GET /ping.")


@app.get("/ping")
def ping():
    stamp = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    return PlainTextResponse(f"{stamp} - Loan Calculator is online")


if __name__ == "__main__":
    uvicorn.run(app, host="localhost", port=5000)
```

Each part of this file also makes a design choice:

* `app = FastAPI(...)` creates the application. Every route you define attaches to this object, so it's the one place where the API's routes live.
* `@app.get("/ping")` says that `GET /ping` runs the `ping` function. As in C#, the route sits next to the code that answers it.
* `PlainTextResponse` sends the answer as text, for the same reason Ping is text in C#.
* The time is in UTC and ends with `Z`. A caller in any time zone can read it without guessing the offset.
* The `if __name__ == "__main__":` line starts the server only when you run this file as a program. Another file can import the module without starting a second server.

**Run** the server from the `my-server` folder:

```pwsh
python -m ch01_reference_server.app
```

Wait until the output says `Uvicorn running on http://localhost:5000`.

## JavaScript

**Create** `server.js` with this file, in the `my-server` folder:

```javascript
// The reference server for the loan calculator in JavaScript, built on Express.
// Start it from the ch01-http-in-one-page/my-server folder with `node server.js`.
import express from 'express';

const app = express();

// GET / answers with a short hint, so a browser has something to show.
app.get('/', (req, res) => {
  res.type('text/plain').send('Loan Calculator reference server. Try GET /ping.');
});

// GET /ping answers with the current time and the words "online".
app.get('/ping', (req, res) => {
  const stamp = new Date().toISOString().replace(/\.\d{3}Z$/, 'Z');
  res.type('text/plain').send(`${stamp} - Loan Calculator is online`);
});

app.listen(5000, 'localhost', () => {
  console.log('Now listening on http://localhost:5000');
});
```

Each part of this file also makes a design choice:

* `express()` creates the application, and every route attaches to it, as in the other two languages.
* `app.get("/ping", ...)` says that `GET /ping` runs the function that follows. The route and its answer stay together.
* `res.type("text/plain")` sets the `Content-Type` header, so a caller knows the body is text and not JSON.
* `app.listen(5000, "localhost", ...)` is where the address is set. The callback prints one line so you know the server is up.

**Run** the server from the `my-server` folder:

```pwsh
node server.js
```

Wait until the output says `Now listening on http://localhost:5000`.

## Try it

Keep the server running, and open a second terminal in the course folder. Send a Ping request:

```pwsh
curl.exe -i http://localhost:5000/ping
```

The start line should say `HTTP/1.1 200 OK`, and the body should be one line like this, with your own time:

```text
2026-12-09T21:40:08Z - Loan Calculator is online
```

Then ask for the root address, which every server answers with a short hint:

```pwsh
curl.exe http://localhost:5000/
```

Stop the server with Ctrl+C before you change the file in the next step. You'll start it again there.
