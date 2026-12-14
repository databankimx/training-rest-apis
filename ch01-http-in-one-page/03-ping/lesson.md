# Ping

~~~paths
@all
Ping is the simplest endpoint in the API. It takes no body and answers with one line of text that says the server is online. Because it's so small, it lets you check every part of the setup before any calculation enters the picture: the address, the routing, and the response.

@csharp
**Replace** the contents of `ReferenceServer\Program.cs` with this file:

```csharp
using LoanCalculator;

// Ping and Test. It listens on http://localhost:5000, the address the lessons use.
var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://localhost:5000");

builder.Services.AddControllers().AddJsonOptions(options =>
{
    // Send property names exactly as they are written in C#.
    options.JsonSerializerOptions.PropertyNamingPolicy = null;
});

var app = builder.Build();
app.MapControllers();
app.Run();
```

The file does four jobs, and each one is a design decision:

* `UseUrls` fixes the address at `http://localhost:5000`. Every lesson sends its requests there, so a server on another port would break them all.
* `AddControllers` turns on the controller system, the part of ASP.NET Core that finds the methods that answer requests.
* `AddJsonOptions` keeps property names in PascalCase, such as `RequestId`. Without this setting, C# would send `requestId`, but the API uses `RequestId`.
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

**Run** the server from the `ReferenceServer` folder, and wait until the output says it's listening on `http://localhost:5000`:

```pwsh
dotnet run
```

@python
**Create** `ch01_reference_server\app.py` with this file:

```python
"""The reference server for the loan calculator in Python, built on FastAPI.

Start it from your project folder with `python -m ch01_reference_server.app`.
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

**Run** the server from your project folder, and wait until the output says `Uvicorn running on http://localhost:5000`:

```pwsh
python -m ch01_reference_server.app
```

@javascript
**Create** `server.js` in your project folder with this file:

```javascript
// The reference server for the loan calculator in JavaScript, built on Express.
// Start it from your project folder with `node server.js`.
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

**Run** the server from your project folder, and wait until the output says `Now listening on http://localhost:5000`:

```pwsh
node server.js
```

@all
## Try it

Start the server with the command from your language's tab above, and wait for its listening message. Then open a second terminal in the course folder and send a Ping request:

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

Keep the server running for the automatic check below.
~~~

## Check it automatically

The course has a check for this stage. It sends `GET /ping` to the server, and it passes when the answer is `200 OK` and the body contains the online line. You'll put the check in your own project and run it against the server that's already running. Keep the server running in one terminal, and run the check from a second terminal.

~~~paths
@all
The check is a short file of its own. The code below is the whole file, so copy it exactly as it's shown. The check doesn't start the server. It expects the server to be running on `http://localhost:5000`.

@csharp
The check goes in its own test project, next to the server. In Visual Studio, choose **File > New > Project**, search for **NUnit Test Project**, choose the C# template, and click **Next**. Name it **ReferenceServer.Tests**. If Visual Studio offers **Add to solution**, choose it, so the test project joins the **ReferenceServer** solution.

On the **Additional information** page, set **Framework** to **.NET 10.0 (Long Term Support)**, and leave every other option at its default. Click **Create**.

Delete the template's `UnitTest1.cs`, and create `ReferenceServer.Tests\PingTests.cs` with this code:

```csharp
// Automatic check for the Ping stage. The server must already be running on port 5000.
using NUnit.Framework;

namespace LoanCalculator.Ch01.Tests;

[TestFixture]
public class PingTests
{
    private static readonly HttpClient Client = new() { BaseAddress = new Uri("http://localhost:5000") };

    [Test]
    public async Task Ping_answers_200_with_the_online_line()
    {
        var response = await Client.GetAsync("/ping");
        Assert.That((int)response.StatusCode, Is.EqualTo(200));
        var body = await response.Content.ReadAsStringAsync();
        Assert.That(body, Does.Contain("Loan Calculator is online"));
    }
}
```

Start the server first with `dotnet run` in the `ReferenceServer` folder. Use that command, not F5, because F5 reads the launch settings you deleted. Then run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 1`.

@python
Install pytest into your project's environment, from the project folder with the environment active:

```pwsh
python -m pip install pytest
```

Create a `tests` folder in your project, and add `tests\test.py` with this code:

```python
# Automatic check for the Ping stage. The server must already be running on port 5000.
import urllib.request

BASE = "http://localhost:5000"


def test_ping_answers_200_with_the_online_line():
    with urllib.request.urlopen(f"{BASE}/ping", timeout=5) as response:
        assert response.status == 200
        body = response.read().decode("utf-8")
    assert "Loan Calculator is online" in body
```

Run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `1 passed`.

@javascript
Create a `tests` folder in your project, and add `tests\test.js` with this code:

```javascript
// Automatic check for the Ping stage. The server must already be running on port 5000.
import { test } from 'node:test';
import assert from 'node:assert/strict';

const BASE = 'http://localhost:5000';

test('Ping answers 200 with the online line', async () => {
  const response = await fetch(`${BASE}/ping`);
  assert.equal(response.status, 200);
  assert.match(await response.text(), /Loan Calculator is online/);
});
```

Run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 1`.

@all
## Summary

A check that passes means the server answered the way this stage says it should. Stop the server with Ctrl+C before you change the file in the next step. You'll start it again there.
~~~

Stop the server with Ctrl+C before you change the file in the next step. You'll start it again there.
