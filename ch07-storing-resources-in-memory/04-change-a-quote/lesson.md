# Change a Quote

~~~paths
@all
A quote can change in two ways. PUT replaces the quote's terms, so the caller sends all three. PATCH changes only the terms it sends, and keeps the rest from the stored quote. Both use the same address as the read, and both answer with the full quote.

The checks run in a fixed order. First, the quote must exist, or the answer is `404 Not Found`. Second, the quote must not be accepted, or the answer is `409 Conflict`. Third, the body must have the right shape, which is `400`. Last, the rules must hold, which is `422`. The `409` comes before the body is checked. Step 6 is where a quote becomes accepted, and this check is what keeps an accepted quote's terms fixed.

> **Aside: Why the 409 comes before the body checks.** A quote that's already accepted can't change, whatever the body says. Checking the body first would tell the caller its body is wrong, when the real problem is that the quote is closed.

The complete files for this step are in the Complete files lesson after this one. Copy them from there, since the snippets above are only the parts that change.

@csharp
The store gets a `Replace` method. It builds a new quote with the new values and stores it, because a `record` can't be changed in place.

```csharp
    public static Quote? Replace(string quoteId, decimal amount, decimal annualRate, int termMonths, decimal payment)
    {
        if (!quotes.TryGetValue(quoteId, out var existing))
        {
            return null;
        }
        var updated = existing with { Amount = amount, AnnualRate = annualRate, TermMonths = termMonths, MonthlyPayment = payment };
        quotes[quoteId] = updated;
        return updated;
    }
```

* `existing with { ... }` copies the quote and changes only the fields listed. This is the "record copy" idea from the first step.

The controller has one method, `ChangeQuote`, that both PUT and PATCH call. It starts by finding the quote and checking its state:

```csharp
    private async Task<IActionResult> ChangeQuote(string id, bool replacing)
    {
        var (body, requestId, error) = await ReadRequest();
        if (error is not null)
        {
            return error;
        }
        Quote? quote = QuoteStore.Find(id);
        if (quote is null)
        {
            return Rejected(404, requestId, new List<string> { "No quote has that Id." });
        }
        if (quote.Status == "Accepted")
        {
            return Rejected(409, requestId, new List<string> { "The quote has been accepted, so its terms can't change." });
        }
```

* `replacing` is `true` for PUT and `false` for PATCH. It's checked in the next part.
* The `404` and `409` checks come before the terms are checked, in the order described above.

Next, the terms are checked and read:

```csharp
        var errors = CheckTerms(body!.Value, replacing);
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        decimal amount = body.Value.TryGetProperty("Amount", out var amountValue) ? amountValue.GetDecimal() : quote.Amount;
        decimal annualRate = body.Value.TryGetProperty("AnnualRate", out var rateValue) ? rateValue.GetDecimal() : quote.AnnualRate;
        int termMonths = body.Value.TryGetProperty("TermMonths", out var termValue) ? termValue.GetInt32() : quote.TermMonths;
```

* `CheckTerms(..., replacing)` requires every term for PUT, and only checks the terms that are present for PATCH.
* Each `TryGetProperty` line uses the value from the body if the caller sent it, and the stored value if the caller didn't. The `?:` operator picks between the two.

Last, the rules are checked, the payment is worked out, and the quote is saved:

```csharp
        errors = Validation.ValidateTerms(amount, annualRate, termMonths);
        if (errors.Count > 0)
        {
            return Rejected(422, requestId, errors);
        }
        decimal payment = Payment.MonthlyPaymentFor(amount, annualRate, termMonths);
        Quote updated = QuoteStore.Replace(id, amount, annualRate, termMonths, payment)!;
        return StatusCode(200, Answer(requestId, updated));
    }
```

* A rule problem returns `422`.
* The payment is worked out again, because the rate or the term may have changed.
* `Replace` stores the quote, and the answer is `200 OK` with the updated quote.

The two routes are short, because they only pick the flag:

```csharp
    [HttpPut("loan-quotes/{id}")]
    public Task<IActionResult> ReplaceQuote(string id) => ChangeQuote(id, replacing: true);

    [HttpPatch("loan-quotes/{id}")]
    public Task<IActionResult> ChangeQuoteFields(string id) => ChangeQuote(id, replacing: false);
```

* `[HttpPut]` and `[HttpPatch]` make each method answer its own HTTP method on the same address.

@python
The store gets a `replace` function. Like the C# version, it builds a new dictionary with the changed values.

```python
def replace(quote_id: str, amount, annual_rate, term_months, payment: float) -> dict | None:
    existing = _quotes.get(quote_id)
    if existing is None:
        return None
    updated = {**existing, "Amount": amount, "AnnualRate": annual_rate, "TermMonths": term_months, "MonthlyPayment": payment}
    _quotes[quote_id] = updated
    return updated
```

