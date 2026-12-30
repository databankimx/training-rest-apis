# Complete files

Copy these complete files into the step's folder. Each code block is the whole file.

## main.cs

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;
using LoanCalculator;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;

// Five checks. Each one sends a body built in code to the answer logic and compares the result.
bool Check(string name, bool ok)
{
    Console.WriteLine((ok ? "PASS " : "FAIL ") + name);
    return ok;
}

var results = new List<bool>();

var (goodStatus, goodBody) = CalculatePayment.Answer("""{"RequestId":"lesson-1","Amount":10000,"AnnualRate":0.06,"TermMonths":12}""");
using var good = JsonDocument.Parse(goodBody);
results.Add(Check("valid request returns 200", goodStatus == 200));
results.Add(Check("valid request has the monthly payment", good.RootElement.GetProperty("MonthlyPayment").GetDecimal() == 860.66m));
results.Add(Check("RequestId is echoed", good.RootElement.GetProperty("RequestId").GetString() == "lesson-1"));

var (badStatus, _) = CalculatePayment.Answer("""{"RequestId":"lesson-2","Amount":-5,"AnnualRate":0.06,"TermMonths":12}""");
results.Add(Check("negative amount returns 400", badStatus == 400));

var (notJsonStatus, _) = CalculatePayment.Answer("not json");
results.Add(Check("non-JSON body returns 400", notJsonStatus == 400));

Console.WriteLine($"{results.Count(r => r)} of {results.Count} checks passed");

// The answer logic. It reads the body text, checks the terms, calculates the payment, and returns a status code and a JSON body.
public static class CalculatePayment
{
    public static (int Status, string Body) Answer(string requestText)
    {
        JsonElement body;
        try
        {
            body = JsonDocument.Parse(requestText).RootElement;
        }
        catch (JsonException)
        {
            return Respond(400, null, new List<string> { "The body must be JSON." }, null);
        }

        if (body.ValueKind != JsonValueKind.Object)
        {
            return Respond(400, null, new List<string> { "The body must be a JSON object." }, null);
        }

        string? requestId = body.TryGetProperty("RequestId", out var idElement) && idElement.ValueKind == JsonValueKind.String
            ? idElement.GetString()
            : null;

        var missing = new List<string>();
        foreach (var name in new[] { "Amount", "AnnualRate", "TermMonths" })
        {
            if (!body.TryGetProperty(name, out _))
            {
                missing.Add($"{name} is required.");
            }
        }
        if (missing.Count > 0)
        {
            return Respond(400, requestId, missing, null);
        }

        decimal amount;
        decimal annualRate;
        int termMonths;
        try
        {
            amount = body.GetProperty("Amount").GetDecimal();
            annualRate = body.GetProperty("AnnualRate").GetDecimal();
            termMonths = body.GetProperty("TermMonths").GetInt32();
        }
        catch (Exception ex) when (ex is FormatException or InvalidOperationException)
        {
            return Respond(400, requestId, new List<string> { "Amount, AnnualRate and TermMonths must be numbers." }, null);
        }

        var errors = Validation.ValidateTerms(amount, annualRate, termMonths);
        if (errors.Count > 0)
        {
            return Respond(400, requestId, errors, null);
        }

        decimal payment = Payment.MonthlyPaymentFor(amount, annualRate, termMonths);
        return Respond(200, requestId, new List<string>(), payment);
    }

    // Every answer goes through one method, so each one has the same keys.
    private static (int Status, string Body) Respond(int status, string? requestId, List<string> errors, decimal? payment)
    {
        var answer = new Dictionary<string, object?>
        {
            ["RequestId"] = requestId,
            ["Success"] = status == 200,
            ["Errors"] = errors,
        };
        if (payment is not null)
        {
            answer["MonthlyPayment"] = payment;
        }
        return (status, JsonSerializer.Serialize(answer));
    }
}

// The HTTP trigger: the route, the method and who may call it. The function hands the request body to the answer logic.
public class CalculatePaymentFunction
{
    [Function("calculate-payment")]
    public async Task<HttpResponseData> Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "calculate-payment")] HttpRequestData req)
    {
        string requestText = await req.ReadAsStringAsync() ?? string.Empty;
        var (status, body) = CalculatePayment.Answer(requestText);

        var response = req.CreateResponse((HttpStatusCode)status);
        response.Headers.Add("Content-Type", "application/json");
        await response.WriteStringAsync(body);
        return response;
    }
}
```

## main.py

```python
import json

import azure.functions as func

from loancalculator.payment import monthly_payment
from loancalculator.validation import validate_terms

app = func.FunctionApp(http_auth_level=func.AuthLevel.ANONYMOUS)


# Every answer has the same shape as the calculation action: the request id, whether it worked, the errors, and the payment.
def respond(status, request_id, errors, payment=None):
    answer = {"RequestId": request_id, "Success": status == 200, "Errors": errors}
    if payment is not None:
        answer["MonthlyPayment"] = payment
    return func.HttpResponse(json.dumps(answer), status_code=status, mimetype="application/json")


