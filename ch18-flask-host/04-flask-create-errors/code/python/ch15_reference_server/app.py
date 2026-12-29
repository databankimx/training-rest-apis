"""The Flask host for the loan calculator. This step adds the errors on create.

Start it from your project folder with `python -m ch15_reference_server.app`.
It listens on http://localhost:5000.
"""
import json
from datetime import datetime, timezone

from flask import Flask, Response, request

from loancalculator.payment import monthly_payment
from loancalculator.validation import validate_terms

from ch15_reference_server import store

app = Flask(__name__)


def is_json() -> bool:
    return request.headers.get("Content-Type", "").lower().startswith("application/json")


def json_response(body: dict, status: int = 200, headers: dict | None = None) -> Response:
    return Response(json.dumps(body), status=status, mimetype="application/json", headers=headers)


def rejected(status: int, request_id, errors: list) -> Response:
    body = {}
    if request_id is not None:
        body["RequestId"] = request_id
    body["Success"] = False
    body["Errors"] = errors
    return json_response(body, status)


# The envelope every answer shares: the RequestId, Success, and the Errors list, then the answer's own data.
def answer(request_id, data: dict) -> dict:
    return {"RequestId": request_id, "Success": True, "Errors": [], **data}


# Adds TotalPaid, the monthly payment times the number of months. A caller that doesn't read the field doesn't notice it.
def with_total(quote: dict) -> dict:
    return {**quote, "TotalPaid": round(quote["MonthlyPayment"] * quote["TermMonths"], 2)}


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
    return json_response(answer(request_id, {}))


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


# The loan quote endpoints. The quotes live in the store, so they last only as long as the server runs.
@app.get("/loan-quotes/<quote_id>")
def get_quote(quote_id: str):
    quote = store.find(quote_id)
    if quote is None:
        return rejected(404, None, ["No quote has that Id."])
    return json_response(answer(None, with_total(quote)))


# Reads a JSON object that has a RequestId. Returns (body, None), or (None, the error answer).
def read_body():
    if not is_json():
        return None, rejected(415, None, ["The Content-Type must be application/json."])
    try:
        body = json.loads(request.get_data())
    except ValueError:
        return None, rejected(400, None, ["The body must be valid JSON."])
    if not isinstance(body, dict):
        return None, rejected(400, None, ["The body must be a JSON object."])
    request_id = body.get("RequestId")
    if not (isinstance(request_id, str) and request_id.strip()):
        return None, rejected(400, None, ["RequestId is required."])
    return body, None


# Checks that each loan term is present and a number. A missing term, or one of the wrong type, adds its message.
def check_terms(body: dict) -> list:
    errors = []
    for name in ("Amount", "AnnualRate", "TermMonths"):
        if name not in body:
            errors.append(f"{name} is required.")
        elif isinstance(body[name], bool) or not isinstance(body[name], (int, float)):
            errors.append(f"{name} must be a number.")
        elif name == "TermMonths" and not isinstance(body[name], int):
            errors.append("TermMonths must be a whole number.")
    return errors


# Creates a quote. A bad body gets 415 or 400, and terms that break a loan rule get 422.
@app.post("/loan-quotes")
def create_quote():
    body, error = read_body()
    if error is not None:
        return error
    request_id = body["RequestId"]
    errors = check_terms(body)
    if errors:
        return rejected(400, request_id, errors)
    errors = validate_terms(body["Amount"], body["AnnualRate"], body["TermMonths"])
    if errors:
        return rejected(422, request_id, errors)
    payment = float(monthly_payment(body["Amount"], body["AnnualRate"], body["TermMonths"]))
    quote = store.add(body["Amount"], body["AnnualRate"], body["TermMonths"], payment)
    headers = {"Location": f"/loan-quotes/{quote['Id']}"}
    return json_response(answer(request_id, with_total(quote)), 201, headers)


if __name__ == "__main__":
    app.run(host="localhost", port=5000)
