# Complete Files for Accept a Quote

~~~paths
@all
Copy the files below into your project. Each file is complete, so it replaces the copy you have from an earlier step. The diagram under each language shows where each file goes.

@csharp
Where the files go:

```text
ReferenceServer.Tests\
└── QuoteTests.cs   <- copy this file
ReferenceServer\
└── Controllers\
    └── QuotesController.cs   <- copy this file
```

### `ReferenceServer\Controllers\QuotesController.cs`

```csharp
using System.Globalization;
using System.Text.Json;
using LoanCalculator;
using Microsoft.AspNetCore.Mvc;

namespace LoanCalculator.Ch01.ReferenceServer.Controllers;

// The loan quote endpoints. The quotes live in QuoteStore, so they last only as long as the server runs.
public sealed class QuotesController : ApiControllerBase
{
    // The answer for a quote: the response base first, then the quote's own fields.
    private static object Answer(string? requestId, Quote quote) => new
    {
        RequestId = requestId,
        Success = true,
        Errors = new List<string>(),
        quote.Id,
        quote.Amount,
        quote.AnnualRate,
        quote.TermMonths,
        quote.MonthlyPayment,
        quote.Status,
    };

    // Reads the body and its RequestId. When the body isn't usable, the error answer comes back instead.
    private async Task<(JsonElement? Body, string? RequestId, IActionResult? Error)> ReadRequest()
    {
        if (!Requests.IsJson(Request))
        {
            return (null, null, RejectUnsupportedType());
        }
        var errors = new List<string>();
        var body = await Requests.ReadBodyAsync(Request, errors);
        if (body is null)
        {
            return (null, null, Rejected(400, null, errors));
        }
        string? requestId = Requests.ReadRequestId(body.Value, errors);
        if (errors.Count > 0)
        {
            return (null, null, Rejected(400, null, errors));
        }
        return (body, requestId, null);
    }

    // Checks each term that's present is a number. When allRequired is true, a missing term also adds its message.
    private static List<string> CheckTerms(JsonElement body, bool allRequired)
    {
        var errors = new List<string>();
        foreach (string name in new[] { "Amount", "AnnualRate", "TermMonths" })
        {
            if (!body.TryGetProperty(name, out var value))
            {
                if (allRequired)
                {
                    errors.Add($"{name} is required.");
                }
                continue;
            }
            if (value.ValueKind != JsonValueKind.Number)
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

    [HttpGet("loan-quotes")]
    public IActionResult ListQuotes()
    {
        return StatusCode(200, new { RequestId = (string?)null, Success = true, Errors = new List<string>(), Quotes = QuoteStore.All() });
    }

    [HttpPost("loan-quotes")]
    public async Task<IActionResult> CreateQuote()
    {
        var (body, requestId, error) = await ReadRequest();
        if (error is not null)
        {
            return error;
        }
        var errors = CheckTerms(body!.Value, allRequired: true);
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        LoanRequest loan = body.Value.Deserialize<LoanRequest>()!;
        errors = Validation.ValidateTerms(loan.Amount, loan.AnnualRate, loan.TermMonths);
        if (errors.Count > 0)
        {
            return Rejected(422, requestId, errors);
        }
        decimal payment = Payment.MonthlyPaymentFor(loan.Amount, loan.AnnualRate, loan.TermMonths);
        Quote quote = QuoteStore.Add(loan.Amount, loan.AnnualRate, loan.TermMonths, payment);
        Response.Headers.Location = $"/loan-quotes/{quote.Id}";
        return StatusCode(201, Answer(requestId, quote));
    }

    [HttpGet("loan-quotes/{id}")]
    public IActionResult GetQuote(string id)
    {
        Quote? quote = QuoteStore.Find(id);
        if (quote is null)
        {
            return Rejected(404, null, new List<string> { "No quote has that Id." });
        }
        return StatusCode(200, Answer(null, quote));
    }

    // Changes a quote's terms. A PUT must send all three terms, and a PATCH sends only the ones that change.
    private async Task<IActionResult> ChangeQuote(string id, bool replacing)
    {
        var (body, requestId, error) = await ReadRequest();
        if (error is not null)
        {
            return error;
        }
        Quote? quote = QuoteStore.Find(id);
        if (quote is null)
        {
            return Rejected(404, requestId, new List<string> { "No quote has that Id." });
        }
        if (quote.Status == "Accepted")
        {
            return Rejected(409, requestId, new List<string> { "The quote has been accepted, so its terms can't change." });
        }
        var errors = CheckTerms(body!.Value, replacing);
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        decimal amount = body.Value.TryGetProperty("Amount", out var amountValue) ? amountValue.GetDecimal() : quote.Amount;
        decimal annualRate = body.Value.TryGetProperty("AnnualRate", out var rateValue) ? rateValue.GetDecimal() : quote.AnnualRate;
        int termMonths = body.Value.TryGetProperty("TermMonths", out var termValue) ? termValue.GetInt32() : quote.TermMonths;
        errors = Validation.ValidateTerms(amount, annualRate, termMonths);
        if (errors.Count > 0)
        {
            return Rejected(422, requestId, errors);
        }
        decimal payment = Payment.MonthlyPaymentFor(amount, annualRate, termMonths);
        Quote updated = QuoteStore.Replace(id, amount, annualRate, termMonths, payment)!;
        return StatusCode(200, Answer(requestId, updated));
    }

    [HttpPut("loan-quotes/{id}")]
    public Task<IActionResult> ReplaceQuote(string id) => ChangeQuote(id, replacing: true);

    [HttpPatch("loan-quotes/{id}")]
    public Task<IActionResult> ChangeQuoteFields(string id) => ChangeQuote(id, replacing: false);

    [HttpDelete("loan-quotes/{id}")]
    public IActionResult DeleteQuote(string id)
    {
        if (!QuoteStore.Remove(id))
        {
            return Rejected(404, null, new List<string> { "No quote has that Id." });
        }
        return StatusCode(204);
    }

    [HttpPost("loan-quotes/{id}/acceptance")]
    public async Task<IActionResult> AcceptQuote(string id)
    {
        var (_, requestId, error) = await ReadRequest();
        if (error is not null)
        {
            return error;
        }
        if (QuoteStore.Find(id) is null)
        {
            return Rejected(404, requestId, new List<string> { "No quote has that Id." });
        }
        if (QuoteStore.AcceptedAt(id) is not null)
        {
            return Rejected(409, requestId, new List<string> { "The quote has already been accepted." });
        }
        string stamp = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        QuoteStore.Accept(id, stamp);
        Response.Headers.Location = $"/loan-quotes/{id}/acceptance";
        return StatusCode(201, new { RequestId = requestId, Success = true, Errors = new List<string>(), QuoteId = id, AcceptedAt = stamp });
    }

    [HttpGet("loan-quotes/{id}/acceptance")]
    public IActionResult GetAcceptance(string id)
    {
        string? stamp = QuoteStore.AcceptedAt(id);
        if (stamp is null)
        {
            return Rejected(404, null, new List<string> { "No quote has been accepted with that Id." });
        }
        return StatusCode(200, new { RequestId = (string?)null, Success = true, Errors = new List<string>(), QuoteId = id, AcceptedAt = stamp });
    }
}
```

