# Create a Quote in Flask

This step adds the route that creates a quote. It reads the terms from the body, works out the monthly payment, stores the quote, and answers 201 with the address of the new quote in the `Location` header.

The complete files for this step are in the Complete files lesson after this one.

## The route

```python
@app.post("/loan-quotes")
def create_quote():
    body = json.loads(request.get_data())
    payment = float(monthly_payment(body["Amount"], body["AnnualRate"], body["TermMonths"]))
    quote = store.add(body["Amount"], body["AnnualRate"], body["TermMonths"], payment)
    headers = {"Location": f"/loan-quotes/{quote['Id']}"}
    return json_response(answer(body["RequestId"], with_total(quote)), 201, headers)
```

* `json.loads(request.get_data())` reads the body. This step trusts the body is correct. The next step checks it.
* `monthly_payment` comes from the shared library, so the payment matches the other hosts.
* `float(...)` turns the payment into a plain number before it's stored, the same as the other hosts.
* `store.add` saves the quote and gives it a new Id.
* `json_response(..., 201, headers)` sends the answer with a 201 status and the Location header.

## The Location header

The `Location` header tells the caller where the new quote lives. The caller can then read it with GET, the same way it read the seed quote in the last step.

## Check it

Send POST `/loan-quotes` with this body:

```json
{ "RequestId": "lesson-create", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12 }
```

You should get 201. The answer holds the new quote with a `MonthlyPayment` of 860.66, and the response has a `Location` header that starts with `/loan-quotes/`.
