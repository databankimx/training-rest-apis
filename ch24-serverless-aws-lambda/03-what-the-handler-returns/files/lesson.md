# Complete Files for 03 what the handler returns

Copy these files into the step's run, in place of the earlier version. Each file is the same as the one the runner uses.

### `main.cs`

```csharp
using System.Text.Json;
using Amazon.Lambda.APIGatewayEvents;

// A handler returns a response object. API Gateway reads three properties: StatusCode, Headers and Body.
static APIGatewayProxyResponse Handler()
{
    var answer = new { RequestId = "lesson-1", Success = true, Errors = new List<string>(), MonthlyPayment = 860.66m };
    return new APIGatewayProxyResponse
    {
        StatusCode = 200,
        Headers = new Dictionary<string, string> { ["Content-Type"] = "application/json" },
        Body = JsonSerializer.Serialize(answer),
    };
}

APIGatewayProxyResponse response = Handler();
Console.WriteLine($"StatusCode: {response.StatusCode}");
Console.WriteLine($"Headers: {response.Headers["Content-Type"]}");
Console.WriteLine($"Body: {response.Body}");
Console.WriteLine($"The body is a {response.Body.GetType().Name}");
```

### `main.js`

```javascript
// A handler returns an object. API Gateway reads three keys: statusCode, headers and body.
export function handler(event) {
  const answer = { RequestId: "lesson-1", Success: true, Errors: [], MonthlyPayment: 860.66 };
  return {
    statusCode: 200,
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(answer),
  };
}

const response = handler({});
console.log("statusCode:", response.statusCode);
console.log("headers:", response.headers);
console.log("body:", response.body);
console.log("The body is a", typeof response.body);
```

### `main.py`

```python
import json


# A handler returns a dictionary. API Gateway reads three keys: statusCode, headers and body.
def handler(event, context):
    answer = {"RequestId": "lesson-1", "Success": True, "Errors": [], "MonthlyPayment": 860.66}
    return {
        "statusCode": 200,
        "headers": {"Content-Type": "application/json"},
        "body": json.dumps(answer),
    }


response = handler({}, None)
print("statusCode:", response["statusCode"])
print("headers:", response["headers"])
print("body:", response["body"])
print("The body is a", type(response["body"]).__name__)
```