### `ReferenceServer.Tests\QuoteTests.cs`

```csharp
using System.Text;
using System.Text.Json;
using NUnit.Framework;

namespace LoanCalculator.Ch07.Tests;

[TestFixture]
public class QuoteTests
{
    private static readonly HttpClient Client = new() { BaseAddress = new Uri("http://localhost:5000") };

    private static async Task<(int Status, string? Location, JsonElement Body)> Send(HttpMethod method, string path, string? json = null)
    {
        var request = new HttpRequestMessage(method, path);
        if (json is not null)
        {
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }
        var response = await Client.SendAsync(request);
        string text = await response.Content.ReadAsStringAsync();
        JsonElement body = text.Length == 0 ? default : JsonDocument.Parse(text).RootElement.Clone();
        return ((int)response.StatusCode, response.Headers.Location?.ToString(), body);
    }

    private static async Task<string> CreateQuote()
    {
        var (status, _, body) = await Send(HttpMethod.Post, "/loan-quotes", """{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":12}""");
        Assert.That(status, Is.EqualTo(201));
        return body.GetProperty("Id").GetString()!;
    }

    [Test]
    public async Task List_answers_with_the_quotes_it_holds()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(body.GetProperty("Quotes").ValueKind, Is.EqualTo(JsonValueKind.Array));
    }

    [Test]
    public async Task Create_answers_201_with_a_location_and_the_payment()
    {
        var (status, location, body) = await Send(HttpMethod.Post, "/loan-quotes", """{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":12}""");
        Assert.That(status, Is.EqualTo(201));
        Assert.That(location, Does.StartWith("/loan-quotes/"));
        Assert.That(body.GetProperty("MonthlyPayment").GetDecimal(), Is.EqualTo(860.66m));
        Assert.That(body.GetProperty("Status").GetString(), Is.EqualTo("Open"));
    }

    [Test]
    public async Task Read_answers_the_quote_and_an_unknown_id_gets_404()
    {
        string id = await CreateQuote();
        var (status, _, body) = await Send(HttpMethod.Get, $"/loan-quotes/{id}");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(body.GetProperty("Id").GetString(), Is.EqualTo(id));
        var (missing, _, _) = await Send(HttpMethod.Get, "/loan-quotes/does-not-exist");
        Assert.That(missing, Is.EqualTo(404));
    }

    [Test]
    public async Task Patch_changes_only_the_rate_and_put_replaces_the_terms()
    {
        string id = await CreateQuote();
        var (patchStatus, _, patched) = await Send(HttpMethod.Patch, $"/loan-quotes/{id}", """{"RequestId":"123ABC","AnnualRate":0.05}""");
        Assert.That(patchStatus, Is.EqualTo(200));
        Assert.That(patched.GetProperty("MonthlyPayment").GetDecimal(), Is.EqualTo(856.07m));
        Assert.That(patched.GetProperty("TermMonths").GetInt32(), Is.EqualTo(12));
        var (putStatus, _, replaced) = await Send(HttpMethod.Put, $"/loan-quotes/{id}", """{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":24}""");
        Assert.That(putStatus, Is.EqualTo(200));
        Assert.That(replaced.GetProperty("MonthlyPayment").GetDecimal(), Is.EqualTo(443.21m));
    }

    [Test]
    public async Task Delete_answers_204_and_a_second_delete_answers_404()
    {
        string id = await CreateQuote();
        var (first, _, _) = await Send(HttpMethod.Delete, $"/loan-quotes/{id}");
        Assert.That(first, Is.EqualTo(204));
        var (read, _, _) = await Send(HttpMethod.Get, $"/loan-quotes/{id}");
        Assert.That(read, Is.EqualTo(404));
        var (second, _, _) = await Send(HttpMethod.Delete, $"/loan-quotes/{id}");
        Assert.That(second, Is.EqualTo(404));
    }

    [Test]
    public async Task Accepting_a_quote_blocks_a_second_accept_and_any_change()
    {
        string id = await CreateQuote();
        var (accepted, location, _) = await Send(HttpMethod.Post, $"/loan-quotes/{id}/acceptance", """{"RequestId":"123ABC"}""");
        Assert.That(accepted, Is.EqualTo(201));
        Assert.That(location, Is.EqualTo($"/loan-quotes/{id}/acceptance"));
        var (again, _, _) = await Send(HttpMethod.Post, $"/loan-quotes/{id}/acceptance", """{"RequestId":"123ABC"}""");
        Assert.That(again, Is.EqualTo(409));
        var (changed, _, _) = await Send(HttpMethod.Patch, $"/loan-quotes/{id}", """{"RequestId":"123ABC","AnnualRate":0.05}""");
        Assert.That(changed, Is.EqualTo(409));
        var (_, _, read) = await Send(HttpMethod.Get, $"/loan-quotes/{id}");
        Assert.That(read.GetProperty("Status").GetString(), Is.EqualTo("Accepted"));
    }
}
```

