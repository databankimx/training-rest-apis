# Change a Quote

~~~paths
@all
A caller changes an open quote with `PUT /loan-quotes/{id}`. The body carries all three loan terms, and the server works out the payment again for the new terms. The answer is `200 OK` with the changed quote. The Id stays the same, and so does the status.

A `PUT` replaces the whole quote, so the body has to carry every term, even the ones that didn't change. The route checks in the same order as the other write routes: the body, the `RequestId`, the Id, the status, the shape of each term, and then the rules. A quote that doesn't exist answers `404 Not Found`. A quote that has been accepted answers `409 Conflict`, because an accepted quote is a promise that can't be changed in place.

The complete files for this lesson are in the Complete files lesson after this one.

@csharp
### Replacing the quote

`QuoteStore.Replace` builds a new `Quote` with the new terms and keeps the old status, then puts it in the dictionary in place of the old one. A `record` can't change its fields, so the store makes a new copy instead.

```csharp
    public static Quote Replace(string id, decimal amount, decimal annualRate, int termMonths, decimal payment)
    {
        var existing = quotes[id];
        var quote = new Quote(id, amount, annualRate, termMonths, payment, existing.Status);
        quotes[id] = quote;
        return quote;
    }
```

The route is a method in `QuotesController`. It reads the body with the same helper the create route uses, then it runs the checks.

```csharp
        // PUT /loan-quotes/{id} replaces the terms of an open quote. The payment is worked out again.
    [HttpPut("loan-quotes/{id}")]
    public async Task<IActionResult> ChangeQuote(string id)
    {
        // Read the body and the optional RequestId.
        var (body, requestId, error) = await ReadRequest();
        if (error is not null)
        {
            return error;
        }
        // The quote must exist before it can be changed.
        Quote? existing = QuoteStore.Find(id);
        if (existing is null)
        {
            return Rejected(404, requestId, new List<string> { $"No quote has the Id {id}." });
        }
        // An accepted quote can't be changed.
        if (existing.Status == "Accepted")
        {
            return Rejected(409, requestId, new List<string> { "An accepted quote can't be changed." });
        }
        // A PUT replaces all three terms, so each one must be present and a number.
        var errors = CheckTerms(body!.Value, allRequired: true);
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        // Check the rules for the new terms.
        LoanRequest loan = body.Value.Deserialize<LoanRequest>()!;
        errors.AddRange(Validation.ValidateTerms(loan.Amount, loan.AnnualRate, loan.TermMonths));
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        // Work out the payment for the new terms, and replace the quote. The status is kept.
        decimal payment = Payment.MonthlyPaymentFor(loan.Amount, loan.AnnualRate, loan.TermMonths);
        Quote changed = QuoteStore.Replace(id, loan.Amount, loan.AnnualRate, loan.TermMonths, payment);
        // Answer 200 OK with the changed quote.
        return StatusCode(200, Answer(requestId, changed));
    }
```

* The `Find` call and the `404` come before the body checks, so a request for a quote that doesn't exist gets a `404` no matter what the body says.
* The `409` check uses the status the store holds. Quotes start `Open` and nothing sets them to `Accepted` yet. The lesson Accept a Quote does that, and it's where the `409` gets its test.
* `CheckTerms` and `Validation.ValidateTerms` run in the same two passes as the create route.

@python
### Replacing the quote

`store.replace` builds the new quote from the new terms. It keeps the old status, and it puts the quote in the dictionary in place of the old one.

```python
def replace(quote_id: str, amount, annual_rate, term_months, payment: float) -> dict:
    quote = {
        "Id": quote_id,
        "Amount": amount,
        "AnnualRate": annual_rate,
        "TermMonths": term_months,
        "MonthlyPayment": payment,
        "Status": _quotes[quote_id]["Status"],
    }
    _quotes[quote_id] = quote
    return quote
```

The route is a function in `app.py`. It reads the body with `read_body`, then runs the checks.

```python
@app.put("/loan-quotes/{quote_id}")
async def change_quote(quote_id: str, request: Request):
    # Read the body, as the create route does.
    body, error = await read_body(request)
    if error is not None:
        return error
    # Check the optional RequestId.
    errors = []
    request_id = read_request_id(body, errors)
    if errors:
        return rejected(400, None, errors)
    # The quote must exist before it can be changed.
    quote = store.find(quote_id)
    if quote is None:
        return rejected(404, request_id, [f"No quote has the Id {quote_id}."])
    # An accepted quote can't be changed.
    if quote["Status"] == "Accepted":
        return rejected(409, request_id, ["An accepted quote can't be changed."])
    # A PUT replaces all three terms, so each one must be present and a number.
    errors = check_terms(body, required=True)
    if not errors:
        errors = validate_terms(body["Amount"], body["AnnualRate"], body["TermMonths"])
    if errors:
        return rejected(400, request_id, errors)
    # Work out the payment for the new terms, and replace the quote. The status is kept.
    payment = monthly_payment(body["Amount"], body["AnnualRate"], body["TermMonths"])
    changed = store.replace(quote_id, body["Amount"], body["AnnualRate"], body["TermMonths"], float(payment))
    # Answer 200 OK with the changed quote.
    return JSONResponse(envelope(request_id, **changed))
```

* The `find` call and the `404` come before the body checks, so a request for a quote that doesn't exist gets a `404` no matter what the body says.
* The `409` check reads the status the store holds. Quotes start `Open` and nothing sets them to `Accepted` yet. The lesson Accept a Quote does that, and it's where the `409` gets its test.
* `check_terms` and `validate_terms` run in the same two passes as the create route.

@javascript
### Replacing the quote

`replaceQuote` builds the new quote from the new terms. It keeps the old status, and it puts the quote in the `Map` in place of the old one.

