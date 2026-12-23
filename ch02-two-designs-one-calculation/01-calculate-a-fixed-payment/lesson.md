~~~paths
@all
# Calculate a Fixed Payment

So far the server only checks requests. This step adds what the calculator is for: a payment. It adds one endpoint, `POST /calculate-payment`, and it's an action. The caller sends the loan terms, the server works out the monthly payment, and it sends the answer back. The server keeps nothing, so each call stands alone.

This step builds the first version of that endpoint. It answers with the payment for one set of terms that never change: 10000 at 6 percent a year, for 12 months. It reads only the `RequestId` from the body. The next lesson reads the terms from the request.

The route checks the request the same way the Test endpoint does, in the same order, and it returns the same error answers. Only the last part is new: the payment.

@csharp
The route goes in a new controller, `CalculatorController`, beside `CoreController`. It inherits from `ApiControllerBase`, so its errors take the same shape as every other error in the API. The method starts with the header check:

```csharp
[HttpPost("calculate-payment")]
public async Task<IActionResult> CalculatePayment()
{
    if (!Requests.IsJson(Request))
    {
        return Rejected(415, null, new List<string> { "The Content-Type must be application/json." });
    }
```

* `[HttpPost("calculate-payment")]` answers a POST to `/calculate-payment`.
* `Requests.IsJson(Request)` checks the `Content-Type` header. If it isn't `application/json`, the method answers `415 Unsupported Media Type`.

Next the method reads the body and the `RequestId`, with the same two helpers the Test endpoint uses:

```csharp
    var errors = new List<string>();
    var body = await Requests.ReadBodyAsync(Request, errors);
    if (body is null)
    {
        return Rejected(400, null, errors);
    }
    string? requestId = Requests.ReadRequestId(body.Value, errors);
    if (requestId is null)
    {
        return Rejected(400, null, errors);
    }
```

The last part works out the payment and sends it back:

```csharp
    decimal payment = Payment.MonthlyPaymentFor(10000m, 0.06m, 12);
    return Ok(new PaymentResponse { RequestId = requestId, MonthlyPayment = payment });
}
```

* `Payment.MonthlyPaymentFor` is the library function you copied in the lesson Copy the Shared Library. The terms are fixed, so the answer is `860.66` every time.
* `PaymentResponse` is the response class from the sample library. It has the `RequestId`, `Success`, and `Errors` fields from every response, plus `MonthlyPayment`.
* `Ok` answers `200 OK`.

Restart the server with `dotnet run` in the `ReferenceServer` folder.

@python
The route is `calculate_payment`. FastAPI calls it for each POST to `/calculate-payment`. The function checks the header first:

```python
@app.post("/calculate-payment")
async def calculate_payment(request: Request):
    if request.headers.get("content-type", "").split(";")[0].strip().lower() != "application/json":
        return rejected(415, None, ["The Content-Type must be application/json."])
```

Next it reads the body and checks the `RequestId`, with the same checks the Test endpoint uses:

```python
    try:
        body = json.loads(await request.body())
    except ValueError:
        return rejected(400, None, ["The body must be valid JSON."])
    if not isinstance(body, dict):
        return rejected(400, None, ["The body must be a JSON object."])
    request_id = body.get("RequestId")
    if not valid_request_id(request_id):
        return rejected(400, None, ["RequestId is required."])
```

The last part works out the payment and sends it back:

```python
    payment = monthly_payment(10000, 0.06, 12)
    return JSONResponse({"RequestId": request_id, "Success": True, "Errors": [], "MonthlyPayment": float(payment)})
```

* `monthly_payment` is the function from the `loancalculator` package you copied. The terms are fixed, so the answer is `860.66` every time.
* `float(payment)` turns the `Decimal` that the library returns into a number that JSON can hold.

Restart the server with `python -m ch01_reference_server.app`.

@javascript
The route is an `app.post` call. Express calls it for each POST to `/calculate-payment`. The route checks the header first:

```javascript
app.post("/calculate-payment", (req, res) => {
  if (!req.is("application/json")) {
    return rejected(res, 415, null, ["The Content-Type must be application/json."]);
  }
```

Next it reads the body and checks the `RequestId`:

```javascript
  let body;
  try {
    body = JSON.parse(req.body);
  } catch {
    return rejected(res, 400, null, ["The body must be valid JSON."]);
  }
  if (body === null || typeof body !== "object" || Array.isArray(body)) {
    return rejected(res, 400, null, ["The body must be a JSON object."]);
  }
  if (!isValidRequestId(body.RequestId)) {
    return rejected(res, 400, null, ["RequestId is required."]);
  }
```