@python
Where the files go:

```text
ch01_reference_server\
└── app.py   <- copy this file
tests\
└── test.py   <- copy this file
```

### `ch01_reference_server\app.py`

```python
"""The reference server for the loan calculator in Python, built on FastAPI.

Start it from your project folder with `python -m ch01_reference_server.app`.
It listens on http://localhost:5000.
"""
import json
from datetime import datetime, timezone

import uvicorn
from fastapi import FastAPI, Request, Response
from fastapi.responses import JSONResponse, PlainTextResponse
from loancalculator.payment import monthly_payment
from loancalculator.validation import validate_terms
from ch01_reference_server import store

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


def check_terms_present(body: dict) -> list:
    """Checks that each loan term is present and a number. A missing term, or one of the wrong type, adds its message."""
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
    errors = check_terms_present(body)
    if not errors:
        errors = validate_terms(body["Amount"], body["AnnualRate"], body["TermMonths"])
    if errors:
        return rejected(400, request_id, errors)
    payment = monthly_payment(body["Amount"], body["AnnualRate"], body["TermMonths"])
    return JSONResponse({"RequestId": request_id, "Success": True, "Errors": [], "MonthlyPayment": float(payment)})


# The loan quote endpoints. The quotes live in the store, so they last only as long as the server runs.

def envelope(request_id, **data) -> dict:
    """The response base comes first, then the answer's own data."""
    return {"RequestId": request_id, "Success": True, "Errors": [], **data}


def check_terms(body: dict, required: bool) -> list:
    """Checks each term that's present is a number. When required is True, a missing term also adds its message."""
    errors = []
    for name in ("Amount", "AnnualRate", "TermMonths"):
        if name not in body:
            if required:
                errors.append(f"{name} is required.")
            continue
        value = body[name]
        if isinstance(value, bool) or not isinstance(value, (int, float)):
            errors.append(f"{name} must be a number.")
        elif name == "TermMonths" and not isinstance(value, int):
            errors.append("TermMonths must be a whole number.")
    return errors


async def read_body(request: Request):
    """Reads a JSON object with a RequestId. Returns (body, None), or (None, the error answer)."""
    if not is_json(request):
        return None, unsupported_type()
    try:
        body = json.loads(await request.body())
    except ValueError:
        return None, rejected(400, None, ["The body must be valid JSON."])
    if not isinstance(body, dict):
        return None, rejected(400, None, ["The body must be a JSON object."])
    request_id = body.get("RequestId")
    if not (isinstance(request_id, str) and request_id.strip()):
        return None, rejected(400, None, ["RequestId is required."])
    return body, None


@app.get("/loan-quotes")
def list_quotes():
    return JSONResponse(envelope(None, Quotes=store.all_quotes()))

@app.post("/loan-quotes")
async def create_quote(request: Request):
    body, error = await read_body(request)
    if error is not None:
        return error
    request_id = body["RequestId"]
    errors = check_terms(body, required=True)
    if errors:
        return rejected(400, request_id, errors)
    errors = validate_terms(body["Amount"], body["AnnualRate"], body["TermMonths"])
    if errors:
        return rejected(422, request_id, errors)
    payment = float(monthly_payment(body["Amount"], body["AnnualRate"], body["TermMonths"]))
    quote = store.add(body["Amount"], body["AnnualRate"], body["TermMonths"], payment)
    return JSONResponse(envelope(request_id, **quote), status_code=201,
                        headers={"Location": f"/loan-quotes/{quote['Id']}"})

@app.get("/loan-quotes/{quote_id}")
def get_quote(quote_id: str):
    quote = store.find(quote_id)
    if quote is None:
        return rejected(404, None, ["No quote has that Id."])
    return JSONResponse(envelope(None, **quote))

async def change_quote(request: Request, quote_id: str, replacing: bool):
    body, error = await read_body(request)
    if error is not None:
        return error
    request_id = body["RequestId"]
    quote = store.find(quote_id)
    if quote is None:
        return rejected(404, request_id, ["No quote has that Id."])
    if quote["Status"] == "Accepted":
        return rejected(409, request_id, ["The quote has been accepted, so its terms can't change."])
    errors = check_terms(body, required=replacing)
    if errors:
        return rejected(400, request_id, errors)
    amount = body.get("Amount", quote["Amount"])
    annual_rate = body.get("AnnualRate", quote["AnnualRate"])
    term_months = body.get("TermMonths", quote["TermMonths"])
    errors = validate_terms(amount, annual_rate, term_months)
    if errors:
        return rejected(422, request_id, errors)
    payment = float(monthly_payment(amount, annual_rate, term_months))
    updated = store.replace(quote_id, amount, annual_rate, term_months, payment)
    return JSONResponse(envelope(request_id, **updated))


@app.put("/loan-quotes/{quote_id}")
async def replace_quote(quote_id: str, request: Request):
    return await change_quote(request, quote_id, replacing=True)


@app.patch("/loan-quotes/{quote_id}")
async def change_quote_fields(quote_id: str, request: Request):
    return await change_quote(request, quote_id, replacing=False)

@app.delete("/loan-quotes/{quote_id}")
def delete_quote(quote_id: str):
    if not store.remove(quote_id):
        return rejected(404, None, ["No quote has that Id."])
    return Response(status_code=204)

@app.post("/loan-quotes/{quote_id}/acceptance")
async def accept_quote(quote_id: str, request: Request):
    body, error = await read_body(request)
    if error is not None:
        return error
    request_id = body["RequestId"]
    if store.find(quote_id) is None:
        return rejected(404, request_id, ["No quote has that Id."])
    if store.accepted_at(quote_id) is not None:
        return rejected(409, request_id, ["The quote has already been accepted."])
    stamp = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    store.accept(quote_id, stamp)
    return JSONResponse(envelope(request_id, QuoteId=quote_id, AcceptedAt=stamp), status_code=201,
                        headers={"Location": f"/loan-quotes/{quote_id}/acceptance"})


@app.get("/loan-quotes/{quote_id}/acceptance")
def get_acceptance(quote_id: str):
    stamp = store.accepted_at(quote_id)
    if stamp is None:
        return rejected(404, None, ["No quote has been accepted with that Id."])
    return JSONResponse(envelope(None, QuoteId=quote_id, AcceptedAt=stamp))


if __name__ == "__main__":
    uvicorn.run(app, host="localhost", port=5000)
```

