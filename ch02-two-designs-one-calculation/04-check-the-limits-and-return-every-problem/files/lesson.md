~~~paths
@all
Copy these complete files into your project. Each block is the whole file. Replace any file you already have with the same name.

@csharp
`ReferenceServer\Program.cs`

```csharp
using LoanCalculator;

// Ping. It listens on http://localhost:5000, the address the lessons use.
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

`ReferenceServer\Requests.cs`

```csharp
using System.Text.Json;
using Microsoft.AspNetCore.Http;

namespace LoanCalculator.Ch01.ReferenceServer;

// Checks on the request body. Each check adds its message to the errors list.
public static class Requests
{
    // Checks the Content-Type header. Returns true only when the media type is application/json.
    // Parameters such as charset=utf-8 are allowed, and capital letters don't matter.
    public static bool IsJson(HttpRequest request)
    {
        string? mediaType = request.ContentType?.Split(';')[0].Trim();
        return string.Equals(mediaType, "application/json", StringComparison.OrdinalIgnoreCase);
    }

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

    // The one rule for RequestId: it can't be blank. The body and the URL both use it.
    public static bool IsValidRequestId(string? value) => !string.IsNullOrWhiteSpace(value);

    // Checks that RequestId is present, is a string, and isn't blank. Returns null and adds the message when it fails.
    public static string? ReadRequestId(JsonElement body, List<string> errors)
    {
        if (body.TryGetProperty("RequestId", out var element)
            && element.ValueKind == JsonValueKind.String
            && IsValidRequestId(element.GetString()))
        {
            return element.GetString();
        }
        errors.Add("RequestId is required.");
        return null;
    }

    // Reads RequestId when the request sends one. It's optional, so a missing one is not an error.
    // A RequestId that is sent must be text that isn't blank. Returns null when there is none, or when it fails.
    public static string? ReadOptionalRequestId(JsonElement body, List<string> errors)
    {
        if (!body.TryGetProperty("RequestId", out var element))
        {
            return null;
        }
        if (element.ValueKind == JsonValueKind.String && IsValidRequestId(element.GetString()))
        {
            return element.GetString();
        }
        errors.Add("RequestId must be text that isn't blank.");
        return null;
    }
}
```

`ReferenceServer\Controllers\ApiControllerBase.cs`

```csharp
using LoanCalculator;
using Microsoft.AspNetCore.Mvc;

namespace LoanCalculator.Ch01.ReferenceServer.Controllers;

// The shared base for every controller. Every error answer goes through Rejected.
public abstract class ApiControllerBase : ControllerBase
{
    // Builds the error answer: the status, the RequestId if there is one, Success set to false, and the errors.
    protected IActionResult Rejected(int status, string? requestId, List<string> errors) =>
        StatusCode(status, new ResponseBase { RequestId = requestId, Success = false, Errors = errors });
}
```

`ReferenceServer\Controllers\CoreController.cs`

```csharp
using System.Globalization;
using LoanCalculator;
using Microsoft.AspNetCore.Mvc;

namespace LoanCalculator.Ch01.ReferenceServer.Controllers;

