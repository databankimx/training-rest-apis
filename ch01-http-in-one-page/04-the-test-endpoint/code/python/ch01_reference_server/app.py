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


# POST /test reads the body and echoes the RequestId back. This version trusts the body completely.
@app.post("/test")
async def test(request: Request):
    body = json.loads(await request.body())
    return JSONResponse({"RequestId": body["RequestId"], "Success": True, "Errors": []})


if __name__ == "__main__":
    uvicorn.run(app, host="localhost", port=5000)
