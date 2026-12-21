# Read One Quote in Flask

This step adds the route that reads one quote. The quote's Id is in the address, and the route looks it up in the store.

The complete files for this step are in the Complete files lesson after this one.

## The helpers

```python
def json_response(body: dict, status: int = 200) -> Response:
    return Response(json.dumps(body), status=status, mimetype="application/json")
```

* Every JSON answer goes through `json_response`. It sets the status and the Content-Type in one place.
* `answer` puts the envelope around the data. `with_total` adds `TotalPaid` to a quote, the same as the other hosts.

## The route

```python
@app.get("/loan-quotes/<quote_id>")
def get_quote(quote_id: str):
    quote = store.find(quote_id)
    if quote is None:
        return rejected(404, None, ["No quote has that Id."])
    return json_response(answer(None, with_total(quote)))
```

* `<quote_id>` takes the Id from the address and passes it to the function.
* `store.find` returns the quote, or `None` when no quote has that Id.
* The 404 answer uses the same `rejected` helper as the other errors, so its shape matches.

## The store

The `store.py` file is the same one the FastAPI host uses. It doesn't depend on the framework, so the quotes look the same in both hosts.

## Check it

Send GET `/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7`. You should get the seed quote with `TotalPaid` of 10327.92.

Send the same request with an Id that doesn't exist, such as `00000000-0000-4000-8000-0000000000ff`. You should get 404 with the message "No quote has that Id."
