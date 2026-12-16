# The Calculation as an Action

~~~paths
@all
A loan calculation takes terms in and gives a payment back. It doesn't create anything, and the server doesn't need to remember the answer. That makes it an action. An action names the work in its address, so the route is `POST /calculate-payment`, not `/loan-quotes`. The verb is POST because the caller sends a body with the terms, and the server works on it.

The answer is `200 OK` with the monthly payment in it. Nothing is stored, so there's no Location header and no Id.

The complete files for this step are in the Complete files lesson after this one. The snippets below show the parts that matter.

@csharp
The route lives in `CalculatorController`. Its attribute gives the address:

```csharp
    [HttpPost("calculate-payment")]
    public async Task<IActionResult> CalculatePayment()
```

* The attribute names the action in the address, with no Id in it.
* The method does the work and returns. It doesn't call the store, because there's nothing to store.

The last lines turn the calculation into the answer:

```csharp
        decimal payment = Payment.MonthlyPaymentFor(loan.Amount, loan.AnnualRate, loan.TermMonths);
        return Ok(new PaymentResponse { RequestId = requestId, MonthlyPayment = payment });
```

* `Payment.MonthlyPaymentFor` is the shared library function, the same one the quotes use.
* The response is `200 OK`, with the payment and no Location header.

@python
The route is in `app.py`, with its decorator:

```python
@app.post("/calculate-payment")
async def calculate_payment(request: Request):
    ...
```

* The decorator names the action in the address.
* The body is read and checked in the same order as the quote routes.

The last lines do the work and answer:

```python
    payment = monthly_payment(body["Amount"], body["AnnualRate"], body["TermMonths"])
    return JSONResponse({"RequestId": request_id, "Success": True, "Errors": [], "MonthlyPayment": float(payment)})
```

* `monthly_payment` is the shared library function.
* The response has no Location header, because nothing new was created.

@javascript
The route is in `server.js`:

```javascript
app.post("/calculate-payment", (req, res) => {
  ...
});
```

* The path names the action, with no Id.
* The body is checked before the calculation runs, and any problem returns a `400`.

The last lines do the work and answer:

```javascript
  const payment = monthlyPayment(body.Amount, body.AnnualRate, body.TermMonths);
```

* `monthlyPayment` is the shared library function.
* The response carries the payment and nothing is stored.

Try it. The Send button sends the request to the server you started. You should see `"MonthlyPayment": 860.66`.

Next, check the action does what the lesson says: it answers, and it stores nothing.
~~~
