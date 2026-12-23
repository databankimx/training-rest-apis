~~~paths
@all
# Check Each Loan Term

Reading the terms isn't enough. A request can leave one out, send text where a number belongs, or ask for 12.5 months. Each of those would break the calculation, or give an answer nobody meant. This lesson checks the shape of each term: it has to be there, it has to be a number, and `TermMonths` has to be a whole number.

This step doesn't check the limits yet. A negative amount, or a rate above 100 percent, still gets an answer. The next lesson, Check the Limits and Return Every Problem, adds those checks.

The checks run after the `RequestId` check, and every problem they find goes into one `Errors` list. A request with no terms at all gets one message for each term.

@csharp
After the `RequestId` check, the method runs the term checks and answers with every problem they find:

```csharp
var termErrors = CheckTermsPresent(body.Value);
if (termErrors.Count > 0)
{
    return Rejected(400, requestId, termErrors);
}
```

* `CheckTermsPresent` returns a list of messages, and the list is empty when the terms are fine.
* The `RequestId` is known at this point, so the answer includes it.

`CheckTermsPresent` looks at each term by name:

```csharp
private static List<string> CheckTermsPresent(JsonElement body)
{
    var errors = new List<string>();
    foreach (string name in new[] { "Amount", "AnnualRate", "TermMonths" })
    {
        if (!body.TryGetProperty(name, out var value))
        {
            errors.Add($"{name} is required.");
        }
        else if (value.ValueKind != JsonValueKind.Number)
        {
            errors.Add($"{name} must be a number.");
        }
        else if (name == "TermMonths" && !value.TryGetInt32(out _))
        {
            errors.Add("TermMonths must be a whole number.");
        }
    }
    return errors;
}
```

* `TryGetProperty` returns `false` when the term is missing, and then the message says it's required.
* `ValueKind` checks that the value is a JSON number. A term written as text, like `"10000"`, fails this test.
* `TryGetInt32` checks for a whole number, so `12.5` fails for `TermMonths`.

Restart the server with `dotnet run` in the `ReferenceServer` folder.

@python
The new function `check_terms_present` looks at each term by name. It returns a list of messages, and the list is empty when the terms are fine:

```python
def check_terms_present(body: dict) -> list:
    errors = []
    for name in ("Amount", "AnnualRate", "TermMonths"):
        if name not in body:
            errors.append(f"{name} is required.")
        elif isinstance(body[name], bool) or not isinstance(body[name], (int, float)):
            errors.append(f"{name} must be a number.")
        elif name == "TermMonths" and not isinstance(body[name], int):
            errors.append("TermMonths must be a whole number.")
    return errors
```

* `name not in body` catches a missing term.
* The `isinstance` check rejects text. It also rejects `true` and `false`, which Python treats as numbers, so the test excludes `bool` first.
* `TermMonths` must be an `int`, so `12.5` fails.

The route calls the function after the `RequestId` check:

```python
term_errors = check_terms_present(body)
if term_errors:
    return rejected(400, request_id, term_errors)
```

Restart the server with `python -m ch01_reference_server.app`.

@javascript
The new function `checkTermsPresent` looks at each term by name. It returns an array of messages, and the array is empty when the terms are fine:

```javascript
function checkTermsPresent(body) {
  const errors = [];
  for (const name of ["Amount", "AnnualRate", "TermMonths"]) {
    const value = body[name];
    if (value === undefined) {
      errors.push(`${name} is required.`);
    } else if (typeof value !== "number") {
      errors.push(`${name} must be a number.`);
    } else if (name === "TermMonths" && !Number.isInteger(value)) {
      errors.push("TermMonths must be a whole number.");
    }
  }
  return errors;
}
```

* `value === undefined` catches a missing term, because JavaScript reads a missing property as `undefined`.
* `typeof value !== "number"` rejects text.
* `Number.isInteger` checks for a whole number, so `12.5` fails for `TermMonths`.