@app.route(route="calculate-payment", methods=["POST"])
def calculate_payment(req: func.HttpRequest) -> func.HttpResponse:
    try:
        body = req.get_json()
    except ValueError:
        return respond(400, None, ["The body must be JSON."])
    if not isinstance(body, dict):
        return respond(400, None, ["The body must be a JSON object."])

    request_id = body.get("RequestId")
    missing = [name for name in ("Amount", "AnnualRate", "TermMonths") if name not in body]
    if missing:
        return respond(400, request_id, [f"{name} is required." for name in missing])

    errors = validate_terms(body["Amount"], body["AnnualRate"], body["TermMonths"])
    if errors:
        return respond(400, request_id, errors)

    payment = monthly_payment(body["Amount"], body["AnnualRate"], int(body["TermMonths"]))
    return respond(200, request_id, [], payment=float(payment))


# Five checks. Each builds a request in code, calls the function, and compares the result.
def build(body_bytes):
    return func.HttpRequest(method="POST", url="/api/calculate-payment", headers={"Content-Type": "application/json"}, body=body_bytes)

def check(name, ok):
    print(("PASS" if ok else "FAIL"), name)
    return ok

results = []
good = calculate_payment(build(json.dumps({"RequestId": "lesson-1", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}).encode()))
results.append(check("valid request returns 200", good.status_code == 200))
results.append(check("valid request has the monthly payment", json.loads(good.get_body())["MonthlyPayment"] == 860.66))
results.append(check("RequestId is echoed", json.loads(good.get_body())["RequestId"] == "lesson-1"))
bad = calculate_payment(build(json.dumps({"RequestId": "lesson-2", "Amount": -5, "AnnualRate": 0.06, "TermMonths": 12}).encode()))
results.append(check("negative amount returns 400", bad.status_code == 400))
notjson = calculate_payment(build(b"not json"))
results.append(check("non-JSON body returns 400", notjson.status_code == 400))
print(f"{sum(results)} of {len(results)} checks passed")
```

## main.js

```javascript
import { app } from "@azure/functions";
import { monthlyPayment } from "./loancalculator/payment.js";
import { validateTerms } from "./loancalculator/validation.js";

// Every answer has the same shape as the calculation action: the request id, whether it worked, the errors, and the payment.
function respond(status, requestId, errors, payment) {
  const answer = { RequestId: requestId, Success: status === 200, Errors: errors };
  if (payment !== undefined) answer.MonthlyPayment = payment;
  return { status, headers: { "Content-Type": "application/json" }, body: JSON.stringify(answer) };
}

export async function calculatePayment(request) {
  let body;
  try {
    body = await request.json();
  } catch {
    return respond(400, null, ["The body must be JSON."]);
  }
  if (typeof body !== "object" || body === null || Array.isArray(body)) {
    return respond(400, null, ["The body must be a JSON object."]);
  }

  const requestId = body.RequestId ?? null;
  const missing = ["Amount", "AnnualRate", "TermMonths"].filter((name) => !(name in body));
  if (missing.length > 0) {
    return respond(400, requestId, missing.map((name) => `${name} is required.`));
  }

  const errors = validateTerms(body.Amount, body.AnnualRate, body.TermMonths);
  if (errors.length > 0) return respond(400, requestId, errors);

  const payment = Number(monthlyPayment(body.Amount, body.AnnualRate, body.TermMonths));
  return respond(200, requestId, [], payment);
}

// The HTTP trigger: the route, the method, and who may call it.
app.http("calculate-payment", {
  methods: ["POST"],
  authLevel: "anonymous",
  route: "calculate-payment",
  handler: calculatePayment,
});

// Five checks. Each builds a request in code, calls the function, and compares the result.
function build(text) {
  return { method: "POST", url: "http://localhost:7071/api/calculate-payment", headers: new Headers({ "Content-Type": "application/json" }), text: async () => text, json: async () => JSON.parse(text) };
}
function check(name, ok) {
  console.log(ok ? "PASS" : "FAIL", name);
  return ok;
}

const results = [];
const good = await calculatePayment(build(JSON.stringify({ RequestId: "lesson-1", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 })));
const goodBody = JSON.parse(good.body);
results.push(check("valid request returns 200", good.status === 200));
results.push(check("valid request has the monthly payment", Math.abs(goodBody.MonthlyPayment - 860.66) < 0.005));
results.push(check("RequestId is echoed", goodBody.RequestId === "lesson-1"));
const bad = await calculatePayment(build(JSON.stringify({ RequestId: "lesson-2", Amount: -5, AnnualRate: 0.06, TermMonths: 12 })));
results.push(check("negative amount returns 400", bad.status === 400));
const notJson = await calculatePayment(build("not json"));
results.push(check("non-JSON body returns 400", notJson.status === 400));
console.log(`${results.filter(Boolean).length} of ${results.length} checks passed`);
```