* `{**existing, ...}` copies the old quote's keys, and the keys after the comma replace the values that changed.

The shared function, `change_quote`, starts by reading the body and checking the state:

```python
async def change_quote(request: Request, quote_id: str, replacing: bool):
    body, error = await read_body(request)
    if error is not None:
        return error
    request_id = body["RequestId"]
    quote = store.find(quote_id)
    if quote is None:
        return rejected(404, request_id, ["No quote has that Id."])
    if quote["Status"] == "Accepted":
        return rejected(409, request_id, ["The quote has been accepted, so its terms can't change."])
```

* `replacing` is `True` for PUT and `False` for PATCH.
* The `404` and `409` checks come before the terms are checked.

Next, the terms are checked:

```python
    errors = check_terms(body, required=replacing)
    if errors:
        return rejected(400, request_id, errors)
```

* With `required=True` (PUT), a missing term is an error. With `required=False` (PATCH), only the terms the caller sent are checked.

Then the values are picked and the rules are checked:

```python
    amount = body.get("Amount", quote["Amount"])
    annual_rate = body.get("AnnualRate", quote["AnnualRate"])
    term_months = body.get("TermMonths", quote["TermMonths"])
    errors = validate_terms(amount, annual_rate, term_months)
    if errors:
        return rejected(422, request_id, errors)
```

* `body.get("Amount", quote["Amount"])` uses the caller's value when it's there, and the stored value when it isn't. That's how PATCH keeps the rest of the quote.

Last, the payment is worked out and the quote is saved:

```python
    payment = float(monthly_payment(amount, annual_rate, term_months))
    updated = store.replace(quote_id, amount, annual_rate, term_months, payment)
    return JSONResponse(envelope(request_id, **updated))
```

The two routes only pick the flag:

```python
@app.put("/loan-quotes/{quote_id}")
async def replace_quote(quote_id: str, request: Request):
    return await change_quote(request, quote_id, replacing=True)
```

```python
@app.patch("/loan-quotes/{quote_id}")
async def change_quote_fields(quote_id: str, request: Request):
    return await change_quote(request, quote_id, replacing=False)
```

* `@app.put` and `@app.patch` connect each function to its HTTP method.

@javascript
The store gets a `replaceQuote` function. Like the others, it builds a new object and stores it.

```javascript
export function replaceQuote(quoteId, amount, annualRate, termMonths, payment) {
  const existing = quotes.get(quoteId);
  if (existing === undefined) return null;
  const updated = { ...existing, Amount: amount, AnnualRate: annualRate, TermMonths: termMonths, MonthlyPayment: payment };
  quotes.set(quoteId, updated);
  return updated;
}
```

* `{ ...existing, ... }` copies the old quote, and the keys after it replace the values that changed.

The shared function, `changeQuote`, starts with the body and the state checks:

```javascript
function changeQuote(req, res, quoteId, replacing) {
  const body = readBody(req, res);
  if (body === null) return;
  const requestId = body.RequestId;
  const quote = findQuote(quoteId);
  if (quote === null) return rejected(res, 404, requestId, ["No quote has that Id."]);
  if (quote.Status === "Accepted") {
    return rejected(res, 409, requestId, ["The quote has been accepted, so its terms can't change."]);
  }
```

* `replacing` is `true` for PUT and `false` for PATCH.

Next, the terms are checked and the values are picked:

```javascript
  const errors = checkTerms(body, replacing);
  if (errors.length > 0) return rejected(res, 400, requestId, errors);
  const amount = body.Amount ?? quote.Amount;
  const annualRate = body.AnnualRate ?? quote.AnnualRate;
  const termMonths = body.TermMonths ?? quote.TermMonths;
```

* `??` uses the value from the body when it's there, and the stored value when it isn't. That's how PATCH keeps the rest of the quote.

Then the rules are checked, and the quote is saved:

```javascript
  const rules = validateTerms(amount, annualRate, termMonths);
  if (rules.length > 0) return rejected(res, 422, requestId, rules);
  const payment = Number(monthlyPayment(amount, annualRate, termMonths).toString());
  const updated = replaceQuote(quoteId, amount, annualRate, termMonths, payment);
  res.json(answer(requestId, updated));
}
```

The two routes only pick the flag:

```javascript
app.put("/loan-quotes/:quoteId", (req, res) => changeQuote(req, res, req.params.quoteId, true));
app.patch("/loan-quotes/:quoteId", (req, res) => changeQuote(req, res, req.params.quoteId, false));
```

