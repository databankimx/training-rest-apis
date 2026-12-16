# Complete Files for The Zero-Interest Case

~~~paths
@all
Copy the files below into your project. Each file is complete, so it replaces the copy you have from an earlier step. The diagram under each language shows where each file goes.

@csharp
Where the files go:

```text
ReferenceServer.Tests\
└── CalculatorTests.cs   <- copy this file
```

### `ReferenceServer.Tests\CalculatorTests.cs`

```csharp
// Automatic check for the calculate-payment stage. The server must already be running on port 5000.
using System.Text;
using System.Text.Json;
using NUnit.Framework;

namespace LoanCalculator.Ch02.Tests;

[TestFixture]
public class CalculatorTests
{
    private static readonly HttpClient Client = new() { BaseAddress = new Uri("http://localhost:5000") };

    [Test]
    public async Task Zero_interest_divides_the_amount_evenly()
    {
        var content = new StringContent("""{"RequestId":"123ABC","Amount":10000,"AnnualRate":0,"TermMonths":12}""", Encoding.UTF8, "application/json");
        var response = await Client.PostAsync("/calculate-payment", content);
        Assert.That((int)response.StatusCode, Is.EqualTo(200));
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.That(document.RootElement.GetProperty("MonthlyPayment").GetDecimal(), Is.EqualTo(833.33m));
    }
}
```

@python
Where the files go:

```text
tests\
└── test.py   <- copy this file
```

### `tests\test.py`

```python
# Automatic check for the calculate-payment stage. The server must already be running on port 5000.
import json
import urllib.request

BASE = "http://localhost:5000"


def test_zero_interest_divides_the_amount_evenly():
    body = json.dumps({"RequestId": "123ABC", "Amount": 10000, "AnnualRate": 0, "TermMonths": 12}).encode("utf-8")
    request = urllib.request.Request(f"{BASE}/calculate-payment", data=body, headers={"Content-Type": "application/json"}, method="POST")
    with urllib.request.urlopen(request, timeout=5) as response:
        assert response.status == 200
        answer = json.loads(response.read().decode("utf-8"))
    assert answer["MonthlyPayment"] == 833.33
```

@javascript
Where the files go:

```text
tests\
└── test.js   <- copy this file
```

### `tests\test.js`

```javascript
// Automatic check for the calculate-payment stage. The server must already be running on port 5000.
import { test } from "node:test";
import assert from "node:assert/strict";

const BASE = "http://localhost:5000";

test("zero interest divides the amount evenly", async () => {
  const response = await fetch(`${BASE}/calculate-payment`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ RequestId: "123ABC", Amount: 10000, AnnualRate: 0, TermMonths: 12 }),
  });
  assert.equal(response.status, 200);
  const answer = await response.json();
  assert.equal(answer.MonthlyPayment, 833.33);
});
```

~~~