### `tests\test.py`

```python
# Automatic checks for the loan quote stage. The server must already be running on port 5000.
import json
import urllib.error
import urllib.request

BASE = "http://localhost:5000"


def call(method, path, body=None):
    data = None if body is None else json.dumps(body).encode("utf-8")
    request = urllib.request.Request(f"{BASE}{path}", data=data, headers={"Content-Type": "application/json"}, method=method)
    try:
        with urllib.request.urlopen(request, timeout=5) as response:
            status, headers, text = response.status, response.headers, response.read().decode("utf-8")
    except urllib.error.HTTPError as error:
        status, headers, text = error.code, error.headers, error.read().decode("utf-8")
    return status, headers, (json.loads(text) if text else None)


def create_quote():
    status, _, answer = call("POST", "/loan-quotes", {"RequestId": "123ABC", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12})
    assert status == 201
    return answer["Id"]


def test_list_answers_with_the_quotes_it_holds():
    status, _, answer = call("GET", "/loan-quotes")
    assert status == 200
    assert answer["Success"] is True
    assert isinstance(answer["Quotes"], list)

def test_create_answers_201_with_a_location_and_the_payment():
    status, headers, answer = call("POST", "/loan-quotes", {"RequestId": "123ABC", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12})
    assert status == 201
    assert headers["Location"].startswith("/loan-quotes/")
    assert answer["MonthlyPayment"] == 860.66
    assert answer["Status"] == "Open"

def test_read_answers_the_quote_and_an_unknown_id_gets_404():
    quote_id = create_quote()
    status, _, answer = call("GET", f"/loan-quotes/{quote_id}")
    assert status == 200
    assert answer["Id"] == quote_id
    status, _, _ = call("GET", "/loan-quotes/does-not-exist")
    assert status == 404

def test_patch_changes_only_the_rate_and_put_replaces_the_terms():
    quote_id = create_quote()
    status, _, answer = call("PATCH", f"/loan-quotes/{quote_id}", {"RequestId": "123ABC", "AnnualRate": 0.05})
    assert status == 200
    assert answer["MonthlyPayment"] == 856.07
    assert answer["TermMonths"] == 12
    status, _, answer = call("PUT", f"/loan-quotes/{quote_id}", {"RequestId": "123ABC", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 24})
    assert status == 200
    assert answer["MonthlyPayment"] == 443.21

def test_delete_answers_204_and_a_second_delete_answers_404():
    quote_id = create_quote()
    status, _, _ = call("DELETE", f"/loan-quotes/{quote_id}")
    assert status == 204
    status, _, _ = call("GET", f"/loan-quotes/{quote_id}")
    assert status == 404
    status, _, _ = call("DELETE", f"/loan-quotes/{quote_id}")
    assert status == 404

def test_accepting_a_quote_blocks_a_second_accept_and_any_change():
    quote_id = create_quote()
    status, headers, _ = call("POST", f"/loan-quotes/{quote_id}/acceptance", {"RequestId": "123ABC"})
    assert status == 201
    assert headers["Location"] == f"/loan-quotes/{quote_id}/acceptance"
    status, _, _ = call("POST", f"/loan-quotes/{quote_id}/acceptance", {"RequestId": "123ABC"})
    assert status == 409
    status, _, _ = call("PATCH", f"/loan-quotes/{quote_id}", {"RequestId": "123ABC", "AnnualRate": 0.05})
    assert status == 409
    status, _, answer = call("GET", f"/loan-quotes/{quote_id}")
    assert answer["Status"] == "Accepted"
```

