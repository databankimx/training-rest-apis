# Create a Quote

~~~paths
@all
A quote begins with a `POST`. The caller sends the request base and the three loan terms, and the server works out the payment, stores the quote, and answers with the new quote. This lesson adds that route. It uses the helpers from the lesson The Store, and it follows the same order of checks as the calculation endpoint: the content type, the body, the `RequestId`, the shape of each term, and then the rules.

A few things are new in this route:

* The server chooses the Id. The caller doesn't send one, so the answer always carries a new `Id`.
* The answer is `201 Created`, not `200 OK`, because a new record now exists. The `Location` header gives its address, so the caller knows where to read it back.
* The stored quote starts with `Status` set to `Open`.
* A `RequestId` in the body is optional. When the caller sends one, the answer repeats it. When it doesn't, the answer has no `RequestId` field.

The complete files for this lesson are in the Complete files lesson after this one.

@csharp
### The create route

The route is a method in `QuotesController`. It reads the request with the helper from the last lesson, and it checks the terms in two passes: first the shape, then the rules.

```csharp
        // POST /loan-quotes creates a quote and answers 201 Created.
    [HttpPost("loan-quotes")]
    public async Task<IActionResult> CreateQuote()
    {
        // Read the body and the optional RequestId. ReadRequest sends the error answer itself when something is wrong.
        var (body, requestId, error) = await ReadRequest();
        if (error is not null)
        {
            return error;
        }
        // Check that each term is present and is a number.
        var errors = CheckTerms(body!.Value, allRequired: true);
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        // Turn the body into a LoanRequest, then check the rules for the terms.
        LoanRequest loan = body.Value.Deserialize<LoanRequest>()!;
        errors.AddRange(Validation.ValidateTerms(loan.Amount, loan.AnnualRate, loan.TermMonths));
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        // Work out the payment, then store the new quote. Its status starts as Open.
        decimal payment = Payment.MonthlyPaymentFor(loan.Amount, loan.AnnualRate, loan.TermMonths);
        Quote quote = QuoteStore.Add(loan.Amount, loan.AnnualRate, loan.TermMonths, payment);
        // Point the Location header at the new quote, then answer 201 Created.
        Response.Headers.Location = $"/loan-quotes/{quote.Id}";
        return StatusCode(201, Answer(requestId, quote));
    }
```

* `CheckTerms` runs first and catches a missing term or one that isn't a number. If it finds any, the route answers `400` before it looks at the values.
* `Validation.ValidateTerms` runs second, and it checks the limits. Both passes add their messages to the same list, so the answer reports every problem at once.
* `Response.Headers.Location` sets the `Location` header before the `201` is returned.
* `QuoteStore.Add` makes the new quote, with its `Id` and its `Open` status, and returns it.

The `Answer` helper builds the response from the quote:

```csharp
    private static Dictionary<string, object?> Answer(string? requestId, Quote quote)
    {
        var answer = new Dictionary<string, object?>();
        if (requestId is not null)
        {
            answer["RequestId"] = requestId;
        }
        answer["Success"] = true;
        answer["Errors"] = new List<string>();
        answer["Id"] = quote.Id;
        answer["Amount"] = quote.Amount;
        answer["AnnualRate"] = quote.AnnualRate;
        answer["TermMonths"] = quote.TermMonths;
        answer["MonthlyPayment"] = quote.MonthlyPayment;
        answer["Status"] = quote.Status;
        return answer;
    }
```

* `RequestId` is added only when the request sent one, so the answer leaves it out otherwise.
* The response base comes first, then the quote's own fields.

@python
### The create route

The route is a function in `app.py`. It reads the body with `read_body`, and then it checks the terms in two passes: first the shape, then the rules.

```python
@app.post("/loan-quotes")
async def create_quote(request: Request):
    # Read the body. This returns an error answer when the content type or the JSON is wrong.
    body, error = await read_body(request)
    if error is not None:
        return error
    # Check the optional RequestId. If it's present, it must be text that isn't blank.
    errors = []
    request_id = read_request_id(body, errors)
    if errors:
        return rejected(400, None, errors)
    # Check that each term is present and is a number.
    errors = check_terms(body, required=True)
    # Check the rules for the terms. Skip them when a term is missing or isn't a number.
    if not errors:
        errors = validate_terms(body["Amount"], body["AnnualRate"], body["TermMonths"])
    if errors:
        return rejected(400, request_id, errors)
    # Work out the payment, then store the new quote. Its status starts as Open.
    payment = monthly_payment(body["Amount"], body["AnnualRate"], body["TermMonths"])
    quote = store.add(body["Amount"], body["AnnualRate"], body["TermMonths"], float(payment))
    # Answer 201 Created, and point the Location header at the new quote.
    return JSONResponse(envelope(request_id, **quote), status_code=201, headers={"Location": f"/loan-quotes/{quote['Id']}"})
```

* `check_terms(body, required=True)` runs first and catches a missing term or one that isn't a number. Only when it finds none does `validate_terms` check the limits.
* `envelope` builds the answer. It puts `RequestId` first when there is one, and then the quote's fields, which come from the dictionary the store returned.
* `headers={"Location": ...}` sets the `Location` header on the `201`.

