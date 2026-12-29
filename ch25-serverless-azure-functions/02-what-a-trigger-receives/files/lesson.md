# Complete files

Copy these complete files into the step's folder. Each code block is the whole file.

## main.cs

```csharp
using System;
using System.Linq;
using System.Text.Json;

// The body the HTTP trigger hands the function, as text. A real HttpRequestData needs the host's context, so this sample starts from the body text the trigger would read.
string requestText = """{"RequestId":"lesson-1","Amount":10000,"AnnualRate":0.06,"TermMonths":12}""";
JsonElement body = JsonDocument.Parse(requestText).RootElement;

Console.WriteLine("Route: calculate-payment");
Console.WriteLine("Method: POST");
Console.WriteLine("Content type: application/json");
Console.WriteLine("Body fields: " + string.Join(", ", body.EnumerateObject().Select(p => p.Name)));
```

## main.py

```python
import json

import azure.functions as func

# The request object the HTTP trigger receives for one request. The body is built in code, from the same terms as the saved event in the AWS Lambda chapter.
body = json.dumps({"RequestId": "lesson-1", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}).encode("utf-8")
req = func.HttpRequest(
    method="POST",
    url="/api/calculate-payment",
    headers={"Content-Type": "application/json"},
    body=body,
)

print("Method:", req.method)
print("URL:", req.url)
print("Content type:", req.headers["Content-Type"])
print("The body is", type(req.get_body()).__name__)
print("Body fields:", ", ".join(req.get_json()))
```

## main.js

```javascript
// The request object the HTTP trigger receives. It is built in code, from the same terms as the saved event in the AWS Lambda chapter.
const requestText = JSON.stringify({ RequestId: "lesson-1", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 });
const req = {
  method: "POST",
  url: "http://localhost:7071/api/calculate-payment",
  headers: new Headers({ "Content-Type": "application/json" }),
  text: async () => requestText,
  json: async () => JSON.parse(requestText),
};

console.log("Method:", req.method);
console.log("URL:", req.url);
console.log("Content type:", req.headers.get("Content-Type"));
console.log("Body fields:", Object.keys(await req.json()).join(", "));
```
