# Ping and Test in FastAPI

FastAPI is a Python host. You declare a route with a decorator above a function, and FastAPI sends each request to the right function. This step starts the host with Ping and Test, the same two routes you built in Express.

The complete files for this step are in the Complete files lesson after this one.

## The app

```python
app = FastAPI(title="Loan Calculator", version="1.0", description="Quotes for loans. Each quote has an Id, and you use that Id in its address.", redirect_slashes=False)
```

* `FastAPI(...)` creates the host. The title, version and description show at the top of the Swagger page in a later step.
* `redirect_slashes=False` stops FastAPI from sending `/test/` on to `/test`. A missing address then gets a plain 404.

## Ping

```python
@app.get("/ping")
def ping():
    stamp = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    return PlainTextResponse(f"{stamp} - Loan Calculator is online")
```

* `@app.get("/ping")` answers GET requests to `/ping`. The decorator is the line that ties the path to the function.
* `datetime.now(timezone.utc)` gives the time in UTC. The format string writes it the same way the other hosts do.
* `PlainTextResponse` sends the text as text/plain.

## Test

```python
@app.post("/test")
async def test(request: Request):
    if not is_json(request):
        return rejected(415, None, ["The Content-Type must be application/json."])
    # ...the JSON parse and the RequestId check follow.
```

* The function takes the `Request`, so it can read the headers and the raw body itself.
* The Content-Type check gives 415 for a body that isn't JSON. FastAPI would normally answer 422 for a problem in a body, so reading the body by hand keeps the contract's answers.
* `async` lets the function wait for the body to arrive.

## Test by URL

```python
@app.get("/test/{request_id}")
def test_by_url(request_id: str):
    return echo_answer(request_id)
```

* `{request_id}` in the path is a placeholder. FastAPI gives its value to the function as `request_id`.
* The type hint `str` tells FastAPI the value is text.

## Check it

Send GET `/ping`. You should see a time stamp and the words "Loan Calculator is online."

Then send POST `/test` with this body:

```json
{ "RequestId": "step-1" }
```

The answer should echo `step-1` with `Success` set to true.
