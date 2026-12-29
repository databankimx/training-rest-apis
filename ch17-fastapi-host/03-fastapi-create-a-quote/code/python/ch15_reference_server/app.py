"""The FastAPI host for the loan calculator. This step adds the create route to Ping, Test and read-one.

Start it from your project folder with `python -m ch15_reference_server.app`.
It listens on http://localhost:5000.
"""
import json
from datetime import datetime, timezone

import uvicorn
from fastapi import FastAPI, Request
from fastapi.responses import JSONResponse, PlainTextResponse

from ch15_reference_server import store
from loancalculator.payment import monthly_payment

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


# Adds TotalPaid, the monthly payment times the number of months. Every answer about a quote has it from now on.
def with_total(quote: dict) -> dict:
    return {**quote, "TotalPaid": round(quote["MonthlyPayment"] * quote["TermMonths"], 2)}


# Builds the envelope: RequestId, Success and Errors come first, then the answer's own fields.
def answer(request_id, data: dict) -> dict:
    return {"RequestId": request_id, "Success": True, "Errors": [], **data}


# Reads one quote by the Id in its address. A quote that isn't there gets 404 with the same envelope.
@app.get("/loan-quotes/{quote_id}")
def read_quote(quote_id: str):
    quote = store.find(quote_id)
    if quote is None:
        return rejected(404, None, ["No quote has that Id."])
    return JSONResponse(answer(None, with_total(quote)))


# Creates a quote from the terms in the body. The error answers come in the next step.
@app.post("/loan-quotes")
async def create_quote(request: Request):
    body = json.loads(await request.body())
    request_id = body["RequestId"]
    payment = float(monthly_payment(body["Amount"], body["AnnualRate"], body["TermMonths"]))
    quote = store.add(body["Amount"], body["AnnualRate"], body["TermMonths"], payment)
    headers = {"Location": f"/loan-quotes/{quote['Id']}"}
    return JSONResponse(answer(request_id, with_total(quote)), status_code=201, headers=headers)


if __name__ == "__main__":
    uvicorn.run(app, host="localhost", port=5000)
