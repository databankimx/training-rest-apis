# Read One Quote in FastAPI

This step adds the route that reads one quote. A caller puts the quote's Id in the address, and the host answers with that quote. If no quote has that Id, the host answers 404 Not Found.

The quotes come from `store.py` and `seed-quotes.json`. Both files are the ones you used in Describing the API, so the host starts with the same quotes the documentation described. The seed quote has the Id `7c9e6679-7425-40de-944b-e07fc1f90ae7`, and the lessons use it throughout.

The complete files for this step are in the Complete files lesson after this one.

## Import the store

```python
from ch15_reference_server import store
```

* `store` is the module in the same folder as `app.py`.
* `store.find` looks up one quote by its Id. It returns `None` when no quote has that Id.
* The store keeps the quotes in memory, so a restart puts the seed quotes back.

## Build the answer

```python
def envelope(request_id, **data) -> dict:
    answer = {} if request_id is None else {"RequestId": request_id}
    answer.update({"Success": True, "Errors": [], **data})
    return answer


def view(quote: dict) -> dict:
    shown = dict(quote)
    shown["TotalPaid"] = round(float(quote["MonthlyPayment"]) * quote["TermMonths"], 2)
    return shown
```

* `envelope` builds every successful answer. It puts `RequestId` first (when there is one), then `Success` and `Errors`, then the data.
* `**data` collects the quote's fields as keyword arguments, so `envelope(request_id, **view(quote))` adds them to the answer.
* `view` copies the quote and adds `TotalPaid`, the monthly payment times the number of months, rounded to the cent. The quote in the store is never changed.

## Read a RequestId from the address

```python
def read_query_request_id(request: Request, errors: list) -> str | None:
    if "RequestId" not in request.query_params:
        return None
    value = request.query_params["RequestId"]
    if value.strip():
        return value
    errors.append("RequestId must be text that isn't blank.")
    return None
```

* A GET request has no body, so the caller may send a RequestId in the query string, for example `?RequestId=abc`.
* The RequestId is optional. If it is missing, the answer simply leaves it out.
* A blank RequestId is refused, the same way the body check refuses one.

## The read-one route

```python
@app.get("/loan-quotes/{quote_id}")
def get_quote(quote_id: str, request: Request):
    errors = []
    request_id = read_query_request_id(request, errors)
    if errors:
        return rejected(400, None, errors)
    quote = store.find(quote_id)
    if quote is None:
        return rejected(404, request_id, [f"No quote has the Id {quote_id}."])
    return JSONResponse(envelope(request_id, **view(quote)))
```

* `{quote_id}` is the placeholder for the Id in the address. FastAPI gives it to the function as `quote_id`.
* The route checks the query RequestId first. If that is wrong, it answers 400 before it looks for the quote.
* A quote that is not there gets 404, with the same error shape as every other error.

## Try it

You can start the host in either of two ways:

* Run `python -m ch15_reference_server.app` in a pwsh window in your project folder.
* Click the **Start server** button in the lesson runner.

Then open [http://localhost:5000/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7](http://localhost:5000/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7) in a browser. You should see `Amount` 10000, `MonthlyPayment` 860.66, `TotalPaid` 10327.92, and `Status` Open.

Then open the same address with a different Id at the end. You should get 404 with the message "No quote has the Id" followed by that Id.

## Check it automatically

You can run the tests in either of two ways, with the host running:

* Run `python -m pytest tests/test.py` in a second pwsh window in your project folder.
* Click the **Test** button in the lesson runner.