* `app.put` and `app.patch` connect each arrow function to its HTTP method.

@all
## Try it

The store starts with the quote `7c9e6679-7425-40de-944b-e07fc1f90ae7`. Restart the server first, so the quote is back at its starting terms. Then change only the rate with PATCH:

```pwsh
curl.exe -X PATCH http://localhost:5000/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7 -H "Content-Type: application/json" -d '{"RequestId":"123ABC","AnnualRate":0.05}'
```

```json
{"RequestId":"123ABC","Success":true,"Errors":[],"Id":"7c9e6679-7425-40de-944b-e07fc1f90ae7","Amount":10000,"AnnualRate":0.05,"TermMonths":12,"MonthlyPayment":856.07,"Status":"Open"}
```

Next, replace all three terms with PUT, and make the term 24 months:

```pwsh
curl.exe -X PUT http://localhost:5000/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7 -H "Content-Type: application/json" -d '{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":24}'
```

```json
{"RequestId":"123ABC","Success":true,"Errors":[],"Id":"7c9e6679-7425-40de-944b-e07fc1f90ae7","Amount":10000,"AnnualRate":0.06,"TermMonths":24,"MonthlyPayment":443.21,"Status":"Open"}
```

A PUT that leaves out a term is a shape problem:

```pwsh
curl.exe -i -X PUT http://localhost:5000/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7 -H "Content-Type: application/json" -d '{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06}'
```

```text
HTTP/1.1 400 Bad Request

{"RequestId":"123ABC","Success":false,"Errors":["TermMonths is required."]}
```

## Check it automatically

The check changes a quote in two ways. A PATCH that sends only the rate gives a payment of `856.07` and keeps the term at 12 months. A PUT that sends all three terms, with a 24-month term, gives `443.21`. The check passes when both answer `200 OK` with those values.

@csharp
Add this method inside the `QuoteTests` class in `ReferenceServer.Tests\QuoteTests.cs`, after the last test:

```csharp
    [Test]
    public async Task Patch_changes_only_the_rate_and_put_replaces_the_terms()
    {
        string id = await CreateQuote();
        var (patchStatus, _, patched) = await Send(HttpMethod.Patch, $"/loan-quotes/{id}", """{"RequestId":"123ABC","AnnualRate":0.05}""");
        Assert.That(patchStatus, Is.EqualTo(200));
        Assert.That(patched.GetProperty("MonthlyPayment").GetDecimal(), Is.EqualTo(856.07m));
        Assert.That(patched.GetProperty("TermMonths").GetInt32(), Is.EqualTo(12));
        var (putStatus, _, replaced) = await Send(HttpMethod.Put, $"/loan-quotes/{id}", """{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":24}""");
        Assert.That(putStatus, Is.EqualTo(200));
        Assert.That(replaced.GetProperty("MonthlyPayment").GetDecimal(), Is.EqualTo(443.21m));
    }
```

* `Send` takes the method as its first argument, so the same helper sends PATCH and PUT.

From the solution folder, in a second PowerShell 7 window, run:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 4`.

@python
Add this function to the end of `tests\test.py`:

```python
def test_patch_changes_only_the_rate_and_put_replaces_the_terms():
    quote_id = create_quote()
    status, _, answer = call("PATCH", f"/loan-quotes/{quote_id}", {"RequestId": "123ABC", "AnnualRate": 0.05})
    assert status == 200
    assert answer["MonthlyPayment"] == 856.07
    assert answer["TermMonths"] == 12
    status, _, answer = call("PUT", f"/loan-quotes/{quote_id}", {"RequestId": "123ABC", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 24})
    assert status == 200
    assert answer["MonthlyPayment"] == 443.21
```

* The PATCH sends only the rate, so the term and amount come from the stored quote. The `TermMonths` check proves it.
* The PUT sends all three terms, so the whole quote is replaced.

Run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `4 passed`.

@javascript
Add this test to the end of `tests/test.js`:

```javascript
test("patch changes only the rate and put replaces the terms", async () => {
  const quoteId = await createQuote();
  const patched = await call("PATCH", `/loan-quotes/${quoteId}`, { RequestId: "123ABC", AnnualRate: 0.05 });
  assert.equal(patched.status, 200);
  assert.equal(patched.answer.MonthlyPayment, 856.07);
  assert.equal(patched.answer.TermMonths, 12);
  const replaced = await call("PUT", `/loan-quotes/${quoteId}`, { RequestId: "123ABC", Amount: 10000, AnnualRate: 0.06, TermMonths: 24 });
  assert.equal(replaced.status, 200);
  assert.equal(replaced.answer.MonthlyPayment, 443.21);
});
```

Run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 4`.

~~~

---