@javascript
Where the files go:

```text
server.js   <- copy this file
tests\
└── test.js   <- copy this file
```

### `server.js`

```javascript
// The reference server for the loan calculator in JavaScript, built on Express.
// Start it from your project folder with `node server.js`.
// It listens on http://localhost:5000.
import express from "express";
import { monthlyPayment } from "./loancalculator/payment.js";
import { validateTerms } from "./loancalculator/validation.js";
import { allQuotes, findQuote, addQuote, replaceQuote, removeQuote, acceptQuote, acceptedAt } from "./store.js";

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

// Checks that each loan term is present and a number. A missing term, or one of the wrong type, adds its message.
function checkTermsPresent(body) {
  const errors = [];
  for (const name of ["Amount", "AnnualRate", "TermMonths"]) {
    const value = body[name];
    if (!(name in body)) errors.push(`${name} is required.`);
    else if (typeof value !== "number") errors.push(`${name} must be a number.`);
    else if (name === "TermMonths" && !Number.isInteger(value)) errors.push("TermMonths must be a whole number.");
  }
  return errors;
}

// POST /calculate-payment checks the body and the loan terms, and then works out the monthly payment.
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
  let errors = checkTermsPresent(body);
  if (errors.length === 0) errors = validateTerms(body.Amount, body.AnnualRate, body.TermMonths);
  if (errors.length > 0) return rejected(res, 400, requestId, errors);
  const payment = monthlyPayment(body.Amount, body.AnnualRate, body.TermMonths);
  res.json({ RequestId: requestId, Success: true, Errors: [], MonthlyPayment: Number(payment.toString()) });
});

// The loan quote endpoints. The quotes live in the store, so they last only as long as the server runs.
// The response base comes first, then the answer's own data.
function answer(requestId, data) {
  return { RequestId: requestId, Success: true, Errors: [], ...data };
}

// Checks each term that's present is a number. When required is true, a missing term also adds its message.
function checkTerms(body, required) {
  const errors = [];
  for (const name of ["Amount", "AnnualRate", "TermMonths"]) {
    if (!(name in body)) {
      if (required) errors.push(`${name} is required.`);
      continue;
    }
    const value = body[name];
    if (typeof value !== "number") errors.push(`${name} must be a number.`);
    else if (name === "TermMonths" && !Number.isInteger(value)) errors.push("TermMonths must be a whole number.");
  }
  return errors;
}

// Reads a JSON object with a RequestId. Returns the object, or null after it has written the error answer.
function readBody(req, res) {
  if (!isJson(req)) {
    rejected(res, 415, null, ["The Content-Type must be application/json."]);
    return null;
  }
  let body;
  try {
    body = JSON.parse(req.body ?? "");
  } catch {
    rejected(res, 400, null, ["The body must be valid JSON."]);
    return null;
  }
  if (body === null || typeof body !== "object" || Array.isArray(body)) {
    rejected(res, 400, null, ["The body must be a JSON object."]);
    return null;
  }
  if (typeof body.RequestId !== "string" || body.RequestId.trim() === "") {
    rejected(res, 400, null, ["RequestId is required."]);
    return null;
  }
  return body;
}

app.get("/loan-quotes", (req, res) => {
  res.json(answer(null, { Quotes: allQuotes() }));
});

app.post("/loan-quotes", (req, res) => {
  const body = readBody(req, res);
  if (body === null) return;
  const requestId = body.RequestId;
  let errors = checkTerms(body, true);
  if (errors.length > 0) return rejected(res, 400, requestId, errors);
  errors = validateTerms(body.Amount, body.AnnualRate, body.TermMonths);
  if (errors.length > 0) return rejected(res, 422, requestId, errors);
  const payment = Number(monthlyPayment(body.Amount, body.AnnualRate, body.TermMonths).toString());
  const quote = addQuote(body.Amount, body.AnnualRate, body.TermMonths, payment);
  res.status(201).set("Location", `/loan-quotes/${quote.Id}`).json(answer(requestId, quote));
});

app.get("/loan-quotes/:quoteId", (req, res) => {
  const quote = findQuote(req.params.quoteId);
  if (quote === null) return rejected(res, 404, null, ["No quote has that Id."]);
  res.json(answer(null, quote));
});

function changeQuote(req, res, quoteId, replacing) {
  const body = readBody(req, res);
  if (body === null) return;
  const requestId = body.RequestId;
  const quote = findQuote(quoteId);
  if (quote === null) return rejected(res, 404, requestId, ["No quote has that Id."]);
  if (quote.Status === "Accepted") {
    return rejected(res, 409, requestId, ["The quote has been accepted, so its terms can't change."]);
  }
  const errors = checkTerms(body, replacing);
  if (errors.length > 0) return rejected(res, 400, requestId, errors);
  const amount = body.Amount ?? quote.Amount;
  const annualRate = body.AnnualRate ?? quote.AnnualRate;
  const termMonths = body.TermMonths ?? quote.TermMonths;
  const rules = validateTerms(amount, annualRate, termMonths);
  if (rules.length > 0) return rejected(res, 422, requestId, rules);
  const payment = Number(monthlyPayment(amount, annualRate, termMonths).toString());
  const updated = replaceQuote(quoteId, amount, annualRate, termMonths, payment);
  res.json(answer(requestId, updated));
}

app.put("/loan-quotes/:quoteId", (req, res) => changeQuote(req, res, req.params.quoteId, true));
app.patch("/loan-quotes/:quoteId", (req, res) => changeQuote(req, res, req.params.quoteId, false));

app.delete("/loan-quotes/:quoteId", (req, res) => {
  if (!removeQuote(req.params.quoteId)) return rejected(res, 404, null, ["No quote has that Id."]);
  res.status(204).end();
});

app.post("/loan-quotes/:quoteId/acceptance", (req, res) => {
  const body = readBody(req, res);
  if (body === null) return;
  const requestId = body.RequestId;
  const quoteId = req.params.quoteId;
  if (findQuote(quoteId) === null) return rejected(res, 404, requestId, ["No quote has that Id."]);
  if (acceptedAt(quoteId) !== null) return rejected(res, 409, requestId, ["The quote has already been accepted."]);
  const stamp = new Date().toISOString().replace(/\.\d{3}Z$/, "Z");
  acceptQuote(quoteId, stamp);
  res
    .status(201)
    .set("Location", `/loan-quotes/${quoteId}/acceptance`)
    .json(answer(requestId, { QuoteId: quoteId, AcceptedAt: stamp }));
});

app.get("/loan-quotes/:quoteId/acceptance", (req, res) => {
  const stamp = acceptedAt(req.params.quoteId);
  if (stamp === null) return rejected(res, 404, null, ["No quote has been accepted with that Id."]);
  res.json(answer(null, { QuoteId: req.params.quoteId, AcceptedAt: stamp }));
});

app.listen(5000, "localhost", () => {
  console.log("Now listening on http://localhost:5000");
});
```