The route calls the function after the `RequestId` check:

```javascript
const termErrors = checkTermsPresent(body);
if (termErrors.length > 0) {
  return rejected(res, 400, body.RequestId, termErrors);
}
```

Restart the server with `node server.js`.

@all
## Run it

Start the server with the command for your language, and wait for its listening line.

@csharp
Click **Start server** in the lesson runner, or run `dotnet run` in the `ReferenceServer` folder in PowerShell 7.

@python
Click **Start server** in the lesson runner, or run `python -m ch01_reference_server.app` in your project folder in PowerShell 7.

@javascript
Click **Start server** in the lesson runner, or run `node server.js` in your project folder in PowerShell 7.

@all
From a second PowerShell 7 window, send a good request first. It should still get a payment:

```pwsh
curl.exe -i -X POST http://localhost:5000/calculate-payment -H "Content-Type: application/json" -d '{"RequestId":"123ABC","Amount":250000,"AnnualRate":0.045,"TermMonths":360}'
```

The first line should be `HTTP/1.1 200 OK`, and the payment should be `1266.71`.

Next, leave out every term:

```pwsh
curl.exe -i -X POST http://localhost:5000/calculate-payment -H "Content-Type: application/json" -d '{"RequestId":"123ABC"}'
```

The first line should be `HTTP/1.1 400 Bad Request`. The `Errors` list should have three messages, one for each term, in this order: `Amount is required.`, `AnnualRate is required.`, and `TermMonths is required.`

Then send a term as text, and a whole-number term with a fraction:

```pwsh
curl.exe -i -X POST http://localhost:5000/calculate-payment -H "Content-Type: application/json" -d '{"RequestId":"123ABC","Amount":"250000","AnnualRate":0.045,"TermMonths":12.5}'
```

The `Errors` list should say `Amount must be a number.` and `TermMonths must be a whole number.`

Stop the server with Ctrl+C before you move on.

## Check it automatically

The check sends a request with no `Amount`, and it passes when the answer is `400 Bad Request` and the `Errors` list has `Amount is required.`. Keep the server running in one window, and run the check from a second one.

@csharp
Replace the contents of `ReferenceServer.Tests\CalculatorTests.cs` with the check below. The complete file is in the Complete files sub-lesson:

```csharp
[Test]
public async Task Missing_amount_is_reported()
{
    var content = new StringContent("""{"RequestId":"123ABC","AnnualRate":0.06,"TermMonths":12}""", Encoding.UTF8, "application/json");
    var response = await Client.PostAsync("/calculate-payment", content);
    Assert.That((int)response.StatusCode, Is.EqualTo(400));
    using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    var errors = document.RootElement.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()).ToList();
    Assert.That(errors, Does.Contain("Amount is required."));
}
```

* The test leaves out `Amount` and checks for the `400` answer.
* The last check reads the `Errors` list from the answer and looks for the message.

From the solution folder, in a second PowerShell 7 window, run:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 1`.

@python
Replace the contents of `tests\test.py` with the check below. The complete file is in the Complete files sub-lesson. The `post` helper sends the request and returns the status and the answer, even when the status is an error:

```python
def test_missing_amount_is_reported():
    status, answer = post({"RequestId": "123ABC", "AnnualRate": 0.06, "TermMonths": 12})
    assert status == 400
    assert "Amount is required." in answer["Errors"]
```

With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `1 passed`.

@javascript
Replace the contents of `tests\test.js` with the check below. The complete file is in the Complete files sub-lesson:

```javascript
test("missing amount is reported", async () => {
  const response = await fetch(`${BASE}/calculate-payment`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ RequestId: "123ABC", AnnualRate: 0.06, TermMonths: 12 }),
  });
  assert.equal(response.status, 400);
  const answer = await response.json();
  assert.ok(answer.Errors.includes("Amount is required."));
});
```

With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 1`.
~~~