@javascript
### The create route

The route is a `post` handler in `server.js`. It reads the body with `readBody`, and it checks the terms in two passes: first the shape, then the rules.

```javascript
app.post("/loan-quotes", (req, res) => {
  // Read the body. readBody sends the error answer itself when the content type or the JSON is wrong.
  const body = readBody(req, res);
  if (body === null) return;
  // Check the optional RequestId. If it's present, it must be text that isn't blank.
  const errors = [];
  const requestId = readRequestId(body, errors);
  if (errors.length > 0) return rejected(res, 400, null, errors);
  // Check that each term is present and is a number. Then check the rules, but only when the shapes are right.
  let problems = checkTerms(body, true);
  if (problems.length === 0) problems = validateTerms(body.Amount, body.AnnualRate, body.TermMonths);
  if (problems.length > 0) return rejected(res, 400, requestId, problems);
  // Work out the payment, then store the new quote. Its status starts as Open.
  const payment = monthlyPayment(body.Amount, body.AnnualRate, body.TermMonths);
  const quote = addQuote(body.Amount, body.AnnualRate, body.TermMonths, Number(payment.toString()));
  // Answer 201 Created, and point the Location header at the new quote.
  res.status(201).set("Location", `/loan-quotes/${quote.Id}`).json(answer(requestId, quote));
});
```

* `checkTerms(body, true)` runs first and catches a missing term or one that isn't a number. Only when it finds none does `validateTerms` check the limits.
* `res.status(201).set("Location", ...)` sets the status and the header before the body is sent.
* `answer` builds the response, with `RequestId` first when there is one, and the quote's fields after it.

@all
## Try it

Send a valid quote. The first line should be `HTTP/1.1 201 Created`, and the `Location` header gives the address of the new quote:

```pwsh
curl.exe -i -X POST http://localhost:5000/loan-quotes -H "Content-Type: application/json" -d '{"RequestId":"123ABC","Amount":250000,"AnnualRate":0.045,"TermMonths":360}'
```

The body repeats `RequestId`, and it shows the new `Id`, the payment `1266.71`, and the status `Open`.

Next, send a request with a bad term:

```pwsh
curl.exe -i -X POST http://localhost:5000/loan-quotes -H "Content-Type: application/json" -d '{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":0}'
```

The first line is `HTTP/1.1 400 Bad Request`, and the `Errors` list says `TermMonths must be between 1 and 600.` No quote is stored.

## Check it automatically

The check file gets three new tests. Each one sends a create request and checks the answer.

* The first checks that a good request answers `201 Created`, with a `Location` header that points to the new quote, a `RequestId` that comes back, a payment of `860.66`, and the status `Open`.
* The second checks that a request without a `RequestId` still creates the quote, and the answer has no `RequestId` field.
* The third checks that a term outside its limit answers `400`, with the limit's message in the `Errors` list.

@csharp
Add these tests to the `QuoteTests` class in `ReferenceServer.Tests\QuoteTests.cs`, after the two list tests. They use the `Send` helper from the lesson The Store:

```csharp
    [Test]
    public async Task Create_answers_201_with_a_location_and_the_quote()
    {
        var (status, location, body) = await Send(HttpMethod.Post, "/loan-quotes", """{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":12}""");
        Assert.That(status, Is.EqualTo(201));
        Assert.That(location, Is.EqualTo($"/loan-quotes/{body.GetProperty("Id").GetString()}"));
        Assert.That(body.GetProperty("RequestId").GetString(), Is.EqualTo("123ABC"));
        Assert.That(body.GetProperty("MonthlyPayment").GetDecimal(), Is.EqualTo(860.66m));
        Assert.That(body.GetProperty("Status").GetString(), Is.EqualTo("Open"));
    }
```

The other two tests follow the same pattern. Run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 5`.

@python
Add these tests to `tests\test.py`, after the two list tests. They use the `call` helper from the lesson The Store:

```python
def test_create_answers_201_with_a_location_and_the_quote():
    status, headers, answer = call("POST", "/loan-quotes", {"RequestId": "123ABC", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12})
    assert status == 201
    assert headers["Location"] == f"/loan-quotes/{answer['Id']}"
    assert answer["RequestId"] == "123ABC"
    assert answer["MonthlyPayment"] == 860.66
    assert answer["Status"] == "Open"
```

The other two tests follow the same pattern. With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `5 passed`.

@javascript
Add these tests to `tests/test.js`, after the two list tests. They use the `call` helper from the lesson The Store:

```javascript
test("create answers 201 with a location and the quote", async () => {
  const { status, location, answer } = await call("POST", "/loan-quotes", { RequestId: "123ABC", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 });
  assert.equal(status, 201);
  assert.equal(location, `/loan-quotes/${answer.Id}`);
  assert.equal(answer.RequestId, "123ABC");
  assert.equal(answer.MonthlyPayment, 860.66);
  assert.equal(answer.Status, "Open");
});
```

The other two tests follow the same pattern. With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 5`.

~~~

---
