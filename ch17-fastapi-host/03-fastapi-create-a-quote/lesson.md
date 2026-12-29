# Create a Quote in FastAPI

This step adds the route that creates a quote. A caller sends the loan terms in a JSON body, and the host calculates the payment, stores the quote, and answers 201 Created. The answer includes a `Location` header that gives the address of the new quote.

This step trusts the body once it is a JSON object. A body with wrong or missing terms is not yet refused with a clear answer. That comes in the next step, so you can see the happy path before the checks are added.

The complete files for this step are in the Complete files lesson after this one. The loan library is the one you copied in Copy the Shared Library, so the imports point at a folder called `loancalculator` next to `app.py`.

## Import the calculator

```python
from loancalculator.payment import monthly_payment
```

* `monthly_payment` works out the payment for a loan. It returns a `Decimal`, a number type that avoids rounding errors.
* `float(payment)` turns it into a normal number, so the answer holds `860.66` and not a long decimal.

## The create route

```python
@app.post("/loan-quotes")
async def create_quote(request: Request):
    body, error = await read_body(request)
    if error is not None:
        return error
    request_id = body.get("RequestId")
    payment = monthly_payment(body["Amount"], body["AnnualRate"], body["TermMonths"])
    quote = store.add(body["Amount"], body["AnnualRate"], body["TermMonths"], float(payment))
    headers = {"Location": f"/loan-quotes/{quote['Id']}"}
    return JSONResponse(envelope(request_id, **view(quote)), status_code=201, headers=headers)
```

* `read_body` reads the JSON body, the same helper from the first step.
* `store.add` saves the quote. The store fills in the Id and sets the status to Open.
* `status_code=201` answers 201 Created. `headers` adds the address of the new quote as the `Location` header.
* `envelope` and `view` build the same answer the read-one route uses, so the caller sees one shape everywhere.

## Why the Location header matters

A caller that creates a quote needs to know where to find it. The `Location` header gives that address, so the caller does not have to build it. It is part of the contract, so every host sends it.

## Try it

You can start the host in either of two ways:

* Run `python -m ch15_reference_server.app` in a pwsh window in your project folder.
* Click the **Start server** button in the lesson runner.

With the host running, send a POST to `/loan-quotes` with this body. The PowerShell command below does that, and prints the Location header:

```pwsh
$response = Invoke-WebRequest -Method Post -Uri http://localhost:5000/loan-quotes -ContentType "application/json" -Body '{"RequestId":"step-3","Amount":10000,"AnnualRate":0.06,"TermMonths":12}'
$response.StatusCode
$response.Headers['Location']
```

The status should be 201, the Location should start with `/loan-quotes/`, and the body should have `MonthlyPayment` 860.66.

## Check it automatically

You can run the tests in either of two ways, with the host running:

* Run `python -m pytest tests/test.py` in a second pwsh window in your project folder.
* Click the **Test** button in the lesson runner.
