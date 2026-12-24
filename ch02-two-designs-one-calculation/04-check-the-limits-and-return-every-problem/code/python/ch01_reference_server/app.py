"""The reference server for the loan calculator in Python, built on FastAPI.

Start it from your project folder with `python -m ch01_reference_server.app`.
"""
import json
from datetime import datetime, timezone

import uvicorn
from fastapi import FastAPI, Request
from fastapi.responses import JSONResponse, PlainTextResponse
from loancalculator.payment import monthly_payment
from loancalculator.validation import validate_terms

app = FastAPI(title="Loan Calculator", version="1.0")


# Every error answer goes through this helper, so every error has the same shape.
def rejected(status, request_id, errors):
    body = {}
    if request_id is not None:
        body["RequestId"] = request_id
    body["Success"] = False
    body["Errors"] = errors
    return JSONResponse(body, status_code=status)


# The one rule for RequestId: it must be text, and it can't be blank. The body and the URL both use it.
def valid_request_id(value):
    return isinstance(value, str) and value.strip() != ""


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
        return rejected(415, None, ["The Content-Type must be application/json."])
    try:
        body = json.loads(await request.body())
    except ValueError:
        return rejected(400, None, ["The body must be valid JSON."])
    if not isinstance(body, dict):
        return rejected(400, None, ["The body must be a JSON object."])
    request_id = body.get("RequestId")
    if not valid_request_id(request_id):
        return rejected(400, None, ["RequestId is required."])
    return JSONResponse({"RequestId": request_id, "Success": True, "Errors": []})


# GET /test/{request_id} takes RequestId from the address, and runs the same check.
@app.get("/test/{request_id}")
def test_by_url(request_id: str):
    if not valid_request_id(request_id):
        return rejected(400, None, ["RequestId is required."])
    return JSONResponse({"RequestId": request_id, "Success": True, "Errors": []})


# POST /calculate-payment reads the RequestId from the body when one is sent, and works out the payment for one fixed set of terms.
def check_terms_present(body: dict) -> list:
    """Checks that each term is present and is a number, and that TermMonths is a whole number."""
    errors = []
    for name in ("Amount", "AnnualRate", "TermMonths"):
        if name not in body:
            errors.append(f"{name} is required.")
        elif isinstance(body[name], bool) or not isinstance(body[name], (int, float)):
            errors.append(f"{name} must be a number.")
        elif name == "TermMonths" and not isinstance(body[name], int):
            errors.append("TermMonths must be a whole number.")
    return errors


@app.post("/calculate-payment")
async def calculate_payment(request: Request):
    if request.headers.get("content-type", "").split(";")[0].strip().lower() != "application/json":
        return rejected(415, None, ["The Content-Type must be application/json."])
    try:
        body = json.loads(await request.body())
    except ValueError:
        return rejected(400, None, ["The body must be valid JSON."])
    if not isinstance(body, dict):
        return rejected(400, None, ["The body must be a JSON object."])
    request_id = body.get("RequestId")
    if "RequestId" in body and not valid_request_id(request_id):
        return rejected(400, None, ["RequestId must be text that isn't blank."])
    term_errors = check_terms_present(body)
    if term_errors:
        return rejected(400, request_id, term_errors)
    limit_errors = validate_terms(body["Amount"], body["AnnualRate"], body["TermMonths"])
    if limit_errors:
        return rejected(400, request_id, limit_errors)
    payment = monthly_payment(body["Amount"], body["AnnualRate"], body["TermMonths"])
    # The answer repeats the RequestId only when the request sent one.
    answer = {"RequestId": request_id} if request_id is not None else {}
    answer.update({"Success": True, "Errors": [], "MonthlyPayment": float(payment)})
    return JSONResponse(answer)


if __name__ == "__main__":
    uvicorn.run(app, host="localhost", port=5000)
