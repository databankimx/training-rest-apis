# Read the Loan Terms

~~~paths
@all
The endpoint now reads the loan terms from the request. The body checks from Chapter 1 run first, and then the terms go into the library's calculation. The answer carries the `RequestId` back, the same as Test does.

This step doesn't check the terms yet. A request that leaves out a term fails with a server error. The next step adds those checks.

@csharp
**Replace** `ReferenceServer\Controllers\CalculatorController.cs` with this file. The `CalculatePayment` method now reads the body and turns it into a `LoanRequest`, the request shape from the library. The body checks you wrote in Chapter 1 run first:

```csharp
using System.Text.Json;
using LoanCalculator;
using Microsoft.AspNetCore.Mvc;

namespace LoanCalculator.Ch01.ReferenceServer.Controllers;

// The calculation endpoints. They store nothing: each one takes the loan terms and returns the result.
public sealed class CalculatorController : ApiControllerBase
{
    // POST /calculate-payment reads the loan terms from the body and works out the monthly payment.
    [HttpPost("calculate-payment")]
    public async Task<IActionResult> CalculatePayment()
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
        LoanRequest loan = body.Value.Deserialize<LoanRequest>()!;
        decimal payment = Payment.MonthlyPaymentFor(loan.Amount, loan.AnnualRate, loan.TermMonths);
        return Ok(new PaymentResponse { RequestId = requestId, MonthlyPayment = payment });
    }
}
```

The payment still comes from `Payment.MonthlyPaymentFor`. The difference is that the terms now come from the caller.

Restart the server with `dotnet run` from `ReferenceServer`.

@python
**Replace** the contents of `ch01_reference_server\app.py` with this file:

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
from loancalculator.payment import monthly_payment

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


@app.post("/calculate-payment")
async def calculate_payment(request: Request):
    if not is_json(request):
        return unsupported_type()
    try:
        body = json.loads(await request.body())
    except ValueError:
        return rejected(400, None, ["The body must be valid JSON."])
    if not isinstance(body, dict):
        return rejected(400, None, ["The body must be a JSON object."])
    request_id = body.get("RequestId")
    if not (isinstance(request_id, str) and request_id.strip()):
        return rejected(400, None, ["RequestId is required."])
    payment = monthly_payment(body["Amount"], body["AnnualRate"], body["TermMonths"])
    return JSONResponse({"RequestId": request_id, "Success": True, "Errors": [], "MonthlyPayment": float(payment)})


if __name__ == "__main__":
    uvicorn.run(app, host="localhost", port=5000)
```

The route runs the Chapter 1 checks, reads the terms from the body, and passes them to `monthly_payment`.

Restart the server with `python -m ch01_reference_server.app`.

@javascript
**Replace** the contents of `server.js` with this file:

```javascript
// The reference server for the loan calculator in JavaScript, built on Express.
// Start it from your project folder with `node server.js`.
// It listens on http://localhost:5000.
import express from "express";
import { monthlyPayment } from "./loancalculator/payment.js";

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

// POST /calculate-payment reads the loan terms from the body and works out the monthly payment.
app.post("/calculate-payment", (req, res) => {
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
  const requestId = body.RequestId;
  if (typeof requestId !== "string" || requestId.trim() === "") {
    return rejected(res, 400, null, ["RequestId is required."]);
  }
  const payment = monthlyPayment(body.Amount, body.AnnualRate, body.TermMonths);
  res.json({ RequestId: requestId, Success: true, Errors: [], MonthlyPayment: Number(payment.toString()) });
});

app.listen(5000, "localhost", () => {
  console.log("Now listening on http://localhost:5000");
});
```

The route runs the Chapter 1 checks, reads the terms from the body, and passes them to `monthlyPayment`.

Restart the server with `node server.js`.

@all
## Try it

Start the server with the command from your language's tab above, and wait for its listening message.

Send a request with a larger loan, 250000 at 0.045 for 360 months:

```pwsh
curl.exe -i -X POST http://localhost:5000/calculate-payment -H "Content-Type: application/json" -d '{"RequestId":"123ABC","Amount":250000,"AnnualRate":0.045,"TermMonths":360}'
```

The answer is `200 OK`, and the payment is for the terms you sent:

```json
{"RequestId":"123ABC","Success":true,"Errors":[],"MonthlyPayment":1266.71}
```

The request editor in the source pane also works. Its starting values give `860.66`, so change the amount or the rate and press **Send** to see the answer change.

## Check it automatically

The check sends a different set of terms from the last step, so it passes only if the server reads the terms from the request. The answer must be `1266.71`. Keep the server running in one terminal, and run the check from a second terminal.

@csharp
Create `ReferenceServer.Tests\CalculatorTests.cs` in the test project you made in Chapter 1, with this code. If the file is there from an earlier step in this chapter, replace its contents:

```csharp
// Automatic check for the calculate-payment stage. The server must already be running on port 5000.
using System.Text;
using System.Text.Json;
using NUnit.Framework;

namespace LoanCalculator.Ch02.Tests;

[TestFixture]
public class CalculatorTests
{
    private static readonly HttpClient Client = new() { BaseAddress = new Uri("http://localhost:5000") };

    [Test]
    public async Task Calculate_payment_uses_the_terms_it_is_sent()
    {
        var content = new StringContent("""{"RequestId":"123ABC","Amount":250000,"AnnualRate":0.045,"TermMonths":360}""", Encoding.UTF8, "application/json");
        var response = await Client.PostAsync("/calculate-payment", content);
        Assert.That((int)response.StatusCode, Is.EqualTo(200));
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.That(document.RootElement.GetProperty("MonthlyPayment").GetDecimal(), Is.EqualTo(1266.71m));
    }
}
```

Start the server with `dotnet run` in the `ReferenceServer` folder, and keep it running. From the solution folder, in a second PowerShell 7 window, run:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 1`.

@python
Replace the contents of `tests\test.py` with this file. If you don't have the file yet, create it in your project's `tests` folder:

```python
# Automatic check for the calculate-payment stage. The server must already be running on port 5000.
import json
import urllib.request

BASE = "http://localhost:5000"


def test_calculate_payment_uses_the_terms_it_is_sent():
    body = json.dumps({"RequestId": "123ABC", "Amount": 250000, "AnnualRate": 0.045, "TermMonths": 360}).encode("utf-8")
    request = urllib.request.Request(f"{BASE}/calculate-payment", data=body, headers={"Content-Type": "application/json"}, method="POST")
    with urllib.request.urlopen(request, timeout=5) as response:
        assert response.status == 200
        answer = json.loads(response.read().decode("utf-8"))
    assert answer["MonthlyPayment"] == 1266.71
```

With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `1 passed`.

@javascript
Replace the contents of `tests\test.js` with this file. If you don't have the file yet, create it in your project's `tests` folder:

```javascript
// Automatic check for the calculate-payment stage. The server must already be running on port 5000.
import { test } from "node:test";
import assert from "node:assert/strict";

const BASE = "http://localhost:5000";

test("calculate-payment uses the terms it is sent", async () => {
  const response = await fetch(`${BASE}/calculate-payment`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ RequestId: "123ABC", Amount: 250000, AnnualRate: 0.045, TermMonths: 360 }),
  });
  assert.equal(response.status, 200);
  const answer = await response.json();
  assert.equal(answer.MonthlyPayment, 1266.71);
});
```

With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 1`.

~~~
