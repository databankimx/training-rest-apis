# Complete Files for Ping and Test in Flask

Copy the files below into your project. They are complete, so each one replaces the copy you have from an earlier step.

### `ch15_reference_server/app.py`

```python
"""The Flask host for the loan calculator. This step adds Ping and Test only.

Start it from your project folder with `python -m ch15_reference_server.app`.
It listens on http://localhost:5000.
"""
import json
from datetime import datetime, timezone

from flask import Flask, Response, request

app = Flask(__name__)


def is_json() -> bool:
    return request.headers.get("Content-Type", "").lower().startswith("application/json")


def rejected(status: int, request_id, errors: list) -> Response:
    body = {}
    if request_id is not None:
        body["RequestId"] = request_id
    body["Success"] = False
    body["Errors"] = errors
    return Response(json.dumps(body), status=status, mimetype="application/json")


@app.get("/")
def index():
    return Response("Loan Calculator reference server. Try GET /ping.", mimetype="text/plain")


@app.get("/ping")
def ping():
    stamp = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    return Response(f"{stamp} - Loan Calculator is online", mimetype="text/plain")


# The one answer both Test endpoints give: the same RequestId, back as a successful response.
def echo_answer(request_id):
    if not (isinstance(request_id, str) and request_id.strip()):
        return rejected(400, None, ["RequestId is required."])
    return Response(json.dumps({"RequestId": request_id, "Success": True, "Errors": []}), mimetype="application/json")


# The body is read by hand, so a body that isn't JSON gets the contract's 415 and 400 answers.
@app.post("/test")
def test():
    if not is_json():
        return rejected(415, None, ["The Content-Type must be application/json."])
    try:
        body = json.loads(request.get_data())
    except ValueError:
        return rejected(400, None, ["The body must be valid JSON."])
    if not isinstance(body, dict):
        return rejected(400, None, ["The body must be a JSON object."])
    return echo_answer(body.get("RequestId"))


@app.get("/test/<request_id>")
def test_by_url(request_id: str):
    return echo_answer(request_id)


if __name__ == "__main__":
    app.run(host="localhost", port=5000)
```

### `ch15_reference_server/__init__.py`

This file is empty.
