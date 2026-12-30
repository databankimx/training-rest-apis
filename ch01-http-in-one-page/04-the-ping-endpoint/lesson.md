~~~paths
@all
# The Ping Endpoint

Ping is the simplest endpoint in the API. It takes no body and answers with one line of text: the current time in UTC, then the words "online". It lets you check the whole setup before any calculation enters the picture: the address, the routing, and the response.

The time is in UTC and ends with a `Z`. Read it in any time zone and you get the same text. It also sorts in time order, so a log of Ping answers reads cleanly.

Ping answers with text, not JSON. The answer is for a person or a monitor to read, so there is no object to parse.

@csharp
Ping is a second method in `CoreController`. Before you add it, put one `using` line at the top of `ReferenceServer\Controllers\CoreController.cs`, so the method can format the time:

```csharp
using System.Globalization;
```

Then add this method below `Index`:

```csharp
// GET /ping answers with the current time and the words "online".
[HttpGet("ping")]
public ContentResult Ping()
{
    string stamp = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
    return Content($"{stamp} - Loan Calculator is online", "text/plain");
}
```

`CultureInfo.InvariantCulture` keeps the format the same on every computer, whatever language the machine uses. The `'Z'` in the format string is written in quotes, so it appears as a plain letter.

@python
Ping is a second function in `ch01_reference_server\app.py`. Before you add it, put one `import` line at the top of the file, beside the others, so the function can read the clock:

```python
from datetime import datetime, timezone
```

Then add this function below `index`:

```python
@app.get("/ping")
def ping():
    stamp = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    return PlainTextResponse(f"{stamp} - Loan Calculator is online")
```

`datetime.now(timezone.utc)` asks for the time in UTC. Without the `timezone.utc` part, Python would use the computer's local time, and the `Z` at the end would be a lie.

@javascript
Ping is a second route in `server.js`. Add this route below the root route, before `app.listen`:

```javascript
// GET /ping answers with the current time and the words "online".
app.get("/ping", (req, res) => {
  const stamp = new Date().toISOString().replace(/\.\d{3}Z$/, "Z");
  res.type("text/plain").send(`${stamp} - Loan Calculator is online`);
});
```

`toISOString` already produces UTC. The `replace` call removes the milliseconds, so the stamp matches the other two languages: seconds, then `Z`.

@all
## Run it

Start the server, then check the new route from outside.

@csharp
Click **Start server** in the lesson runner, or run `dotnet run` in the `ReferenceServer` folder in PowerShell 7. Expect a line that says the server is now listening on `http://localhost:5000`.

@python
Click **Start server** in the lesson runner, or run `python -m ch01_reference_server.app` in your project folder in PowerShell 7. Expect a line that says `Uvicorn running on http://localhost:5000`.

@javascript
Click **Start server** in the lesson runner, or run `node server.js` in your project folder in PowerShell 7. Expect a line that says `Now listening on http://localhost:5000`.

@all
Leave the server running. Open a second PowerShell 7 window, which is outside the lesson runner, and ask for Ping:

```pwsh
curl.exe -i http://localhost:5000/ping
```

The first line of the answer should be `HTTP/1.1 200 OK`. The body should be one line, with your own time:

```text
2026-12-23T13:52:08Z - Loan Calculator is online
```

Then click **Test** in the lesson runner. The check sends `GET /ping` and passes when the answer is `200 OK` and the body contains the online line. Expect the output to report the check as passed.

Click **Stop server** when you're done.
@all
## Check it in your own project

The lesson runner runs this check when you click **Test**. You can also run the same check yourself, from a test file in your own project, which is how a real project does it. Keep the server running while you do.

@csharp
Create a test project next to the server. In Visual Studio, choose **File > New > Project**, search for **NUnit Test Project**, choose the C# template, and click **Next**. Name it **ReferenceServer.Tests**. If Visual Studio offers **Add to solution**, choose it. On the **Additional information** page, set **Framework** to **.NET 10.0 (Long Term Support)**, leave the other options at their defaults, and click **Create**.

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

With the server running, open a second PowerShell 7 window, go to the solution folder, and run:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 1`.

@python
Install pytest into your project's environment, with the environment active:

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

With the server running, open a second PowerShell 7 window, go to your project folder, and run:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `1 passed`.

@javascript
Create a `tests` folder in your project, and add `tests\test.js` with this code:

```javascript
// Automatic check for the Ping stage. The server must already be running on port 5000.
import { test } from "node:test";
import assert from "node:assert/strict";

const BASE = "http://localhost:5000";

test("Ping answers 200 with the online line", async () => {
  const response = await fetch(`${BASE}/ping`);
  assert.equal(response.status, 200);
  assert.match(await response.text(), /Loan Calculator is online/);
});
```

With the server running, open a second PowerShell 7 window, go to your project folder, and run:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 1`.

~~~