### `tests\test.js`

```javascript
// Automatic checks for the loan quote stage. The server must already be running on port 5000.
import { test } from "node:test";
import assert from "node:assert/strict";

const BASE = "http://localhost:5000";

async function call(method, path, body) {
  const response = await fetch(`${BASE}${path}`, {
    method,
    headers: { "Content-Type": "application/json" },
    body: body === undefined ? undefined : JSON.stringify(body),
  });
  const text = await response.text();
  return { status: response.status, location: response.headers.get("Location"), answer: text ? JSON.parse(text) : null };
}

async function createQuote() {
  const { status, answer } = await call("POST", "/loan-quotes", { RequestId: "123ABC", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 });
  assert.equal(status, 201);
  return answer.Id;
}

test("list answers with the quotes it holds", async () => {
  const { status, answer } = await call("GET", "/loan-quotes");
  assert.equal(status, 200);
  assert.equal(answer.Success, true);
  assert.ok(Array.isArray(answer.Quotes));
});

test("create answers 201 with a Location and the payment", async () => {
  const { status, location, answer } = await call("POST", "/loan-quotes", { RequestId: "123ABC", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 });
  assert.equal(status, 201);
  assert.ok(location.startsWith("/loan-quotes/"));
  assert.equal(answer.MonthlyPayment, 860.66);
  assert.equal(answer.Status, "Open");
});

test("read answers the quote and an unknown id gets 404", async () => {
  const quoteId = await createQuote();
  const { status, answer } = await call("GET", `/loan-quotes/${quoteId}`);
  assert.equal(status, 200);
  assert.equal(answer.Id, quoteId);
  const missing = await call("GET", "/loan-quotes/does-not-exist");
  assert.equal(missing.status, 404);
});

test("patch changes only the rate and put replaces the terms", async () => {
  const quoteId = await createQuote();
  const patched = await call("PATCH", `/loan-quotes/${quoteId}`, { RequestId: "123ABC", AnnualRate: 0.05 });
  assert.equal(patched.status, 200);
  assert.equal(patched.answer.MonthlyPayment, 856.07);
  assert.equal(patched.answer.TermMonths, 12);
  const replaced = await call("PUT", `/loan-quotes/${quoteId}`, { RequestId: "123ABC", Amount: 10000, AnnualRate: 0.06, TermMonths: 24 });
  assert.equal(replaced.status, 200);
  assert.equal(replaced.answer.MonthlyPayment, 443.21);
});

test("delete answers 204, and a second delete answers 404", async () => {
  const quoteId = await createQuote();
  const first = await call("DELETE", `/loan-quotes/${quoteId}`);
  assert.equal(first.status, 204);
  const read = await call("GET", `/loan-quotes/${quoteId}`);
  assert.equal(read.status, 404);
  const second = await call("DELETE", `/loan-quotes/${quoteId}`);
  assert.equal(second.status, 404);
});

test("accepting a quote blocks a second accept and any change", async () => {
  const quoteId = await createQuote();
  const accepted = await call("POST", `/loan-quotes/${quoteId}/acceptance`, { RequestId: "123ABC" });
  assert.equal(accepted.status, 201);
  assert.equal(accepted.location, `/loan-quotes/${quoteId}/acceptance`);
  const again = await call("POST", `/loan-quotes/${quoteId}/acceptance`, { RequestId: "123ABC" });
  assert.equal(again.status, 409);
  const changed = await call("PATCH", `/loan-quotes/${quoteId}`, { RequestId: "123ABC", AnnualRate: 0.05 });
  assert.equal(changed.status, 409);
  const read = await call("GET", `/loan-quotes/${quoteId}`);
  assert.equal(read.answer.Status, "Accepted");
});
```

~~~
