# The Calculation as an Action

~~~paths
@all
A loan calculation takes terms in and gives a payment back. It doesn't create anything, and the server keeps nothing afterward. That makes it an action. An action names the work in its address, so the route is `POST /calculate-payment`, not a path under `/loan-quotes`. The verb is POST because the caller sends a body with the terms, and the server works on it.

The answer is `200 OK` with the monthly payment. Nothing is stored, so there's no `Location` header and no `Id` in the answer.

The server for this chapter is the one you built in the lesson Accept a Quote, so the calculation route is already there. This lesson looks at how that route behaves. It checks the two things that make the route an action: the answer has no address for a new thing, and the quotes the server holds don't change.

The complete files for this lesson are in the Complete files lesson after this one. The snippets below show the parts that matter.

@csharp
The route lives in `CalculatorController`. Its attribute gives the address:

```csharp
    [HttpPost("calculate-payment")]
    public async Task<IActionResult> CalculatePayment()
```

* The attribute puts the action in the address. There's no Id in it, because no quote is involved.
* The method reads and checks the body, then does the work and returns. It never calls `QuoteStore`, because there's nothing to store.

The last lines turn the calculation into the answer:

```csharp
        decimal payment = Payment.MonthlyPaymentFor(loan.Amount, loan.AnnualRate, loan.TermMonths);
        return Ok(new PaymentResponse { RequestId = requestId, MonthlyPayment = payment });
```

* `Payment.MonthlyPaymentFor` is the shared function that the quote routes use too.
* `Ok` answers `200 OK`. It doesn't set a `Location` header, because nothing new was created.

@python
The route is in `app.py`, with its decorator:

```python
@app.post("/calculate-payment")
async def calculate_payment(request: Request):
```

* The decorator puts the action in the address.
* The function reads and checks the body, then does the work and returns. It never touches `store`, because there's nothing to store.

The last lines turn the calculation into the answer:

```python
    payment = monthly_payment(body["Amount"], body["AnnualRate"], body["TermMonths"])
    return JSONResponse({**envelope(request_id), "MonthlyPayment": float(payment)})
```

* `monthly_payment` is the shared function that the quote routes use too.
* `JSONResponse` sends `200 OK` by default, with no `Location` header.

@javascript
The route is in `server.js`:

```javascript
app.post("/calculate-payment", (req, res) => {
```

* The path puts the action in the address, with no Id.
* The handler checks the body, then does the work and answers. It never calls the store, because there's nothing to store.

The last lines turn the calculation into the answer:

```javascript
  const payment = monthlyPayment(body.Amount, body.AnnualRate, body.TermMonths);
```

* `monthlyPayment` is the shared function that the quote routes use too.
* The response carries the payment, and nothing is stored.

@all
## Try it

Send the calculation with a `RequestId` in the body:

```pwsh
curl.exe -i -X POST http://localhost:5000/calculate-payment -H "Content-Type: application/json" -d '{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":12}'
```

The first line is `HTTP/1.1 200 OK`, and there's no `Location` header. The body has `"MonthlyPayment": 860.66` and `"RequestId": "123ABC"`.

Now list the quotes the server holds:

```pwsh
curl.exe -i http://localhost:5000/loan-quotes
```

The `Quotes` list is the same as it was before the calculation. When the server has just started, that's the seed quote alone.

## Check it automatically

The check file has three tests.

* The first checks that the calculation answers `200 OK` with the payment and the `RequestId` from the body.
* The second checks that the answer has no `Location` header.
* The third checks that the calculation leaves the list of quotes unchanged.

@csharp
Run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 3`.

@python
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `3 passed`.

@javascript
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 3`.

~~~

---
