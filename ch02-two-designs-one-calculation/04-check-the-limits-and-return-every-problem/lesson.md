~~~paths
@all
# Check the Limits and Return Every Problem

The last lesson checked the shape of each term. A term can have the right shape and still be wrong: an amount of 0, a rate of 2 (which is 200 percent), or a term of 601 months. The specification says each of these answers `400 Bad Request`, so the caller can fix the request and try again.

The library already knows the limits. It holds them in one place, so the endpoint asks it to check the terms, and the library returns a message for each limit that's broken. This step doesn't repeat those limits in the endpoint. If a limit changes, only the library changes.

The limits run after the shape checks. They need real numbers, and the shape checks make sure the terms are numbers before the library sees them.

@csharp
The method calls the library's `Validation.ValidateTerms` after the shape checks. It takes the three terms, and it returns the list of messages:

```csharp
LoanRequest loan = body.Value.Deserialize<LoanRequest>()!;
var limitErrors = Validation.ValidateTerms(loan.Amount, loan.AnnualRate, loan.TermMonths);
if (limitErrors.Count > 0)
{
    return Rejected(400, requestId, limitErrors);
}
```

* `Validation.ValidateTerms` checks the amount, the rate, and the term, and it adds one message for each limit that's broken. It can add more than one.
* The `Rejected` call sends every message back in one `400` answer.

The library's limits are an amount above 0 and at most 10,000,000, an annual rate from 0 to 1, and a term from 1 to 600 months.

@python
The route calls the library's `validate_terms` after the shape checks. It takes the three terms, and it returns a list of messages:

```python
limit_errors = validate_terms(body["Amount"], body["AnnualRate"], body["TermMonths"])
if limit_errors:
    return rejected(400, request_id, limit_errors)
```

* `validate_terms` checks the three terms against the library's limits, and it adds one message for each limit that's broken.
* `rejected` sends every message back in one `400` answer.

@javascript
The route calls the library's `validateTerms` after the shape checks. It takes the three terms, and it returns an array of messages:

```javascript
const limitErrors = validateTerms(body.Amount, body.AnnualRate, body.TermMonths);
if (limitErrors.length > 0) {
  return rejected(res, 400, body.RequestId, limitErrors);
}
```

* `validateTerms` checks the three terms against the library's limits, and it adds one message for each limit that's broken.
* `rejected` sends every message back in one `400` answer.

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
From a second PowerShell 7 window, send a request with a rate of 2 and an amount of 0:

```pwsh
curl.exe -i -X POST http://localhost:5000/calculate-payment -H "Content-Type: application/json" -d '{"RequestId":"123ABC","Amount":0,"AnnualRate":2,"TermMonths":12}'
```

The first line should be `HTTP/1.1 400 Bad Request`. The `Errors` list should have two messages: `Amount must be greater than 0.` and `AnnualRate must be between 0 and 1.` Both problems come back together.

Next, send a term that's too long:

```pwsh
curl.exe -i -X POST http://localhost:5000/calculate-payment -H "Content-Type: application/json" -d '{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":601}'
```

The `Errors` list should say `TermMonths must be between 1 and 600.`

Last, send the good request again, to confirm the limits don't block a valid loan:

```pwsh
curl.exe -i -X POST http://localhost:5000/calculate-payment -H "Content-Type: application/json" -d '{"RequestId":"123ABC","Amount":250000,"AnnualRate":0.045,"TermMonths":360}'
```

The first line should be `HTTP/1.1 200 OK`, and the payment should be `1266.71`.

Stop the server with Ctrl+C before you move on.

## Check it automatically

The check sends a request with an amount of 0 and a rate of 2. It passes when the answer is `400 Bad Request` and both messages are in the `Errors` list. Keep the server running in one window, and run the check from a second one.

@csharp
Replace the contents of `ReferenceServer.Tests\CalculatorTests.cs` with the check below. The complete file is in the Complete files sub-lesson:

```csharp
[Test]
public async Task Every_limit_problem_is_reported()
{
    var content = new StringContent("""{"RequestId":"123ABC","Amount":0,"AnnualRate":2,"TermMonths":12}""", Encoding.UTF8, "application/json");
    var response = await Client.PostAsync("/calculate-payment", content);
    Assert.That((int)response.StatusCode, Is.EqualTo(400));
    using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    var errors = document.RootElement.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()).ToList();
    Assert.That(errors, Does.Contain("Amount must be greater than 0."));
    Assert.That(errors, Does.Contain("AnnualRate must be between 0 and 1."));
}
```

The check looks for both messages, which shows that the answer reports every limit problem and not just the first one.

From the solution folder, in a second PowerShell 7 window, run:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 1`.

@python
Replace the contents of `tests\test.py` with the check below. The complete file is in the Complete files sub-lesson:

```python
def test_every_limit_problem_is_reported():
    status, answer = post({"RequestId": "123ABC", "Amount": 0, "AnnualRate": 2, "TermMonths": 12})
    assert status == 400
    assert "Amount must be greater than 0." in answer["Errors"]
    assert "AnnualRate must be between 0 and 1." in answer["Errors"]
```

With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `1 passed`.

@javascript
Replace the contents of `tests\test.js` with the check below. The complete file is in the Complete files sub-lesson:

```javascript
test("every limit problem is reported", async () => {
  const response = await fetch(`${BASE}/calculate-payment`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ RequestId: "123ABC", Amount: 0, AnnualRate: 2, TermMonths: 12 }),
  });
  assert.equal(response.status, 400);
  const answer = await response.json();
  assert.ok(answer.Errors.includes("Amount must be greater than 0."));
  assert.ok(answer.Errors.includes("AnnualRate must be between 0 and 1."));
});
```

With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 1`.
~~~
