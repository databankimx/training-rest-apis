# Complete Files for Ping and Test in Flask

~~~paths
@all
Copy the files below into your project. Each file is complete, so it replaces the copy you have from an earlier lesson.
### `tests\test.py`

```python
"""Automatic checks for this step. The server must already be running; BASE_URL sets its address."""
import json
import os
import urllib.error
import urllib.request

BASE = os.environ.get("BASE_URL", "http://localhost:5000")

# The seed quote the store holds when the server starts.
SEED_ID = "7c9e6679-7425-40de-944b-e07fc1f90ae7"


def send(method, path, body=None, content_type="application/json"):
    """Send one request. Returns (status, content type, text, headers)."""
    data = None
    headers = {}
    if body is not None:
        data = body.encode("utf-8") if isinstance(body, str) else json.dumps(body).encode("utf-8")
        headers["Content-Type"] = content_type
    request = urllib.request.Request(f"{BASE}{path}", data=data, method=method, headers=headers)
    try:
        with urllib.request.urlopen(request, timeout=5) as response:
            return response.status, response.headers.get("Content-Type", ""), response.read().decode("utf-8"), response.headers
    except urllib.error.HTTPError as error:
        return error.code, error.headers.get("Content-Type", ""), error.read().decode("utf-8"), error.headers


def as_json(text):
    return json.loads(text)


def test_ping_answers_with_plain_text_and_the_online_message():
    status, kind, text, _ = send("GET", "/ping")
    assert status == 200
    assert "text/plain" in kind
    assert text.endswith(" - Loan Calculator is online")


def test_post_test_sends_the_request_id_back():
    status, _, text, _ = send("POST", "/test", {"RequestId": "123ABC"})
    assert status == 200
    assert as_json(text) == {"RequestId": "123ABC", "Success": True, "Errors": []}


def test_post_test_refuses_a_body_that_is_not_json_with_415():
    status, _, text, _ = send("POST", "/test", "RequestId=123", content_type="text/plain")
    assert status == 415
    assert as_json(text)["Success"] is False


def test_post_test_refuses_a_missing_request_id_with_400():
    status, _, text, _ = send("POST", "/test", {})
    assert status == 400
    assert as_json(text)["Errors"] == ["RequestId is required."]


def test_get_test_by_url_sends_the_request_id_back():
    status, _, text, _ = send("GET", "/test/xyz789")
    assert status == 200
    assert as_json(text) == {"RequestId": "xyz789", "Success": True, "Errors": []}
```

### `ch15_reference_server\__init__.py`

```python

```

### `ch15_reference_server\app.py`

```python
"""The Flask host for the loan calculator, in Python. This step adds Ping and Test.

Start it from your project folder with `python -m ch15_reference_server.app`.
It listens on http://localhost:5000.
"""
import json
from datetime import datetime, timezone

from flask import Flask, Response, request

app = Flask(__name__)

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
    """Reads a JSON object. Returns (body, None), or (None, the error answer)."""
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
    """The one answer both Test routes give: the same RequestId, back as a successful response."""
    if not (isinstance(request_id, str) and request_id.strip()):
        return rejected(400, None, ["RequestId is required."])
    return json_response({"RequestId": request_id, "Success": True, "Errors": []})


@app.get("/")
def index():
    return Response("Loan Calculator reference server. Try GET /ping.", mimetype="text/plain")


@app.get("/ping")
def ping():
    stamp = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    return Response(f"{stamp} - Loan Calculator is online", mimetype="text/plain")


@app.post("/test")
def test():
    body, error = read_body()
    if error is not None:
        return error
    return test_answer(body.get("RequestId"))


@app.get("/test/<request_id>")
def test_by_url(request_id: str):
    return test_answer(request_id)


if __name__ == "__main__":
    app.run(host="localhost", port=5000)
```

~~~