// Ping and Test, the two core endpoints.
public sealed class CoreController : ApiControllerBase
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

    // POST /test checks the header, then the body, then RequestId before it uses them.
    [HttpPost("test")]
    public async Task<IActionResult> Test()
    {
        if (!Requests.IsJson(Request))
        {
            return Rejected(415, null, new List<string> { "The Content-Type must be application/json." });
        }
        var errors = new List<string>();
        var body = await Requests.ReadBodyAsync(Request, errors);
        if (body is null)
        {
            return Rejected(400, null, errors);
        }
        string? requestId = Requests.ReadRequestId(body.Value, errors);
        if (requestId is null)
        {
            return Rejected(400, null, errors);
        }
        return Ok(new ResponseBase { RequestId = requestId, Success = true });
    }

    // GET /test/{requestId} takes RequestId from the address, and runs the same check.
    [HttpGet("test/{requestId}")]
    public IActionResult TestByUrl(string requestId)
    {
        if (!Requests.IsValidRequestId(requestId))
        {
            return Rejected(400, null, new List<string> { "RequestId is required." });
        }
        return Ok(new ResponseBase { RequestId = requestId, Success = true });
    }
}
```

`ReferenceServer\Controllers\CalculatorController.cs`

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
            return Rejected(415, null, new List<string> { "The Content-Type must be application/json." });
        }
        var errors = new List<string>();
        var body = await Requests.ReadBodyAsync(Request, errors);
        if (body is null)
        {
            return Rejected(400, null, errors);
        }
        string? requestId = Requests.ReadOptionalRequestId(body.Value, errors);
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        var termErrors = CheckTermsPresent(body.Value);
        if (termErrors.Count > 0)
        {
            return Rejected(400, requestId, termErrors);
        }
        LoanRequest loan = body.Value.Deserialize<LoanRequest>()!;
        var limitErrors = Validation.ValidateTerms(loan.Amount, loan.AnnualRate, loan.TermMonths);
        if (limitErrors.Count > 0)
        {
            return Rejected(400, requestId, limitErrors);
        }
        decimal payment = Payment.MonthlyPaymentFor(loan.Amount, loan.AnnualRate, loan.TermMonths);
        return Ok(new PaymentResponse { RequestId = requestId, MonthlyPayment = payment });
    }

    // Checks that each term is present and is a number, and that TermMonths is a whole number.
    // Returns one message for each problem found.
    private static List<string> CheckTermsPresent(JsonElement body)
    {
        var errors = new List<string>();
        foreach (string name in new[] { "Amount", "AnnualRate", "TermMonths" })
        {
            if (!body.TryGetProperty(name, out var value))
            {
                errors.Add($"{name} is required.");
            }
            else if (value.ValueKind != JsonValueKind.Number)
            {
                errors.Add($"{name} must be a number.");
            }
            else if (name == "TermMonths" && !value.TryGetInt32(out _))
            {
                errors.Add("TermMonths must be a whole number.");
            }
        }
        return errors;
    }
}
```

`ReferenceServer.Tests\CalculatorTests.cs`

```csharp
// Automatic check for the term checks. The server must already be running on port 5000.
using System.Text;
using System.Text.Json;
using NUnit.Framework;

namespace LoanCalculator.Ch02.Tests;

[TestFixture]
public class CalculatorTests
{
    private static readonly HttpClient Client = new() { BaseAddress = new Uri("http://localhost:5000") };

    [Test]
    public async Task Every_limit_problem_is_reported()
    {
        var content = new StringContent("""{"RequestId":"123ABC","Amount":0,"AnnualRate":2,"TermMonths":12}""", Encoding.UTF8, "application/json");
        var response = await Client.PostAsync("/calculate-payment", content);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var errors = document.RootElement.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()).ToList();
        Assert.That((int)response.StatusCode, Is.EqualTo(400));
        Assert.That(errors, Does.Contain("Amount must be greater than 0."));
        Assert.That(errors, Does.Contain("AnnualRate must be between 0 and 1."));
    }
}
```

@python
`ch01_reference_server\app.py`

