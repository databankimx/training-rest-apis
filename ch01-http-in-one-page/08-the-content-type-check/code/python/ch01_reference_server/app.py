"""The reference server for the loan calculator in Python, built on FastAPI.

Start it from your project folder with `python -m ch01_reference_server.app`.
"""
import json
from datetime import datetime, timezone

import uvicorn
from fastapi import FastAPI, Request
from fastapi.responses import JSONResponse, PlainTextResponse

app = FastAPI(title="Loan Calculator", version="1.0")


@app.get("/")
def index():
    return PlainTextResponse("Loan Calculator reference server. Try GET /ping.")


@app.get("/ping")
def ping():
    stamp = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    return PlainTextResponse(f"{stamp} - Loan Calculator is online")


# POST /test checks the header, then the body, then RequestId before it uses them.
@app.post("/test")
async def test(request: Request):
    if request.headers.get("content-type", "").split(";")[0].strip().lower() != "application/json":
        return JSONResponse({"Success": False, "Errors": ["The Content-Type must be application/json."]}, status_code=415)
    try:
        body = json.loads(await request.body())
    except ValueError:
        return JSONResponse({"Success": False, "Errors": ["The body must be valid JSON."]}, status_code=400)
    if not isinstance(body, dict):
        return JSONResponse({"Success": False, "Errors": ["The body must be a JSON object."]}, status_code=400)
    request_id = body.get("RequestId")
    if not isinstance(request_id, str) or not request_id.strip():
        return JSONResponse({"Success": False, "Errors": ["RequestId is required."]}, status_code=400)
    return JSONResponse({"RequestId": request_id, "Success": True, "Errors": []})


if __name__ == "__main__":
    uvicorn.run(app, host="localhost", port=5000)
