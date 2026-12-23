# Calculate a Fixed Payment

~~~paths
@all
This chapter adds the calculation. It has one endpoint, `POST /calculate-payment`, and it's an action: the caller sends the loan terms, and the server returns the monthly payment. The server stores nothing, so each call stands alone, and the answer depends only on what the caller sent.

This step is the first degree of that endpoint. The route exists, and it answers with the payment for one fixed set of terms: 10000 at 0.06, which is 6 percent a year, for 12 months. It reads only the RequestId from the body, so the payment is the same whatever terms you send. The next step reads the terms from the request.

The complete files for this step are in the Complete files lesson after this one. Copy them from there, since the snippets above are only the parts that change.

@csharp
The route is `CalculatePayment`, in a new controller beside `CoreController`. The new controller inherits the same base class, so its errors take the same shape as every other error in the API. The method starts by checking that the request is JSON:

```csharp
    [HttpPost("calculate-payment")]
    public async Task<IActionResult> CalculatePayment()
    {
        if (!Requests.IsJson(Request))
        {
            return RejectUnsupportedType();
        }
```

* `[HttpPost("calculate-payment")]` answers a POST to `/calculate-payment`.
* `Requests.IsJson(Request)` checks the `Content-Type` header. If the header isn't `application/json`, the method returns `RejectUnsupportedType()`, which answers `415 Unsupported Media Type`.

Next the method reads the body and the `RequestId`, the same way the Chapter 1 routes do:

```csharp
        var errors = new List<string>();
        var body = await Requests.ReadBodyAsync(Request, errors);
        if (body is null)
        {
            return Rejected(400, null, errors);
        }
        string? requestId = Requests.ReadRequestId(body.Value, errors);
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
```

* `Requests.ReadBodyAsync` reads the body and turns it into a JSON value. If the body isn't valid JSON, it adds a message to `errors`, and the method answers `400 Bad Request`.
* `Requests.ReadRequestId` reads the `RequestId`, and adds a message if it's missing or blank.
* When `errors` holds anything, `Rejected` sends it back as the `400` answer.

The last part works out the payment and sends it back:

```csharp
        decimal payment = Payment.MonthlyPaymentFor(10000m, 0.06m, 12);
        return Ok(new PaymentResponse { RequestId = requestId, MonthlyPayment = payment });
    }
```

* `Payment.MonthlyPaymentFor` is the library function you copied in Chapter 1. The terms are fixed at 10000, 0.06, and 12, so the answer is `860.66` every time.
* `Ok(...)` answers `200 OK`, with the `RequestId` and the payment in the body.

Restart the server with `dotnet run` from `ReferenceServer`.

@python
The route is `calculate_payment`. FastAPI calls it for each POST to `/calculate-payment`. The top of the function checks that the request is JSON:

```python
@app.post("/calculate-payment")
async def calculate_payment(request: Request):
    if not is_json(request):
        return unsupported_type()
```

* `@app.post("/calculate-payment")` ties the function to a POST to that address.
* `is_json(request)` checks the `Content-Type` header. If it isn't `application/json`, `unsupported_type()` answers `415 Unsupported Media Type`.

Next the function reads the body and the `RequestId`, the same way the Chapter 1 routes do:

```python
    try:
        body = json.loads(await request.body())
    except ValueError:
        return rejected(400, None, ["The body must be valid JSON."])
    if not isinstance(body, dict):
        return rejected(400, None, ["The body must be a JSON object."])
    request_id = body.get("RequestId")
    if not (isinstance(request_id, str) and request_id.strip()):
        return rejected(400, None, ["RequestId is required."])
```

* `json.loads(await request.body())` reads the body and turns it into a Python value. If the body isn't valid JSON, the `except` branch answers `400 Bad Request`.
* `isinstance(body, dict)` checks that the body is a JSON object, with curly braces, and not a list or a plain value.
* The last check makes sure `RequestId` is a non-blank string.

The last part works out the payment and sends it back:

```python
    payment = monthly_payment(10000, 0.06, 12)
    return JSONResponse({"RequestId": request_id, "Success": True, "Errors": [], "MonthlyPayment": float(payment)})
```

