# Create a Quote

~~~paths
@all
Creating a quote is a POST to the collection, `/loan-quotes`. The caller sends the three loan terms and a RequestId. The server checks the body in two passes, which you saw in Chapter 2. The first pass checks the shape: every term is present and is a number. The second pass checks the rules, such as an amount above zero.

A shape problem gets `400 Bad Request`. A value that breaks a rule gets `422 Unprocessable Entity`, the split from Chapter 5. When both passes are clean, the server works out the payment, stores the quote under a new Id, and answers `201 Created`.

The store's `Add` method and the helpers were explained in the first step. This step uses them, and it adds the route that calls them.

The complete files for this step are in the Complete files lesson after this one. Copy them from there, since the snippets above are only the parts that change.

@csharp
The route is `CreateQuote`. It runs in the order the other languages use.

```csharp
    [HttpPost("loan-quotes")]
    public async Task<IActionResult> CreateQuote()
    {
        var (body, requestId, error) = await ReadRequest();
        if (error is not null)
        {
            return error;
        }
        var errors = CheckTerms(body!.Value, allRequired: true);
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
```

* `[HttpPost("loan-quotes")]` answers a POST to `/loan-quotes`.
* `var (body, requestId, error) = await ReadRequest();` unpacks the three values from the helper. If `error` has a value, the request was bad, and the route returns that answer straight away.
* `CheckTerms(..., allRequired: true)` makes every term required, because a new quote needs all three.
* A shape problem returns `400`.

```csharp
        LoanRequest loan = body.Value.Deserialize<LoanRequest>()!;
        errors = Validation.ValidateTerms(loan.Amount, loan.AnnualRate, loan.TermMonths);
        if (errors.Count > 0)
        {
            return Rejected(422, requestId, errors);
        }
        decimal payment = Payment.MonthlyPaymentFor(loan.Amount, loan.AnnualRate, loan.TermMonths);
        Quote quote = QuoteStore.Add(loan.Amount, loan.AnnualRate, loan.TermMonths, payment);
        Response.Headers.Location = $"/loan-quotes/{quote.Id}";
        return StatusCode(201, Answer(requestId, quote));
    }
```

* `Deserialize<LoanRequest>()` turns the JSON into a `LoanRequest` object, so the code can read `loan.Amount` instead of looking up each name. The checks above made sure every term is there, so the `!` is safe.
* `Validation.ValidateTerms` is the library's rule check, and a rule problem returns `422`.
* `Payment.MonthlyPaymentFor` works out the payment, and `QuoteStore.Add` stores the quote.
* `Response.Headers.Location` sets the `Location` header to the address of the new quote.
* `StatusCode(201, ...)` answers `201 Created` with the quote.

@python
The route is `create_quote`. It runs the same checks in the same order.

```python
@app.post("/loan-quotes")
async def create_quote(request: Request):
    body, error = await read_body(request)
    if error is not None:
        return error
    request_id = body["RequestId"]
    errors = check_terms(body, required=True)
    if errors:
        return rejected(400, request_id, errors)
```

* `@app.post("/loan-quotes")` answers a POST to `/loan-quotes`.
* `read_body` returns a pair. If the second item is an error answer, the route returns it straight away.
* `check_terms(body, required=True)` makes every term required, and a shape problem returns `400`.

```python
    errors = validate_terms(body["Amount"], body["AnnualRate"], body["TermMonths"])
    if errors:
        return rejected(422, request_id, errors)
    payment = float(monthly_payment(body["Amount"], body["AnnualRate"], body["TermMonths"]))
    quote = store.add(body["Amount"], body["AnnualRate"], body["TermMonths"], payment)
    return JSONResponse(envelope(request_id, **quote), status_code=201,
                        headers={"Location": f"/loan-quotes/{quote['Id']}"})
```

* `validate_terms` is the library's rule check, and a rule problem returns `422`.
* `monthly_payment` works out the payment. `float(...)` turns it into a number that JSON can hold.
* `store.add` stores the quote and returns it.
* `JSONResponse` takes `status_code=201` for the status and `headers=` for the `Location` header.

@javascript
The route is `app.post`. It runs the same checks in the same order.

```javascript
app.post("/loan-quotes", (req, res) => {
  const body = readBody(req, res);
  if (body === null) return;
  const requestId = body.RequestId;
  let errors = checkTerms(body, true);
  if (errors.length > 0) return rejected(res, 400, requestId, errors);
```

* `readBody` sends the error answer itself and returns `null`. The route stops when it gets `null`.
* `checkTerms(body, true)` makes every term required, and a shape problem returns `400`.

