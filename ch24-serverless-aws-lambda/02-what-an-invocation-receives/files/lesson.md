# Complete Files for 02 what an invocation receives

Copy these files into the step's run, in place of the earlier version. Each file is the same as the one the runner uses.

### `main.cs`

```csharp
using System.Text.Json;
using Amazon.Lambda.APIGatewayEvents;

// The saved API Gateway event for one request. The same content is in samples/events/calculate-payment.json.
string eventJson = """
{
  "resource": "/calculate-payment",
  "path": "/calculate-payment",
  "httpMethod": "POST",
  "headers": { "Accept": "application/json", "Content-Type": "application/json" },
  "queryStringParameters": null,
  "pathParameters": null,
  "requestContext": { "httpMethod": "POST", "stage": "prod", "requestId": "c6af9ac6-7b61-11e6-9a41-93e8deadbeef" },
  "body": "{\"RequestId\":\"lesson-1\",\"Amount\":10000,\"AnnualRate\":0.06,\"TermMonths\":12}",
  "isBase64Encoded": false
}
""";

var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
APIGatewayProxyRequest request = JsonSerializer.Deserialize<APIGatewayProxyRequest>(eventJson, options)!;

Console.WriteLine($"Method: {request.HttpMethod}");
Console.WriteLine($"Path: {request.Path}");
Console.WriteLine($"Content type: {request.Headers["Content-Type"]}");
Console.WriteLine($"The body is a {request.Body.GetType().Name}");

using JsonDocument body = JsonDocument.Parse(request.Body);
Console.WriteLine("Body fields: " + string.Join(", ", body.RootElement.EnumerateObject().Select(p => p.Name)));
```

### `main.js`

```javascript
// The saved API Gateway event for one request. The same content is in samples/events/calculate-payment.json.
const event = {
  resource: "/calculate-payment",
  path: "/calculate-payment",
  httpMethod: "POST",
  headers: { Accept: "application/json", "Content-Type": "application/json" },
  queryStringParameters: null,
  pathParameters: null,
  requestContext: { httpMethod: "POST", stage: "prod", requestId: "c6af9ac6-7b61-11e6-9a41-93e8deadbeef" },
  body: JSON.stringify({ RequestId: "lesson-1", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 }),
  isBase64Encoded: false,
};

console.log("Method:", event.httpMethod);
console.log("Path:", event.path);
console.log("Content type:", event.headers["Content-Type"]);
console.log("The body is a", typeof event.body);

const body = JSON.parse(event.body);
console.log("Body fields:", Object.keys(body).join(", "));
```

### `main.py`

```python
import json

# The saved API Gateway event for one request. The same content is in samples/events/calculate-payment.json.
event = {
    "resource": "/calculate-payment",
    "path": "/calculate-payment",
    "httpMethod": "POST",
    "headers": {"Accept": "application/json", "Content-Type": "application/json"},
    "queryStringParameters": None,
    "pathParameters": None,
    "requestContext": {"httpMethod": "POST", "stage": "prod", "requestId": "c6af9ac6-7b61-11e6-9a41-93e8deadbeef"},
    "body": json.dumps({"RequestId": "lesson-1", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}),
    "isBase64Encoded": False,
}

print("Method:", event["httpMethod"])
print("Path:", event["path"])
print("Content type:", event["headers"]["Content-Type"])
print("The body is a", type(event["body"]).__name__)

body = json.loads(event["body"])
print("Body fields:", ", ".join(body))
```
