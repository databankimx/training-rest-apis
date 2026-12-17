# Complete Files for Ping and Test in FastAPI

Copy the files below into your project. They are complete, so each one replaces the copy you have from an earlier step.

### `ch15_reference_server/app.py`

```python
"""The FastAPI host for the loan calculator. This step adds Ping and Test only.

Start it from your project folder with `python -m ch15_reference_server.app`.
It listens on http://localhost:5000.
"""
import json
from datetime import datetime, timezone

import uvicorn
from fastapi import FastAPI, Request
from fastapi.responses import JSONResponse, PlainTextResponse

# The title, version and description become the top of the page at /docs. redirect_slashes stays off, so /test/ is not sent on to /test.
app = FastAPI(title="Loan Calculator", version="1.0", description="Quotes for loans. Each quote has an Id, and you use that Id in its address.", redirect_slashes=False)


def is_json(request: Request) -> bool:
    return request.headers.get("content-type", "").lower().startswith("application/json")


def rejected(status: int, request_id, errors: list) -> JSONResponse:
    body = {}
    if request_id is not None:
        body["RequestId"] = request_id
    body["Success"] = False
    body["Errors"] = errors
    return JSONResponse(body, status_code=status)


@app.get("/")
def index():
    return PlainTextResponse("Loan Calculator reference server. Try GET /ping.")


@app.get("/ping")
def ping():
    stamp = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    return PlainTextResponse(f"{stamp} - Loan Calculator is online")


# The one answer both Test endpoints give: the same RequestId, back as a successful response.
def echo_answer(request_id):
    if not (isinstance(request_id, str) and request_id.strip()):
        return rejected(400, None, ["RequestId is required."])
    return JSONResponse({"RequestId": request_id, "Success": True, "Errors": []})


# The body is read by hand, so a body that isn't JSON gets the contract's 415 and 400 answers, not FastAPI's own 422.
@app.post("/test")
async def test(request: Request):
    if not is_json(request):
        return rejected(415, None, ["The Content-Type must be application/json."])
    try:
        body = json.loads(await request.body())
    except ValueError:
        return rejected(400, None, ["The body must be valid JSON."])
    if not isinstance(body, dict):
        return rejected(400, None, ["The body must be a JSON object."])
    return echo_answer(body.get("RequestId"))


@app.get("/test/{request_id}")
def test_by_url(request_id: str):
    return echo_answer(request_id)


if __name__ == "__main__":
    uvicorn.run(app, host="localhost", port=5000)
```

### `ch15_reference_server/__init__.py`

This file is empty. Its only job is to mark the folder as a Python package.