```python
"""The reference server for the loan calculator in Python, built on FastAPI.

Start it from your project folder with `python -m ch01_reference_server.app`.
"""
import json
from datetime import datetime, timezone

import uvicorn
from fastapi import FastAPI, Request
from fastapi.responses import JSONResponse, PlainTextResponse
from loancalculator.payment import monthly_payment
from loancalculator.validation import validate_terms

app = FastAPI(title="Loan Calculator", version="1.0")


# Every error answer goes through this helper, so every error has the same shape.
def rejected(status, request_id, errors):
    body = {}
    if request_id is not None:
        body["RequestId"] = request_id
    body["Success"] = False
    body["Errors"] = errors
    return JSONResponse(body, status_code=status)


# The one rule for RequestId: it must be text, and it can't be blank. The body and the URL both use it.
def valid_request_id(value):
    return isinstance(value, str) and value.strip() != ""


@app.get("/")
def index():
    return PlainTextResponse("Loan Calculator reference server. Try GET /ping.")


@app.get("/ping")
def ping():
    stamp = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    return PlainTextResponse(f"{stamp} - Loan Calculator is online")


# POST /test checks the header, then the body, then RequestId before it uses them.
@app.post("/test")
async def test(request: Request):
    if request.headers.get("content-type", "").split(";")[0].strip().lower() != "application/json":
        return rejected(415, None, ["The Content-Type must be application/json."])
    try:
        body = json.loads(await request.body())
    except ValueError:
        return rejected(400, None, ["The body must be valid JSON."])
    if not isinstance(body, dict):
        return rejected(400, None, ["The body must be a JSON object."])
    request_id = body.get("RequestId")
    if not valid_request_id(request_id):
        return rejected(400, None, ["RequestId is required."])
    return JSONResponse({"RequestId": request_id, "Success": True, "Errors": []})


# GET /test/{request_id} takes RequestId from the address, and runs the same check.
@app.get("/test/{request_id}")
def test_by_url(request_id: str):
    if not valid_request_id(request_id):
        return rejected(400, None, ["RequestId is required."])
    return JSONResponse({"RequestId": request_id, "Success": True, "Errors": []})


# POST /calculate-payment reads the RequestId from the body when one is sent, and works out the payment for one fixed set of terms.
def check_terms_present(body: dict) -> list:
    """Checks that each term is present and is a number, and that TermMonths is a whole number."""
    errors = []
    for name in ("Amount", "AnnualRate", "TermMonths"):
        if name not in body:
            errors.append(f"{name} is required.")
        elif isinstance(body[name], bool) or not isinstance(body[name], (int, float)):
            errors.append(f"{name} must be a number.")
        elif name == "TermMonths" and not isinstance(body[name], int):
            errors.append("TermMonths must be a whole number.")
    return errors


@app.post("/calculate-payment")
async def calculate_payment(request: Request):
    if request.headers.get("content-type", "").split(";")[0].strip().lower() != "application/json":
        return rejected(415, None, ["The Content-Type must be application/json."])
    try:
        body = json.loads(await request.body())
    except ValueError:
        return rejected(400, None, ["The body must be valid JSON."])
    if not isinstance(body, dict):
        return rejected(400, None, ["The body must be a JSON object."])
    request_id = body.get("RequestId")
    if "RequestId" in body and not valid_request_id(request_id):
        return rejected(400, None, ["RequestId must be text that isn't blank."])
    term_errors = check_terms_present(body)
    if term_errors:
        return rejected(400, request_id, term_errors)
    limit_errors = validate_terms(body["Amount"], body["AnnualRate"], body["TermMonths"])
    if limit_errors:
        return rejected(400, request_id, limit_errors)
    payment = monthly_payment(body["Amount"], body["AnnualRate"], body["TermMonths"])
    # The answer repeats the RequestId only when the request sent one.
    answer = {"RequestId": request_id} if request_id is not None else {}
    answer.update({"Success": True, "Errors": [], "MonthlyPayment": float(payment)})
    return JSONResponse(answer)


if __name__ == "__main__":
    uvicorn.run(app, host="localhost", port=5000)
```

`ch01_reference_server\__init__.py`

```python
# This file is intentionally almost empty. Its only job is to tell Python that
# ch01_reference_server is a package, so that `python -m ch01_reference_server.app`
# can find app.py. Leave it in place, even though it has no code.
```

`tests\test.py`

```python
import json
import urllib.error
import urllib.request

BASE = "http://localhost:5000"


def post(body):
    data = json.dumps(body).encode("utf-8")
    request = urllib.request.Request(f"{BASE}/calculate-payment", data=data, headers={"Content-Type": "application/json"}, method="POST")
    try:
        with urllib.request.urlopen(request, timeout=5) as response:
            return response.status, json.loads(response.read().decode("utf-8"))
    except urllib.error.HTTPError as error:
        return error.code, json.loads(error.read().decode("utf-8"))


def test_every_limit_problem_is_reported():
    status, answer = post({"RequestId": "123ABC", "Amount": 0, "AnnualRate": 2, "TermMonths": 12})
    assert status == 400
    assert "Amount must be greater than 0." in answer["Errors"]
    assert "AnnualRate must be between 0 and 1." in answer["Errors"]
```

@javascript
`server.js`

