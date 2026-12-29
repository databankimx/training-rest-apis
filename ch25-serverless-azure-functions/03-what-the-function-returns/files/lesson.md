# Complete files

Copy these complete files into the step's folder. Each code block is the whole file.

## main.cs

```csharp
using System;
using System.Collections.Generic;
using System.Text.Json;

// The answer the function returns: a status code, a content type and a JSON body, built by hand so you can see the shape.
var answer = new Dictionary<string, object?>
{
    ["RequestId"] = "lesson-1",
    ["Success"] = true,
    ["Errors"] = new List<string>(),
    ["MonthlyPayment"] = 860.66m,
};

Console.WriteLine("Status: 200");
Console.WriteLine("Content type: application/json");
Console.WriteLine("Body: " + JsonSerializer.Serialize(answer));
```

## main.py

```python
import json

import azure.functions as func


# An HTTP trigger returns an HttpResponse. Its body is a string or bytes, and its status code is set by the function.
def calculate_payment_answer() -> func.HttpResponse:
    answer = {"RequestId": "lesson-1", "Success": True, "Errors": [], "MonthlyPayment": 860.66}
    return func.HttpResponse(json.dumps(answer), status_code=200, mimetype="application/json")


response = calculate_payment_answer()
print("Status:", response.status_code)
print("Content type:", response.mimetype)
print("Body:", response.get_body().decode("utf-8"))
```

## main.js

```javascript
// An HTTP trigger returns a response object. The function sets its status, and its body is a string.
function calculatePaymentAnswer() {
  const answer = { RequestId: "lesson-1", Success: true, Errors: [], MonthlyPayment: 860.66 };
  return {
    status: 200,
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(answer),
  };
}

const response = calculatePaymentAnswer();
console.log("Status:", response.status);
console.log("Content type:", response.headers["Content-Type"]);
console.log("Body:", response.body);
```