```javascript
export function replaceQuote(id, amount, annualRate, termMonths, payment) {
  const quote = {
    Id: id,
    Amount: amount,
    AnnualRate: annualRate,
    TermMonths: termMonths,
    MonthlyPayment: payment,
    Status: quotes.get(id).Status,
  };
  quotes.set(id, quote);
  return quote;
}
```

The route is a `put` handler in `server.js`. It reads the body with `readBody`, then runs the checks.

```javascript
app.put("/loan-quotes/:id", (req, res) => {
  // Read the body, as the create route does.
  const body = readBody(req, res);
  if (body === null) return;
  // Check the optional RequestId.
  const errors = [];
  const requestId = readRequestId(body, errors);
  if (errors.length > 0) return rejected(res, 400, null, errors);
  // The quote must exist before it can be changed.
  const quote = findQuote(req.params.id);
  if (!quote) return rejected(res, 404, requestId, [`No quote has the Id ${req.params.id}.`]);
  // An accepted quote can't be changed.
  if (quote.Status === "Accepted") return rejected(res, 409, requestId, ["An accepted quote can't be changed."]);
  // A PUT replaces all three terms, so check each one, then check the rules.
  let problems = checkTerms(body, true);
  if (problems.length === 0) problems = validateTerms(body.Amount, body.AnnualRate, body.TermMonths);
  if (problems.length > 0) return rejected(res, 400, requestId, problems);
  // Work out the payment for the new terms, and replace the quote. The status is kept.
  const payment = monthlyPayment(body.Amount, body.AnnualRate, body.TermMonths);
  const changed = replaceQuote(req.params.id, body.Amount, body.AnnualRate, body.TermMonths, Number(payment.toString()));
  // Answer 200 OK with the changed quote.
  res.json(answer(requestId, changed));
});
```

* The `findQuote` call and the `404` come before the body checks, so a request for a quote that doesn't exist gets a `404` no matter what the body says.
* The `409` check reads the status the store holds. Quotes start `Open` and nothing sets them to `Accepted` yet. The lesson Accept a Quote does that, and it's where the `409` gets its test.
* `checkTerms` and `validateTerms` run in the same two passes as the create route.

@all
## Try it

Change the quote in the store to a 24-month term. Use the Id from the create route in a previous lesson, or the seed quote:

```pwsh
curl.exe -i -X PUT http://localhost:5000/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7 -H "Content-Type: application/json" -d '{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":24}'
```

The first line is `HTTP/1.1 200 OK`. The body shows `TermMonths` as `24`, the payment `443.21`, and the status `Open`. Read the quote again with a `GET` and the new term is there.

Next, leave out the term:

```pwsh
curl.exe -i -X PUT http://localhost:5000/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7 -H "Content-Type: application/json" -d '{"Amount":10000,"AnnualRate":0.06}'
```

The first line is `HTTP/1.1 400 Bad Request`, and the `Errors` list says `TermMonths is required.` The quote keeps the term it had before.

## Check it automatically

Before you run these checks, stop the server and start it again. The Try it section above changed the seed quote, and the read checks depend on the seed quote as the server started. Without the restart, the read checks fail.

The check file gets four new tests. Each one changes a quote or tries to, then checks the answer or the stored quote.

* The first checks that the terms change, the payment is worked out again as `443.21`, and the status stays `Open`.
* The second checks that a `RequestId` in the body comes back in the answer.
* The third checks that a change to an unknown Id answers `404`.
* The fourth checks that a bad term answers `400`, and that the stored quote keeps its old term.

@csharp
Add these tests to the `QuoteTests` class in `ReferenceServer.Tests\QuoteTests.cs`, after the read tests. They use the `Send` helper from the lesson The Store and the `CreateQuote` helper from the lesson Create a Quote:

```csharp
    [Test]
    public async Task Put_changes_the_terms_and_recomputes_the_payment()
    {
        var id = await CreateQuote();
        var (status, _, body) = await Send(HttpMethod.Put, $"/loan-quotes/{id}", """{"Amount":10000,"AnnualRate":0.06,"TermMonths":24}""");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(body.GetProperty("TermMonths").GetInt32(), Is.EqualTo(24));
        Assert.That(body.GetProperty("MonthlyPayment").GetDecimal(), Is.EqualTo(443.21m));
        Assert.That(body.GetProperty("Status").GetString(), Is.EqualTo("Open"));
    }
```

The other three tests follow the same pattern. Run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 13`.

@python
Add these tests to `tests\test.py`, after the read tests. They use the `call` and `create_quote` helpers from earlier lessons:

```python
def test_put_changes_the_terms_and_recomputes_the_payment():
    quote_id = create_quote()
    status, _, answer = call("PUT", f"/loan-quotes/{quote_id}", {"Amount": 10000, "AnnualRate": 0.06, "TermMonths": 24})
    assert status == 200
    assert answer["Id"] == quote_id
    assert answer["TermMonths"] == 24
    assert answer["MonthlyPayment"] == 443.21
    assert answer["Status"] == "Open"
```

The other three tests follow the same pattern. With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `13 passed`.

@javascript
Add these tests to `tests/test.js`, after the read tests. They use the `call` and `createQuote` helpers from earlier lessons:

```javascript
test("put changes the terms and recomputes the payment", async () => {
  const id = await createQuote();
  const { status, answer } = await call("PUT", `/loan-quotes/${id}`, { Amount: 10000, AnnualRate: 0.06, TermMonths: 24 });
  assert.equal(status, 200);
  assert.equal(answer.Id, id);
  assert.equal(answer.TermMonths, 24);
  assert.equal(answer.MonthlyPayment, 443.21);
  assert.equal(answer.Status, "Open");
});
```

The other three tests follow the same pattern. With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 13`.

~~~

---
