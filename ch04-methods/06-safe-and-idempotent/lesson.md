# Safe and Idempotent

Two properties decide how a method behaves when a request is repeated. A client repeats a request whenever it isn't sure the first one arrived, so these properties matter.

* A **safe** method changes nothing on the server. `GET` is safe. A client can send it a thousand times and the server is unchanged.
* An **idempotent** method leaves the same result whether it runs once or many times. `DELETE` is idempotent, as the previous step showed, because the quote is gone after the first call.

The calculator's methods line up as follows:

| Method | Safe | Idempotent |
|---|---|---|
| `GET` | Yes | Yes |
| `POST` | No | No |
| `PUT` | No | Yes |
| `DELETE` | No | Yes |

`POST` is neither. Repeating `POST /loan-quotes` adds another quote each time. That's the reason a retry after a timeout can leave you with duplicates, and Chapter 12 covers how to prevent it.

Chapter 11 uses the safe property to decide what a cache may store, and Chapter 12 uses the idempotent property to decide what a client may retry.

## Try it

Print the rules for each method. Notice that `PUT` is idempotent but not safe, and that `PATCH` is neither, because a partial update can have different results when repeated.

~~~examples readonly
```csharp
using LoanCalculator;

foreach (var method in new[] { "GET", "POST", "PUT", "PATCH", "DELETE" })
{
    Console.WriteLine(Methods.Describe(method));
}
```
```python
from loancalculator.methods import describe_method

for method in ["GET", "POST", "PUT", "PATCH", "DELETE"]:
    print(describe_method(method))
```
```javascript
import { describeMethod } from './loancalculator/methods.js';

for (const method of ['GET', 'POST', 'PUT', 'PATCH', 'DELETE']) {
  console.log(describeMethod(method));
}
```
~~~

## The library code behind these calls

The examples above call the library. Here is the code that runs inside those calls, in each language.

~~~examples readonly
```csharp
// From samples/csharp/LoanCalculator/Methods.cs
    private static readonly Dictionary<string, (bool Safe, bool Idempotent)> Rules = new()
    {
        ["GET"] = (true, true),
        ["POST"] = (false, false),
        ["PUT"] = (false, true),
        ["PATCH"] = (false, false),
        ["DELETE"] = (false, true),
    };

    public static string Describe(string method)
    {
        var (safe, idempotent) = Rules[method];
        var properties = new List<string>();
        if (safe) properties.Add("safe");
        if (idempotent) properties.Add("idempotent");
        string text = properties.Count > 0 ? string.Join(", ", properties) : "neither safe nor idempotent";
        return $"{method}: {text}";
    }
```
```python
# From samples/python/loancalculator/methods.py
SAFE_AND_IDEMPOTENT = {
    "GET": (True, True),
    "POST": (False, False),
    "PUT": (False, True),
    "PATCH": (False, False),
    "DELETE": (False, True),
}

def describe_method(method: str) -> str:
    safe, idempotent = SAFE_AND_IDEMPOTENT[method]
    properties = [name for name, holds in (("safe", safe), ("idempotent", idempotent)) if holds]
    return f"{method}: {', '.join(properties) if properties else 'neither safe nor idempotent'}"
```
```javascript
// From samples/javascript/loancalculator/methods.js
const SAFE_AND_IDEMPOTENT = {
  GET: [true, true],
  POST: [false, false],
  PUT: [false, true],
  PATCH: [false, false],
  DELETE: [false, true],
};

export function describeMethod(method) {
  const [safe, idempotent] = SAFE_AND_IDEMPOTENT[method];
  const properties = [];
  if (safe) properties.push('safe');
  if (idempotent) properties.push('idempotent');
  return `${method}: ${properties.length > 0 ? properties.join(', ') : 'neither safe nor idempotent'}`;
}
```
~~~