* `monthly_payment` is the function from the `loancalculator` package. The terms are fixed at 10000, 0.06, and 12, so the answer is `860.66` every time.
* `float(payment)` turns the `Decimal` that the library returns into a number that JSON can hold.
* `JSONResponse` sends the answer with `200 OK`, because no status code is given.

Restart the server with `python -m ch01_reference_server.app`.

@javascript
The route is `app.post`. Express calls it for each POST to `/calculate-payment`. The start of the route checks that the request is JSON:

```javascript
app.post("/calculate-payment", (req, res) => {
  if (!isJson(req)) {
    return rejected(res, 415, null, ["The Content-Type must be application/json."]);
  }
```

* `app.post("/calculate-payment", ...)` ties the function to a POST to that address.
* `isJson(req)` checks the `Content-Type` header. If it isn't `application/json`, `rejected` answers `415 Unsupported Media Type`.

Next the route reads the body and the `RequestId`:

```javascript
  let body;
  try {
    body = JSON.parse(req.body ?? "");
  } catch {
    return rejected(res, 400, null, ["The body must be valid JSON."]);
  }
  if (body === null || typeof body !== "object" || Array.isArray(body)) {
    return rejected(res, 400, null, ["The body must be a JSON object."]);
  }
```

* `JSON.parse(req.body)` turns the text into a JavaScript value. If that fails, the `catch` branch answers `400 Bad Request`.
* The check on `body` makes sure the body is a JSON object, and not a list or a plain value.

```javascript
  const requestId = body.RequestId;
  if (typeof requestId !== "string" || requestId.trim() === "") {
    return rejected(res, 400, null, ["RequestId is required."]);
  }
```

* `body.RequestId` reads the value. The check after it makes sure the value is a non-blank string.

The last part works out the payment and sends it back:

```javascript
  const payment = monthlyPayment(10000, 0.06, 12);
  res.json({ RequestId: requestId, Success: true, Errors: [], MonthlyPayment: Number(payment.toString()) });
```

* `monthlyPayment` is the function from the `loancalculator` folder. The terms are fixed at 10000, 0.06, and 12, so the answer is `860.66` every time.
* `payment.toString()` followed by `Number` turns the library's decimal value into a plain number.
* `res.json` sends the answer as JSON, with `200 OK`.

Restart the server with `node server.js`.

@all
## Try it

Start the server with the command from your language's tab above, and wait for its listening message. Stop the old copy first with Ctrl+C if it's still running.

Send a request with the loan terms from the table in Chapter 0:

```pwsh
curl.exe -i -X POST http://localhost:5000/calculate-payment -H "Content-Type: application/json" -d '{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":12}'
```

The answer is `200 OK`, and the body holds the payment:

```json
{"RequestId":"123ABC","Success":true,"Errors":[],"MonthlyPayment":860.66}
```

The answer echoes the `RequestId` you sent. The amount, rate, and term in the body are ignored for now. This step always works out 10000 at 6 percent for 12 months, so you'll get `860.66` whatever you send. The next step reads the terms from the request.

You can also press **Send a request...** in the source pane. It opens the request editor with these terms and a new `RequestId` already filled in. Press **Generate RequestId** if you want a different one, and then **Send**.

## Check it automatically

The check sends the request from this step and passes when the answer is `200 OK` and the payment is `860.66`. Keep the server running in one terminal, and run the check from a second terminal.

@csharp
Create `ReferenceServer.Tests\CalculatorTests.cs` in the test project you made in Chapter 1. If the file is there from an earlier step in this chapter, replace its contents. The check is one test method, and the whole file is at the end of this section:

```csharp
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
* `GetProperty("MonthlyPayment").GetDecimal()` reads the payment from the answer, and the last check compares it with `860.66`.

Start the server with `dotnet run` in the `ReferenceServer` folder, and keep it running. From the solution folder, in a second PowerShell 7 window, run:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 1`.

@python
Create `tests\test.py` in your project's `tests` folder, or replace its contents if the file is there. The check is one function:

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
Create `tests\test.js` in your project's `tests` folder, or replace its contents if the file is there. The check is one test:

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

