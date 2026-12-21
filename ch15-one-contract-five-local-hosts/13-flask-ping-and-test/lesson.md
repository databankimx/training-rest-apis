# Ping and Test in Flask

Flask is a Python host, like FastAPI, but it's older and smaller. You still declare a route with a decorator above a function. This step starts the host with Ping and Test, the same two routes you built in the other hosts.

The complete files for this step are in the Complete files lesson after this one.

## The app

```python
app = Flask(__name__)
```

* `Flask(__name__)` creates the host. Flask uses the module name to find the files it needs later.
* Nothing else is set here. Flask doesn't add a `/docs` page on its own, and you'll add the description in a later step.

## Ping

```python
@app.get("/ping")
def ping():
    stamp = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    return Response(f"{stamp} - Loan Calculator is online", mimetype="text/plain")
```

* `@app.get("/ping")` answers GET requests to `/ping`.
* Flask calls the function with no arguments when the route has none to pass.
* `Response` sends the text. `mimetype` sets the Content-Type to text/plain.

## Test

```python
@app.post("/test")
def test():
    if not is_json():
        return rejected(415, None, ["The Content-Type must be application/json."])
    # ...the JSON parse and the RequestId check follow.
```

* Flask has a `request` object that always holds the request being answered. You import it and read it inside the function.
* `request.get_data()` gives the raw body as bytes. You read the body yourself, so the 415 and 400 answers come from your code.
* `json.dumps` writes the answer as text. Flask's own JSON helper would also work, but writing it yourself keeps the key order the same as the other hosts.

## Test by URL

```python
@app.get("/test/<request_id>")
def test_by_url(request_id: str):
    return echo_answer(request_id)
```

* `<request_id>` in the path is a placeholder. Flask passes its value to the function as `request_id`.

## Trailing slashes

Send GET `/test/step-1/`, with a slash at the end. Flask answers 404, because the route has no slash at the end. You don't need a setting to get that answer, which is different from FastAPI, where you turn redirects off.

## Check it

Send GET `/ping`. You should see a time stamp and the words "Loan Calculator is online."

Then send POST `/test` with this body:

```json
{ "RequestId": "step-1" }
```

The answer should echo `step-1` with `Success` set to true.