```javascript
// The reference server for the loan calculator in JavaScript, built on Express.
// Start it from your project folder with `node server.js`.
import express from "express";
import { monthlyPayment } from "./loancalculator/payment.js";
import { validateTerms } from "./loancalculator/validation.js";

const app = express();
app.disable("x-powered-by");

// Read every body as text. JSON.parse turns the text into an object when we need it.
app.use(express.text({ type: () => true, limit: "1mb" }));

// Every error answer goes through this helper, so every error has the same shape.
function rejected(res, status, requestId, errors) {
  const body = {};
  if (requestId !== null) body.RequestId = requestId;
  body.Success = false;
  body.Errors = errors;
  res.status(status).json(body);
}

// The one rule for RequestId: it must be text, and it can't be blank. The body and the URL both use it.
function isValidRequestId(value) {
  return typeof value === "string" && value.trim() !== "";
}

app.get("/", (req, res) => {
  res.type("text/plain").send("Loan Calculator reference server. Try GET /ping.");
});

app.get("/ping", (req, res) => {
  const stamp = new Date().toISOString().replace(/\.\d{3}Z$/, "Z");
  res.type("text/plain").send(`${stamp} - Loan Calculator is online`);
});

// POST /test checks the header, then the body, then RequestId before it uses them.
app.post("/test", (req, res) => {
  if (!req.is("application/json")) {
    return rejected(res, 415, null, ["The Content-Type must be application/json."]);
  }
  let body;
  try {
    body = JSON.parse(req.body);
  } catch {
    return rejected(res, 400, null, ["The body must be valid JSON."]);
  }
  if (body === null || typeof body !== "object" || Array.isArray(body)) {
    return rejected(res, 400, null, ["The body must be a JSON object."]);
  }
  const requestId = body.RequestId;
  if (!isValidRequestId(requestId)) {
    return rejected(res, 400, null, ["RequestId is required."]);
  }
  res.json({ RequestId: requestId, Success: true, Errors: [] });
});

// GET /test/:requestId takes RequestId from the address, and runs the same check.
app.get("/test/:requestId", (req, res) => {
  const requestId = req.params.requestId;
  if (!isValidRequestId(requestId)) {
    return rejected(res, 400, null, ["RequestId is required."]);
  }
  res.json({ RequestId: requestId, Success: true, Errors: [] });
});

// Checks that each term is present and is a number, and that TermMonths is a whole number.
// Returns one message for each problem found.
function checkTermsPresent(body) {
  const errors = [];
  for (const name of ["Amount", "AnnualRate", "TermMonths"]) {
    const value = body[name];
    if (value === undefined) {
      errors.push(`${name} is required.`);
    } else if (typeof value !== "number") {
      errors.push(`${name} must be a number.`);
    } else if (name === "TermMonths" && !Number.isInteger(value)) {
      errors.push("TermMonths must be a whole number.");
    }
  }
  return errors;
}

// POST /calculate-payment reads the loan terms from the body and works out the monthly payment.
app.post("/calculate-payment", (req, res) => {
  if (!req.is("application/json")) {
    return rejected(res, 415, null, ["The Content-Type must be application/json."]);
  }
  let body;
  try {
    body = JSON.parse(req.body);
  } catch {
    return rejected(res, 400, null, ["The body must be valid JSON."]);
  }
  if (body === null || typeof body !== "object" || Array.isArray(body)) {
    return rejected(res, 400, null, ["The body must be a JSON object."]);
  }
  if (body.RequestId !== undefined && !isValidRequestId(body.RequestId)) {
    return rejected(res, 400, null, ["RequestId must be text that isn't blank."]);
  }
  const termErrors = checkTermsPresent(body);
  if (termErrors.length > 0) {
    return rejected(res, 400, body.RequestId, termErrors);
  }
  const limitErrors = validateTerms(body.Amount, body.AnnualRate, body.TermMonths);
  if (limitErrors.length > 0) {
    return rejected(res, 400, body.RequestId, limitErrors);
  }
  const payment = monthlyPayment(body.Amount, body.AnnualRate, body.TermMonths);
  res.json({ RequestId: body.RequestId, Success: true, Errors: [], MonthlyPayment: Number(payment.toString()) });
});

app.listen(5000, "localhost", () => {
  console.log("Now listening on http://localhost:5000");
});
```

`tests\test.js`

```javascript
// Automatic check for the limit checks. The server must already be running on port 5000.
import { test } from "node:test";
import assert from "node:assert/strict";

const BASE = "http://localhost:5000";

test("every limit problem is reported", async () => {
  const response = await fetch(`${BASE}/calculate-payment`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ RequestId: "123ABC", Amount: 0, AnnualRate: 2, TermMonths: 12 }),
  });
  assert.equal(response.status, 400);
  const answer = await response.json();
  assert.ok(answer.Errors.includes("Amount must be greater than 0."));
  assert.ok(answer.Errors.includes("AnnualRate must be between 0 and 1."));
});
```

~~~