```javascript
  errors = validateTerms(body.Amount, body.AnnualRate, body.TermMonths);
  if (errors.length > 0) return rejected(res, 422, requestId, errors);
  const payment = Number(monthlyPayment(body.Amount, body.AnnualRate, body.TermMonths).toString());
  const quote = addQuote(body.Amount, body.AnnualRate, body.TermMonths, payment);
  res.status(201).set("Location", `/loan-quotes/${quote.Id}`).json(answer(requestId, quote));
});
```

* `validateTerms` is the library's rule check, and a rule problem returns `422`.
* `monthlyPayment` works out the payment, and `.toString()` followed by `Number` turns the library's decimal into a plain number.
* `res.status(201)` sets the status, and `.set("Location", ...)` sets the header. `.json(...)` sends the answer.

@all
## Try it

Create a quote, and look at the headers as well as the body:

```pwsh
curl.exe -i -X POST http://localhost:5000/loan-quotes -H "Content-Type: application/json" -d '{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":12}'
```

The answer is `201 Created`. Your Id will be different:

```text
HTTP/1.1 201 Created
location: /loan-quotes/6b1f0c2e-8a4d-4e7b-9c3a-2d5e8f1a7b90
content-type: application/json

{"RequestId":"123ABC","Success":true,"Errors":[],"Id":"6b1f0c2e-8a4d-4e7b-9c3a-2d5e8f1a7b90","Amount":10000,"AnnualRate":0.06,"TermMonths":12,"MonthlyPayment":860.66,"Status":"Open"}
```

Now send a body with a shape problem. The amount is text, not a number:

```pwsh
curl.exe -i -X POST http://localhost:5000/loan-quotes -H "Content-Type: application/json" -d '{"RequestId":"123ABC","Amount":"ten thousand","AnnualRate":0.06,"TermMonths":12}'
```

```text
HTTP/1.1 400 Bad Request

{"RequestId":"123ABC","Success":false,"Errors":["Amount must be a number."]}
```

And one with a rule problem, where the shape is fine but the amount is negative:

```pwsh
curl.exe -i -X POST http://localhost:5000/loan-quotes -H "Content-Type: application/json" -d '{"RequestId":"123ABC","Amount":-5,"AnnualRate":0.06,"TermMonths":12}'
```

```text
HTTP/1.1 422 Unprocessable Entity

{"RequestId":"123ABC","Success":false,"Errors":["Amount must be greater than 0."]}
```

## Check it automatically

The check creates a quote with the terms from Chapter 2, and checks the answer. It passes when the answer is `201 Created`, the `Location` header is set, the payment is `860.66`, and the status is `Open`.

The helpers from the first step are still in the check file. This step adds one test.

@csharp
Add this method inside the `QuoteTests` class in `ReferenceServer.Tests\QuoteTests.cs`, after the last test:

```csharp
    [Test]
    public async Task Create_answers_201_with_a_location_and_the_payment()
    {
        var (status, location, body) = await Send(HttpMethod.Post, "/loan-quotes", """{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":12}""");
        Assert.That(status, Is.EqualTo(201));
        Assert.That(location, Does.StartWith("/loan-quotes/"));
        Assert.That(body.GetProperty("MonthlyPayment").GetDecimal(), Is.EqualTo(860.66m));
        Assert.That(body.GetProperty("Status").GetString(), Is.EqualTo("Open"));
    }
```

* The `"""` lines around the JSON are a raw string literal. It lets the JSON contain quote marks without escaping each one.
* `GetProperty` reads one field from the answer, and `GetDecimal` reads it as a decimal number.

From the solution folder, in a second PowerShell 7 window, run:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 2`.

@python
Add this function to the end of `tests\test.py`:

```python
def test_create_answers_201_with_a_location_and_the_payment():
    status, headers, answer = call("POST", "/loan-quotes", {"RequestId": "123ABC", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12})
    assert status == 201
    assert headers["Location"].startswith("/loan-quotes/")
    assert answer["MonthlyPayment"] == 860.66
    assert answer["Status"] == "Open"
```

* `headers["Location"]` reads one header from the answer.
* `startswith` checks that the text begins with the expected path.

Run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `2 passed`.

@javascript
Add this test to the end of `tests/test.js`:

```javascript
test("create answers 201 with a Location and the payment", async () => {
  const { status, location, answer } = await call("POST", "/loan-quotes", { RequestId: "123ABC", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 });
  assert.equal(status, 201);
  assert.ok(location.startsWith("/loan-quotes/"));
  assert.equal(answer.MonthlyPayment, 860.66);
  assert.equal(answer.Status, "Open");
});
```

* `location` comes from the `call` helper, which reads the `Location` header.
* `assert.ok` checks that the value is true, and `assert.equal` checks that two values match.

Run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 2`.

~~~

---
