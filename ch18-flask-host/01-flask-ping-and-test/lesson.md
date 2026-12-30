# Ping and Test in Flask

Flask is a small Python framework for hosts. You add each route with a decorator above a function, and Flask sends each request to the right function. This step builds the smallest useful host: it answers the two routes you already know from Ping, Test, and HTTP.

The complete file for this step is in the Complete files lesson after this one.

## Install the packages

Install Flask, flask-smorest, marshmallow, and pytest. The description step uses the first two, and pytest runs the automatic checks. You only need to do this once:

```pwsh
python -m pip install flask==3.1.3 flask-smorest==0.47.0 marshmallow==4.3.1 pytest==9.2.0
```

## Start the app

```python
import json
from datetime import datetime, timezone

from flask import Flask, Response, request

app = Flask(__name__)
```

* `Flask(__name__)` creates the host. Every route you add below it belongs to this host.
* `request` gives a route access to the headers and the body of the request, for the call that is in progress.
* `Response` builds each answer, so you control the Content-Type.

## The helpers

Every route in this step uses the same helpers. They do the work the framework leaves to you.

```python
def is_json() -> bool:
    return request.headers.get("Content-Type", "").lower().startswith("application/json")


def json_response(body: dict, status: int = 200) -> Response:
    return Response(json.dumps(body), status=status, mimetype="application/json")


def rejected(status: int, request_id, errors: list) -> Response:
    body = {}
    if request_id is not None:
        body["RequestId"] = request_id
    body["Success"] = False
    body["Errors"] = errors
    return json_response(body, status)


def read_body():
    if not is_json():
        return None, rejected(415, None, ["The Content-Type must be application/json."])
    try:
        body = json.loads(request.get_data())
    except ValueError:
        return None, rejected(400, None, ["The body must be valid JSON."])
    if not isinstance(body, dict):
        return None, rejected(400, None, ["The body must be a JSON object."])
    return body, None


def test_answer(request_id) -> Response:
    if not (isinstance(request_id, str) and request_id.strip()):
        return rejected(400, None, ["RequestId is required."])
    return json_response({"RequestId": request_id, "Success": True, "Errors": []})
```

* `is_json` checks the Content-Type header. If the caller did not say it is sending JSON, the body is never read as JSON.
* `rejected` builds every error answer in the same shape. It leaves out `RequestId` when the caller did not send one.
* `read_body` checks the body in order. It refuses a wrong Content-Type with 415, broken JSON with 400, and a body that is not an object with 400. It returns a pair: the body, or the error answer.
* `test_answer` sends back the RequestId, or refuses one that is missing or blank.

## Ping

```python
@app.get("/ping")
def ping():
    stamp = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    return Response(f"{stamp} - Loan Calculator is online", mimetype="text/plain")
```

* `@app.get("/ping")` is the decorator. It tells Flask that this function answers GET requests to `/ping`.
* `datetime.now(timezone.utc)` gives the time in UTC, in the format the contract uses.
* `mimetype="text/plain"` sets the Content-Type of the answer.

## Test

```python
@app.post("/test")
def test():
    body, error = read_body()
    if error is not None:
        return error
    return test_answer(body.get("RequestId"))
```

* `@app.post` answers POST requests.
* `read_body` does the checks. If it returns an error, the route sends that error and stops.
* `body.get("RequestId")` reads the RequestId, or gives `None` when the body does not have one.

## Test by address

```python
@app.get("/test/<request_id>")
def test_by_url(request_id: str):
    return test_answer(request_id)
```

* `<request_id>` in the path is a placeholder. Flask passes whatever the caller sends there to the function as `request_id`.
* Both Test routes use the same `test_answer` function, so they always agree.

## Start the host

The last lines of the file start the server when you run the file as a program:

```python
if __name__ == "__main__":
    app.run(host="localhost", port=5000)
```

## Try it

You can start the host in either of two ways:

* Run `python -m ch15_reference_server.app` in a pwsh window in your project folder.
* Click the **Start server** button in the lesson runner.

When the host is running, open [http://localhost:5000/ping](http://localhost:5000/ping) in a browser. You should see a time stamp and the words "Loan Calculator is online."

## Check it automatically

You can run the tests in either of two ways, with the host running:

* Run `python -m pytest tests/test.py` in a second pwsh window in your project folder.
* Click the **Test** button in the lesson runner.

The tests should all pass. If one fails, read its message first. It names the request that went wrong and what the host sent back.
