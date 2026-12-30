# Complete Files for Ping and Test in FastAPI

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
"""The reference server for the loan calculator in Python. It grows one chapter at a time."""
```

### `ch15_reference_server\app.py`

```python
"""The FastAPI host for the loan calculator, in Python. This step adds Ping and Test.

Start it from your project folder with `python -m ch15_reference_server.app`.
It listens on http://localhost:5000.
"""
import json
from datetime import datetime, timezone

import uvicorn
from fastapi import FastAPI, Request
from fastapi.responses import JSONResponse, PlainTextResponse

app = FastAPI()


def is_json(request: Request) -> bool:
    return request.headers.get("content-type", "").lower().startswith("application/json")


def rejected(status: int, request_id, errors: list) -> JSONResponse:
    body = {}
    if request_id is not None:
        body["RequestId"] = request_id
    body["Success"] = False
    body["Errors"] = errors
    return JSONResponse(body, status_code=status)


async def read_body(request: Request):
    """Reads a JSON object. Returns (body, None), or (None, the error answer)."""
    if not is_json(request):
        return None, rejected(415, None, ["The Content-Type must be application/json."])
    try:
        body = json.loads(await request.body())
    except ValueError:
        return None, rejected(400, None, ["The body must be valid JSON."])
    if not isinstance(body, dict):
        return None, rejected(400, None, ["The body must be a JSON object."])
    return body, None


def test_answer(request_id) -> JSONResponse:
    """The one answer both Test routes give: the same RequestId, back as a successful answer."""
    if not (isinstance(request_id, str) and request_id.strip()):
        return rejected(400, None, ["RequestId is required."])
    return JSONResponse({"RequestId": request_id, "Success": True, "Errors": []})


@app.get("/")
def index():
    return PlainTextResponse("Loan Calculator reference server. Try GET /ping.")


@app.get("/ping")
def ping():
    stamp = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    return PlainTextResponse(f"{stamp} - Loan Calculator is online")


@app.post("/test")
async def test(request: Request):
    body, error = await read_body(request)
    if error is not None:
        return error
    return test_answer(body.get("RequestId"))


@app.get("/test/{request_id}")
def test_by_url(request_id: str):
    return test_answer(request_id)


if __name__ == "__main__":
    uvicorn.run(app, host="localhost", port=5000)
```

~~~
