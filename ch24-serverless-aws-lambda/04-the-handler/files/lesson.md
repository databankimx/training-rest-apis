# Complete Files for The Handler

Copy these files into the step's run, in place of the earlier version. Each file is the same as the one the runner uses.

### `main.cs`

```csharp
using System.Text.Json;
using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;
using LoanCalculator;

// Every answer has the same shape as the calculation action: the request id, whether it worked, the errors, and the payment.
static APIGatewayProxyResponse Respond(int status, string? requestId, List<string> errors, decimal? payment = null)
{
    var answer = new Dictionary<string, object?> { ["RequestId"] = requestId, ["Success"] = status == 200, ["Errors"] = errors };
    if (payment is not null)
    {
        answer["MonthlyPayment"] = payment;
    }
    return new APIGatewayProxyResponse
    {
        StatusCode = status,
        Headers = new Dictionary<string, string> { ["Content-Type"] = "application/json" },
        Body = JsonSerializer.Serialize(answer),
    };
}

static APIGatewayProxyResponse Handler(APIGatewayProxyRequest request, ILambdaContext context)
{
    JsonElement body;
    try
    {
        body = JsonSerializer.Deserialize<JsonElement>(request.Body ?? "{}");
    }
    catch (JsonException)
    {
        return Respond(400, null, new List<string> { "The body must be JSON." });
    }
    if (body.ValueKind != JsonValueKind.Object)
    {
        return Respond(400, null, new List<string> { "The body must be a JSON object." });
    }

    string? requestId = body.TryGetProperty("RequestId", out var id) && id.ValueKind == JsonValueKind.String ? id.GetString() : null;
    var missing = new[] { "Amount", "AnnualRate", "TermMonths" }.Where(name => !body.TryGetProperty(name, out _)).ToList();
    if (missing.Count > 0)
    {
        return Respond(400, requestId, missing.Select(name => $"{name} is required.").ToList());
    }
    if (!body.GetProperty("Amount").TryGetDecimal(out var amount)
        || !body.GetProperty("AnnualRate").TryGetDecimal(out var annualRate)
        || !body.GetProperty("TermMonths").TryGetInt32(out var termMonths))
    {
        return Respond(400, requestId, new List<string> { "Amount and AnnualRate must be numbers, and TermMonths must be a whole number." });
    }

    List<string> errors = Validation.ValidateTerms(amount, annualRate, termMonths);
    if (errors.Count > 0)
    {
        return Respond(400, requestId, errors);
    }
    decimal payment = Payment.MonthlyPaymentFor(amount, annualRate, termMonths);
    return Respond(200, requestId, new List<string>(), payment);
}

// Run the handler with the saved event, the same request the calculation action received.
var request = new APIGatewayProxyRequest
{
    HttpMethod = "POST",
    Path = "/calculate-payment",
    Body = "{\"RequestId\":\"lesson-1\",\"Amount\":10000,\"AnnualRate\":0.06,\"TermMonths\":12}",
};
APIGatewayProxyResponse response = Handler(request, null!);
Console.WriteLine(response.StatusCode);
Console.WriteLine(response.Body);
```

### `main.js`

```javascript
import { monthlyPayment } from "./loancalculator/payment.js";
import { validateTerms } from "./loancalculator/validation.js";

// Every answer has the same shape as the calculation action: the request id, whether it worked, the errors, and the payment.
function respond(status, requestId, errors, payment) {
  const answer = { RequestId: requestId, Success: status === 200, Errors: errors };
  if (payment !== undefined) answer.MonthlyPayment = payment;
  return { statusCode: status, headers: { "Content-Type": "application/json" }, body: JSON.stringify(answer) };
}

export async function handler(event) {
  let body;
  try {
    body = JSON.parse(event.body ?? "{}");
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

// Run the handler with the saved event, the same request the calculation action received.
const event = {
  httpMethod: "POST",
  path: "/calculate-payment",
  body: JSON.stringify({ RequestId: "lesson-1", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 }),
};
const response = await handler(event);
console.log(response.statusCode);
console.log(response.body);
```

### `main.py`

```python
import json

from loancalculator.payment import monthly_payment
from loancalculator.validation import validate_terms


# Every answer has the same shape as the calculation action: the request id, whether it worked, the errors, and the payment.
def respond(status, request_id, errors, payment=None):
    answer = {"RequestId": request_id, "Success": status == 200, "Errors": errors}
    if payment is not None:
        answer["MonthlyPayment"] = payment
    return {"statusCode": status, "headers": {"Content-Type": "application/json"}, "body": json.dumps(answer)}


def handler(event, context):
    try:
        body = json.loads(event.get("body") or "{}")
    except json.JSONDecodeError:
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


# Run the handler with the saved event, the same request the calculation action received.
event = {
    "httpMethod": "POST",
    "path": "/calculate-payment",
    "body": json.dumps({"RequestId": "lesson-1", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}),
}
response = handler(event, None)
print(response["statusCode"])
print(response["body"])
```
