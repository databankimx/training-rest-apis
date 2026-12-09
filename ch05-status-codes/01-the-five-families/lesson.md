# The Five Families

The first digit of a status code tells you the family, and the family tells you who to blame, or whether to blame anyone.

* `1xx` is informational. The server is still working on the request. You'll rarely see these in an API.
* `2xx` means the request worked.
* `3xx` means the answer is somewhere else, or hasn't changed since the client last asked.
* `4xx` means the request was wrong. The client can fix it and try again.
* `5xx` means the server failed. The request may have been fine, and retrying it later might succeed.

The family is the first thing to check. A `4xx` tells you to look at what you sent. A `5xx` tells you to look at the server. A `2xx` means you can stop looking.

## Try it

Print the code, its name, and its family for a few codes. The family comes from the first digit, so the name is the only thing the table has to hold.

~~~examples readonly
```csharp
using LoanCalculator;

foreach (var code in new[] { 200, 201, 304, 400, 404, 500 })
{
    Console.WriteLine(Statuses.Describe(code));
}
```
```python
from loancalculator.statuses import describe_status

for code in [200, 201, 304, 400, 404, 500]:
    print(describe_status(code))
```
```javascript
import { describeStatus } from './loancalculator/statuses.js';

for (const code of [200, 201, 304, 400, 404, 500]) {
  console.log(describeStatus(code));
}
```
~~~

## The library code behind these calls

The examples above call the library. Here is the code that runs inside those calls, in each language.

~~~examples readonly
```csharp
// From samples/csharp/LoanCalculator/Statuses.cs
    private static readonly Dictionary<int, string> Families = new()
    {
        [1] = "informational",
        [2] = "success",
        [3] = "redirect",
        [4] = "client error",
        [5] = "server error",
    };
// ...

    public static string Family(int code) => Families[code / 100];

    public static string Describe(int code) => $"{code} {Names[code]}: {Family(code)}";
```
```python
# From samples/python/loancalculator/statuses.py
FAMILIES = {1: "informational", 2: "success", 3: "redirect", 4: "client error", 5: "server error"}
# ...

def status_family(code: int) -> str:
    return FAMILIES[code // 100]

def describe_status(code: int) -> str:
    return f"{code} {NAMES[code]}: {status_family(code)}"
```
```javascript
// From samples/javascript/loancalculator/statuses.js
const FAMILIES = { 1: 'informational', 2: 'success', 3: 'redirect', 4: 'client error', 5: 'server error' };
// ...

export function statusFamily(code) {
  return FAMILIES[Math.floor(code / 100)];
}

export function describeStatus(code) {
  return `${code} ${NAMES[code]}: ${statusFamily(code)}`;
}
```
~~~
