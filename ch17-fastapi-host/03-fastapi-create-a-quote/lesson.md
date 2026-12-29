# Create a Quote in FastAPI

This step adds the create route. A caller sends the loan terms in a JSON body, and the host creates a quote and answers 201 Created. The answer tells the caller where the new quote lives. Bad bodies get their own answers in the next step.

The complete files for this step are in the Complete files lesson after this one.

## The route

```python
@app.post("/loan-quotes")
async def create_quote(request: Request):
    # ...the body is read and the quote is made here.
```

* `@app.post` answers POST requests to `/loan-quotes`. A POST carries a body, so the function takes the `Request` and reads it.
* `async` lets the function wait for the body to arrive.

## Create and answer

```python
body = json.loads(await request.body())
request_id = body["RequestId"]
payment = float(monthly_payment(body["Amount"], body["AnnualRate"], body["TermMonths"]))
quote = store.add(body["Amount"], body["AnnualRate"], body["TermMonths"], payment)
headers = {"Location": f"/loan-quotes/{quote['Id']}"}
return JSONResponse(answer(request_id, with_total(quote)), status_code=201, headers=headers)
```

* `json.loads` turns the body text into a dictionary, so the terms can be read by name.
* `monthly_payment` works out the payment. It returns a `Decimal`, and `float` turns it into a number the store and the answer can use.
* `store.add` stores the quote with a new Id.
* `status_code=201` means a new resource was created. The `Location` header gives the address of the new quote.

## Check it

Send POST `/loan-quotes` with the body in the request. You should get 201, a `Location` header and a `MonthlyPayment` of 860.66.
