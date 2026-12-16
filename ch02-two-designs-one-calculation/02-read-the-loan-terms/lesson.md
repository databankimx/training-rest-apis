# Read the Loan Terms

~~~paths
@all
The endpoint now reads the loan terms from the request. The body checks from Chapter 1 run first, and then the terms go into the library's calculation. The answer carries the `RequestId` back, the same as Test does.

This step doesn't check the terms yet. A request that leaves out a term fails with a server error. The next step adds those checks.

The complete files for this step are in the Complete files lesson after this one. Copy them from there, since the snippets above are only the parts that change.

@csharp
The start of `CalculatePayment` is the same as in the last step: it checks the JSON and reads the `RequestId`. What changes is the last part of the method, where the terms are read from the body:

```csharp
        LoanRequest loan = body.Value.Deserialize<LoanRequest>()!;
        decimal payment = Payment.MonthlyPaymentFor(loan.Amount, loan.AnnualRate, loan.TermMonths);
        return Ok(new PaymentResponse { RequestId = requestId, MonthlyPayment = payment });
    }
```

* `Deserialize<LoanRequest>()` turns the JSON body into a `LoanRequest` object, so the code can read `loan.Amount` instead of looking up each name.
* `Payment.MonthlyPaymentFor` now gets the caller's terms, and not the fixed values from the last step.
* `Ok(...)` still answers `200 OK`, with the `RequestId` and the payment in the body.

Restart the server with `dotnet run` from `ReferenceServer`.

@python
The route still starts with the same JSON and `RequestId` checks as the last step. The new part is the last lines of the function, which read the terms from the body:

```python
    payment = monthly_payment(body["Amount"], body["AnnualRate"], body["TermMonths"])
    return JSONResponse({"RequestId": request_id, "Success": True, "Errors": [], "MonthlyPayment": float(payment)})
```

* `body["Amount"]`, `body["AnnualRate"]`, and `body["TermMonths"]` read the three terms from the request. This step doesn't check them, so a missing term makes Python raise a `KeyError`, and FastAPI reports that as a `500`.
* `monthly_payment` gets the caller's terms, and `float(payment)` turns its `Decimal` into a number for the JSON answer.

Restart the server with `python -m ch01_reference_server.app`.

@javascript
The route still starts with the same JSON and `RequestId` checks as the last step. The new part is the last lines of the route, which read the terms from the body:

```javascript
  const payment = monthlyPayment(body.Amount, body.AnnualRate, body.TermMonths);
  res.json({ RequestId: requestId, Success: true, Errors: [], MonthlyPayment: Number(payment.toString()) });
```

* `body.Amount`, `body.AnnualRate`, and `body.TermMonths` read the three terms from the request. This step doesn't check them, so a missing term makes the library fail, and Express reports that as a `500`.
* `monthlyPayment` gets the caller's terms, and `Number(payment.toString())` turns the library's decimal into a plain number.

Restart the server with `node server.js`.

@all
## Try it

Start the server with the command from your language's tab above, and wait for its listening message.

Send a request with a larger loan, 250000 at 0.045 for 360 months:

```pwsh
curl.exe -i -X POST http://localhost:5000/calculate-payment -H "Content-Type: application/json" -d '{"RequestId":"123ABC","Amount":250000,"AnnualRate":0.045,"TermMonths":360}'
```

The answer is `200 OK`, and the payment is for the terms you sent:

```json
{"RequestId":"123ABC","Success":true,"Errors":[],"MonthlyPayment":1266.71}
```

The request editor in the source pane also works. Its starting values give `860.66`, so change the amount or the rate and press **Send** to see the answer change.

## Check it automatically

The check sends a different set of terms from the last step, so it passes only if the server reads the terms from the request. The answer must be `1266.71`. Keep the server running in one terminal, and run the check from a second terminal.

@csharp
Create `ReferenceServer.Tests\CalculatorTests.cs` in the test project you made in Chapter 1. If the file is there from an earlier step in this chapter, replace its contents. The check is one test method:

```csharp
    public async Task Calculate_payment_uses_the_terms_it_is_sent()
    {
        var content = new StringContent("""{"RequestId":"123ABC","Amount":250000,"AnnualRate":0.045,"TermMonths":360}""", Encoding.UTF8, "application/json");
        var response = await Client.PostAsync("/calculate-payment", content);
        Assert.That((int)response.StatusCode, Is.EqualTo(200));
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.That(document.RootElement.GetProperty("MonthlyPayment").GetDecimal(), Is.EqualTo(1266.71m));
    }
```

* The test sends a loan of 250000 at 0.045 for 360 months, which is different from the last step's terms.
* `Assert.That` checks the status, and then the payment has to be `1266.71`.

Start the server with `dotnet run` in the `ReferenceServer` folder, and keep it running. From the solution folder, in a second PowerShell 7 window, run:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 1`.

@python
Replace the contents of `tests\test.py` with the check below, or create the file in your project's `tests` folder. The check is one function:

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
Replace the contents of `tests\test.js` with the check below, or create the file in your project's `tests` folder. The check is one test:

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