The last part works out the payment and sends it back:

```javascript
  const payment = monthlyPayment(10000, 0.06, 12);
  res.json({ RequestId: body.RequestId, Success: true, Errors: [], MonthlyPayment: Number(payment.toString()) });
});
```

* `monthlyPayment` is the function from the `loancalculator` folder you copied. The terms are fixed, so the answer is `860.66` every time.
* `payment.toString()` followed by `Number` turns the library's decimal value into a plain number.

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
From a second PowerShell 7 window, send a request with the loan terms from The Payment Formula lesson's table:

```pwsh
curl.exe -i -X POST http://localhost:5000/calculate-payment -H "Content-Type: application/json" -d '{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":12}'
```

The first line should be `HTTP/1.1 200 OK`, and the body should be:

```json
{"RequestId":"123ABC","Success":true,"Errors":[],"MonthlyPayment":860.66}
```

The answer repeats the `RequestId`. The amount, rate, and term in the body are ignored for now. This step always works out 10000 at 6 percent for 12 months, so you'll get `860.66` whatever you send. The next lesson, Read the Loan Terms, reads the terms from the request.

You can also press **Send a request** in the source pane. The request editor opens with these terms and a new `RequestId` already filled in. Press **Generate RequestId** if you want a different one, and then **Send**.

Then send a request without a `RequestId`:

```pwsh
curl.exe -i -X POST http://localhost:5000/calculate-payment -H "Content-Type: application/json" -d '{"Amount":10000,"AnnualRate":0.06,"TermMonths":12}'
```

The first line should be `HTTP/1.1 400 Bad Request`, and the `Errors` list should say `RequestId is required.` The answer has no `RequestId` field, because the request didn't give one.

Stop the server with Ctrl+C before you move on.

## Check it automatically

The check sends the request from this step, and it passes when the answer is `200 OK` and the payment is `860.66`. Keep the server running in one window, and run the check from a second one.

@csharp
Create `ReferenceServer.Tests\CalculatorTests.cs` in the test project you made in the lesson The Start-Up Code, and replace the template's `UnitTest1.cs` if you haven't already. The complete file is in the Complete files sub-lesson. The check sends the request with `HttpClient`, then reads the payment from the answer:

```csharp
[Test]
public async Task Calculate_payment_answers_with_the_monthly_payment()
{
    var content = new StringContent("""{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":12}""", Encoding.UTF8, "application/json");
    var response = await Client.PostAsync("/calculate-payment", content);
    Assert.That((int)response.StatusCode, Is.EqualTo(200));
    using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    Assert.That(document.RootElement.GetProperty("MonthlyPayment").GetDecimal(), Is.EqualTo(860.66m));
}
```

* `Client.PostAsync` sends the request to the running server.
* `Assert.That((int)response.StatusCode, Is.EqualTo(200))` fails the test unless the server answers `200 OK`.
* The last two lines read the payment from the answer and compare it with `860.66`.

From the solution folder, in a second PowerShell 7 window, run:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 1`.

@python
Create `tests\test.py` in your project's `tests` folder, or replace its contents if the file is there. The complete file is in the Complete files sub-lesson. The check is one function:

```python
def test_calculate_payment_answers_with_the_monthly_payment():
    body = json.dumps({"RequestId": "123ABC", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}).encode("utf-8")
    request = urllib.request.Request(f"{BASE}/calculate-payment", data=body, headers={"Content-Type": "application/json"}, method="POST")
    with urllib.request.urlopen(request, timeout=5) as response:
        assert response.status == 200
        answer = json.loads(response.read().decode("utf-8"))
    assert answer["MonthlyPayment"] == 860.66
```

* `json.dumps` turns the request into JSON text, and `urllib.request` sends it to the server.
* `response.status == 200` checks the status, and the last line checks the payment.

With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `1 passed`.

@javascript
Create `tests\test.js` in your project's `tests` folder, or replace its contents if the file is there. The complete file is in the Complete files sub-lesson. The check is one test:

```javascript
test("calculate-payment answers with the monthly payment", async () => {
  const response = await fetch(`${BASE}/calculate-payment`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ RequestId: "123ABC", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 }),
  });
  assert.equal(response.status, 200);
  const answer = await response.json();
  assert.equal(answer.MonthlyPayment, 860.66);
});
```

* `fetch` sends the request, and `JSON.stringify` turns the terms into JSON text.
* `assert.equal(response.status, 200)` fails the test unless the answer is `200 OK`.
* The last assertion compares the payment with `860.66`.

With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 1`.
~~~
