# Read One Quote in FastAPI

This step adds the route that reads one quote. A caller puts the quote's Id in the address, and the host answers with that quote. If no quote has that Id, the host answers 404 Not Found.

The quotes live in `store.py`. It's the store from Chapter 14, copied unchanged, and it starts with 25 quotes. The lessons use the seed quote, with the Id `7c9e6679-7425-40de-944b-e07fc1f90ae7`.

The complete files for this step are in the Complete files lesson after this one.

## Import the store

```python
from ch15_reference_server import store
```

* `store` is the module in `store.py`. Each function is called through it, such as `store.find`.

## Two helpers

```python
def with_total(quote: dict) -> dict:
    return {**quote, "TotalPaid": round(quote["MonthlyPayment"] * quote["TermMonths"], 2)}

def answer(request_id, data: dict) -> dict:
    return {"RequestId": request_id, "Success": True, "Errors": [], **data}
```

* `with_total` adds `TotalPaid`, the monthly payment times the number of months, rounded to the cent. Every answer about a quote has it from now on.
* `answer` builds the envelope. `RequestId`, `Success` and `Errors` come first, then the quote's own fields.
* The `**` unpacks a dictionary's keys into a new one. The quote in the store doesn't change.

## The read-one route

```python
@app.get("/loan-quotes/{quote_id}")
def read_quote(quote_id: str):
    quote = store.find(quote_id)
    if quote is None:
        return rejected(404, None, ["No quote has that Id."])
    return JSONResponse(answer(None, with_total(quote)))
```

* `{quote_id}` in the path is the placeholder for the Id. FastAPI gives its value to the function, and the type hint `str` says the value is text.
* `store.find` returns the quote, or `None` when no quote has that Id.
* A quote that isn't there gets 404, with the same envelope as every other error.
* A GET has no body, so the answer's `RequestId` is `None`, which becomes `null` in the JSON.

## Check it

Send GET `/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7`. You should see `Amount` 10000, `MonthlyPayment` 860.66, `TotalPaid` 10327.92 and `Status` Open.

Then send GET `/loan-quotes/00000000-0000-4000-8000-000000000099`. No quote has that Id, so you should get 404 with the message "No quote has that Id."
