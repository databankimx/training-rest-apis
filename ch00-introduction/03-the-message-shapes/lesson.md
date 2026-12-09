# The Message Shapes

Requests and responses are JSON objects. Each one is a type in your language, and the types share a common base. The base types carry the fields that every message has, so you write them once.

The shape is taught in each language's own terms: class inheritance in C#, a base class or a dataclass in Python, and a base class in JavaScript. The JSON is the same in all three.

## The request base

A request base has one field: `RequestId`, a string the caller chooses. The server doesn't interpret it. It hands the same value back in the response, so the caller can match each response to the request that produced it. Use something unique for each call.

## The response base

A response base has three fields.

* `RequestId`, copied from the request.
* `Success`, which is `true` when the request worked and `false` when it didn't.
* `Errors`, an array of strings. Each string describes one problem. The array is empty when `Success` is `true`.

`RequestId` comes back whenever the request sent a request object, because it is how you check that a response answers the request you sent. A `GET` sends no request object, so its response has `Success` and `Errors` but no `RequestId`.

A successful response looks like this:

```json
{
    "RequestId": "123ABC",
    "Success": true,
    "Errors": []
}
```

A failed response, where two things were wrong with the request, looks like this:

```json
{
    "RequestId": "123ABC",
    "Success": false,
    "Errors": [
        "Amount must be greater than 0.",
        "TermMonths must be between 1 and 600."
    ]
}
```

Every problem gets reported, not just the first one. That way you can fix the whole request in one pass instead of discovering the second mistake after you've fixed the first.

## Why Errors is never null

`Errors` is always an array. When nothing went wrong, it's an empty array. It is never `null`, and it is never missing.

This is a deliberate choice, and it means you never write a null check before you loop over the errors or count them. The caller can always treat `Errors` as a list. The alternative saves a few characters in the response and costs a null check in every program that reads one, which is a bad trade. You'll see this rule again in every platform, and you can use it in any API you write yourself.

## The loan request

A loan request inherits from the request base and adds the three loan terms. The next step describes them. Here is one, as JSON:

```json
{
    "RequestId": "123ABC",
    "Amount": 10000,
    "AnnualRate": 0.06,
    "TermMonths": 12
}
```

## Try it

Build the loan request from the example above, and print it as JSON. Notice the PascalCase names on the wire, even though each language writes its own properties in its own style.

~~~examples readonly
```csharp
using System.Text.Json;
using LoanCalculator;

var request = new LoanRequest { RequestId = "123ABC", Amount = 10000m, AnnualRate = 0.06m, TermMonths = 12 };
Console.WriteLine(JsonSerializer.Serialize(request));
```
```python
from decimal import Decimal
from loancalculator.shapes import LoanRequest, to_json

request = LoanRequest(request_id="123ABC", amount=Decimal("10000"), annual_rate=Decimal("0.06"), term_months=12)
print(to_json(request))
```
```javascript
import { toJson } from './loancalculator/shapes.js';

const request = { requestId: '123ABC', amount: 10000, annualRate: 0.06, termMonths: 12 };
console.log(toJson(request));
```
~~~

## The library code behind these calls

The examples above call the library. Here is the code that runs inside those calls, in each language.

~~~examples readonly
```csharp
// From samples/csharp/LoanCalculator/Shapes.cs
public record RequestBase
{
    public required string RequestId { get; init; }
}

public record LoanRequest : RequestBase
{
    public required decimal Amount { get; init; }
    public required decimal AnnualRate { get; init; }
    public required int TermMonths { get; init; }
}
```
```python
# From samples/python/loancalculator/shapes.py
@dataclass(kw_only=True)
class RequestBase:
    request_id: str


@dataclass(kw_only=True)
class LoanRequest(RequestBase):
    amount: Decimal
    annual_rate: Decimal
    term_months: int
```
```javascript
// From samples/javascript/loancalculator/shapes.js
export function toWire(object) {
  const wire = {};
  for (const [name, value] of Object.entries(object)) {
    if (value === undefined || value === null) continue;
    const wireName = name.charAt(0).toUpperCase() + name.slice(1);
    wire[wireName] = Decimal.isDecimal(value) ? value.toNumber() : value;
  }
  return wire;
}

export function toJson(object) {
  return JSON.stringify(toWire(object));
}
```
~~~
