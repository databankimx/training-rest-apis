~~~paths
@all
# Read the Loan Terms

The last endpoint always worked out the same payment, whatever terms the caller sent. That's no use to a customer, who wants the payment for their own loan. This step makes the endpoint read the terms from the request.

The checks from the earlier lessons still run first. They confirm the header, the body, and the `RequestId` when one is sent. Then the terms go into the library's calculation, and the answer carries the `RequestId` back, as before.

This step doesn't check the terms yet. A request that leaves one out fails with a server error. The next lesson, Check Each Loan Term, adds those checks.

@csharp
The start of `CalculatePayment` is the same as in the last lesson, so it checks the header and reads the `RequestId` when one is sent. What changes is the last part of the method, which reads the terms from the body:

```csharp
LoanRequest loan = body.Value.Deserialize<LoanRequest>()!;
decimal payment = Payment.MonthlyPaymentFor(loan.Amount, loan.AnnualRate, loan.TermMonths);
return Ok(new PaymentResponse { RequestId = requestId, MonthlyPayment = payment });
```

* `Deserialize<LoanRequest>()` turns the JSON body into a `LoanRequest`, a record from the sample library. The code can then read `loan.Amount` instead of looking up each name in the JSON.
* `Payment.MonthlyPaymentFor` gets the caller's terms, and not the fixed values from the last lesson.
* The `LoanRequest` fields are marked as required, so a request that leaves out a term fails while the body is being read. This step doesn't handle that yet.

`Deserialize` is an extension method from `System.Text.Json`. The controller already has that `using` line at the top. If yours doesn't, add `using System.Text.Json;`.

Restart the server with `dotnet run` in the `ReferenceServer` folder.

@python
The route still starts with the same header checks and optional `RequestId` check as the last lesson. The new part is the last lines of the function, which read the terms from the body:

```python
payment = monthly_payment(body["Amount"], body["AnnualRate"], body["TermMonths"])
return JSONResponse({"RequestId": request_id, "Success": True, "Errors": [], "MonthlyPayment": float(payment)})
```

* `body["Amount"]`, `body["AnnualRate"]`, and `body["TermMonths"]` read the three terms from the request.
* This step doesn't check the terms, so a missing one raises a `KeyError`, and FastAPI answers with a server error.
* `float(payment)` turns the `Decimal` from the library into a number for the JSON answer.

Restart the server with `python -m ch01_reference_server.app`.

@javascript
The route still starts with the same header checks and optional `RequestId` check as the last lesson. The new part is the last lines of the route, which read the terms from the body:

```javascript
const payment = monthlyPayment(body.Amount, body.AnnualRate, body.TermMonths);
res.json({ RequestId: body.RequestId, Success: true, Errors: [], MonthlyPayment: Number(payment.toString()) });
```

* `body.Amount`, `body.AnnualRate`, and `body.TermMonths` read the three terms from the request.
* This step doesn't check the terms, so a missing one makes the library throw an error, and Express answers with a server error.
* `Number(payment.toString())` turns the library's decimal into a plain number for the JSON answer.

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
From a second PowerShell 7 window, send a request with a larger loan: 250000 at 0.045 for 360 months.

```pwsh
curl.exe -i -X POST http://localhost:5000/calculate-payment -H "Content-Type: application/json" -d '{"RequestId":"123ABC","Amount":250000,"AnnualRate":0.045,"TermMonths":360}'
```

The first line should be `HTTP/1.1 200 OK`, and the body should be:

```json
{"RequestId":"123ABC","Success":true,"Errors":[],"MonthlyPayment":1266.71}
```

The payment is for the terms you sent. The request editor in the source pane works too. Its starting values give `860.66`, so change the amount or the rate and press **Send** to see the answer change.

Stop the server with Ctrl+C before you move on.

## Check it automatically

The check sends a different set of terms from the last lesson, so it passes only if the server reads the terms from the request. The answer must be `1266.71`. Keep the server running in one window, and run the check from a second one.

@csharp
Create `ReferenceServer.Tests\CalculatorTests.cs` in the test project you made in the lesson The Start-Up Code. If the file is there from the last lesson, replace its contents. The complete file is in the Complete files sub-lesson. The check is one test method:

```csharp
[Test]
public async Task Calculate_payment_uses_the_terms_it_is_sent()
{
    var content = new StringContent("""{"RequestId":"123ABC","Amount":250000,"AnnualRate":0.045,"TermMonths":360}""", Encoding.UTF8, "application/json");
    var response = await Client.PostAsync("/calculate-payment", content);
    Assert.That((int)response.StatusCode, Is.EqualTo(200));
    using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    Assert.That(document.RootElement.GetProperty("MonthlyPayment").GetDecimal(), Is.EqualTo(1266.71m));
}
```

* The test sends a loan of 250000 at 0.045 for 360 months, which is different from the last lesson's terms.
* `Assert.That` checks the status, and then the payment has to be `1266.71`.

Start the server with `dotnet run` in the `ReferenceServer` folder, and keep it running. From the solution folder, in a second PowerShell 7 window, run:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 1`.

@python
Replace the contents of `tests\test.py` with the check below, or create the file in your project's `tests` folder. The complete file is in the Complete files sub-lesson. The check is one function:

```python
def test_calculate_payment_uses_the_terms_it_is_sent():
    body = json.dumps({"RequestId": "123ABC", "Amount": 250000, "AnnualRate": 0.045, "TermMonths": 360}).encode("utf-8")
    request = urllib.request.Request(f"{BASE}/calculate-payment", data=body, headers={"Content-Type": "application/json"}, method="POST")
    with urllib.request.urlopen(request, timeout=5) as response:
        assert response.status == 200
        answer = json.loads(response.read().decode("utf-8"))
    assert answer["MonthlyPayment"] == 1266.71
```

* The function sends the larger loan and reads the answer with `urllib.request`.
* The last line checks that the payment is `1266.71`.

With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `1 passed`.

@javascript
Replace the contents of `tests\test.js` with the check below, or create the file in your project's `tests` folder. The complete file is in the Complete files sub-lesson. The check is one test:

```javascript
test("calculate-payment uses the terms it is sent", async () => {
  const response = await fetch(`${BASE}/calculate-payment`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ RequestId: "123ABC", Amount: 250000, AnnualRate: 0.045, TermMonths: 360 }),
  });
  assert.equal(response.status, 200);
  const answer = await response.json();
  assert.equal(answer.MonthlyPayment, 1266.71);
});
```

* `fetch` sends the larger loan, and `JSON.stringify` turns the terms into JSON text.
* The last assertion checks that the payment is `1266.71`.

With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 1`.
~~~
