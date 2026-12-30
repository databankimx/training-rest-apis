~~~paths
@all
# The Start-Up Code

A server is a program that waits for requests and answers them. Before it can answer anything, it needs three things: an address to wait on, an application that knows its routes, and a line of code that starts the waiting. This step writes those three things and one route, `GET /`, so you can see the server answer.

The address is `http://localhost:5000`. Every lesson in the course sends its requests there. The port number is an agreement, not a rule of the internet. A different number would work for your own tests, but the later lessons would fail.

@csharp
The start-up code lives in `ReferenceServer\Program.cs`. Replace the template's contents with the three pieces below, in this order.

The first piece creates the builder and fixes the address. The server must listen on port 5000, so the address is set here:

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://localhost:5000");
```

The second piece turns on controllers. A controller is a class that groups endpoints, and this line lets the server find them. The options that follow keep property names as C# writes them, so the API sends `RequestId` and not `requestId`:

```csharp
builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.PropertyNamingPolicy = null;
});
```

The third piece builds the application, connects the controllers to their routes, and starts the server:

```csharp
var app = builder.Build();
app.MapControllers();
app.Run();
```

`Run` keeps the server going until you stop it. Nothing after it runs until then.

The route goes in a controller file of its own. Create `ReferenceServer\Controllers\CoreController.cs`, and put the class in a namespace and a controller, as the complete files sub-lesson shows. The method that answers the route is:

```csharp
// GET / answers with a short line, so a browser has something to show.
[HttpGet("")]
public ContentResult Index() =>
    Content("Loan Calculator reference server.", "text/plain");
```

`[HttpGet("")]` says that a `GET` to the root address runs `Index`. The route sits next to the code that answers it, so the two can't drift apart.

@python
The start-up code lives in `ch01_reference_server\app.py`. Create that file in your project. It has three pieces, in this order.

The first piece imports what the server needs and creates the application. Every route you define attaches to this one object:

```python
import uvicorn
from fastapi import FastAPI
from fastapi.responses import PlainTextResponse

app = FastAPI(title="Loan Calculator", version="1.0")
```

The second piece is the route. The decorator says that a `GET` to `/` runs the function under it:

```python
@app.get("/")
def index():
    return PlainTextResponse("Loan Calculator reference server.")
```

`PlainTextResponse` sends the answer as text, not JSON. A browser can show it, and a person can read it.

The third piece starts the server. It fixes the address at `localhost` and port 5000:

```python
if __name__ == "__main__":
    uvicorn.run(app, host="localhost", port=5000)
```

The `if __name__ == "__main__":` line means the server starts only when you run this file as a program. Another file can import the module without starting a second server.

The folder also needs `ch01_reference_server\__init__.py`. It is almost empty, and it holds one comment, which is deliberate. Open that file, which you created in the lesson "Create Your Project", and add this comment to it. The comment says why the file has no code:

```python
# This file is intentionally almost empty. Its only job is to tell Python that
# ch01_reference_server is a package, so that `python -m ch01_reference_server.app`
# can find app.py. Leave it in place, even though it has no code.
```

@javascript
The start-up code lives in `server.js`, in your project folder. Create that file. It has three pieces, in this order.

The first piece imports Express and creates the application. Every route attaches to this one object:

```javascript
import express from "express";

const app = express();
```

The second piece is the route. `app.get("/", ...)` says that a `GET` to `/` runs the function that follows it:

```javascript
app.get("/", (req, res) => {
  res.type("text/plain").send("Loan Calculator reference server.");
});
```

`res.type("text/plain")` sets the `Content-Type` header, so a caller knows the body is text and not JSON.

The third piece starts the server. `app.listen` fixes the address at `localhost` and port 5000, and its callback prints one line so you know the server is up:

```javascript
app.listen(5000, "localhost", () => {
  console.log("Now listening on http://localhost:5000");
});
```

@all
## Run it

Start the server, then check it from outside.

@csharp
Click **Start server** in the lesson runner. If you prefer a terminal, open PowerShell 7 in the `ReferenceServer` folder and run:

```pwsh
dotnet run
```

Expect a line that says the server is now listening on `http://localhost:5000`.

@python
Click **Start server** in the lesson runner. If you prefer a terminal, open PowerShell 7 in your project folder, activate the environment, and run:

```pwsh
python -m ch01_reference_server.app
```

Expect a line that says `Uvicorn running on http://localhost:5000`.

@javascript
Click **Start server** in the lesson runner. If you prefer a terminal, open PowerShell 7 in your project folder and run:

```pwsh
node server.js
```

Expect a line that says `Now listening on http://localhost:5000`.

@all
Leave the server running. Open a second PowerShell 7 window, which is outside the lesson runner, and ask for the root address:

```pwsh
curl.exe -i http://localhost:5000/
```

The first line of the answer should be `HTTP/1.1 200 OK`. The body should be the hint:

```text
Loan Calculator reference server.
```

Then click **Test** in the lesson runner. The check sends the same request and passes when the answer is `200 OK` and the body contains the hint. Expect the output to report the check as passed.

Click **Stop server** before you move on. The next step adds to this file, and the server will start again there.
@all
## Check it in your own project

The lesson runner runs this check when you click **Test**. You can also run the same check yourself, from a test file in your own project, which is how a real project does it. Keep the server running while you do.

@csharp
Create a test project next to the server. In Visual Studio, choose **File > New > Project**, search for **NUnit Test Project**, choose the C# template, and click **Next**. Name it **ReferenceServer.Tests**. If Visual Studio offers **Add to solution**, choose it. On the **Additional information** page, set **Framework** to **.NET 10.0 (Long Term Support)**, leave the other options at their defaults, and click **Create**.

Delete the template's `UnitTest1.cs`, and create `ReferenceServer.Tests\StartUpTests.cs` with this code:

```csharp
// Automatic check for the start-up stage. The server must already be running on port 5000.
using NUnit.Framework;

namespace LoanCalculator.Ch01.Tests;

[TestFixture]
public class StartUpTests
{
    private static readonly HttpClient Client = new() { BaseAddress = new Uri("http://localhost:5000") };

    [Test]
    public async Task Root_answers_200_with_the_hint()
    {
        var response = await Client.GetAsync("/");
        Assert.That((int)response.StatusCode, Is.EqualTo(200));
        var body = await response.Content.ReadAsStringAsync();
        Assert.That(body, Does.Contain("Loan Calculator reference server"));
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
# Automatic check for the start-up stage. The server must already be running on port 5000.
import urllib.request

BASE = "http://localhost:5000"


def test_root_answers_200_with_the_hint():
    with urllib.request.urlopen(f"{BASE}/", timeout=5) as response:
        assert response.status == 200
        body = response.read().decode("utf-8")
    assert "Loan Calculator reference server" in body
```

With the server running, open a second PowerShell 7 window, go to your project folder, and run:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `1 passed`.

@javascript
Create a `tests` folder in your project, and add `tests\test.js` with this code:

```javascript
// Automatic check for the start-up stage. The server must already be running on port 5000.
import { test } from "node:test";
import assert from "node:assert/strict";

const BASE = "http://localhost:5000";

test("the root address answers 200 with the hint", async () => {
  const response = await fetch(`${BASE}/`);
  assert.equal(response.status, 200);
  assert.match(await response.text(), /Loan Calculator reference server/);
});
```

With the server running, open a second PowerShell 7 window, go to your project folder, and run:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 1`.

~~~
