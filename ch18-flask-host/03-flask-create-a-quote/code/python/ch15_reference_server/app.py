"""The Flask host for the loan calculator, in Python. This step adds the create route.

Start it from your project folder with `python -m ch15_reference_server.app`.
It listens on http://localhost:5000.
"""
import json
from datetime import datetime, timezone

from flask import Flask, Response, request

from loancalculator.payment import monthly_payment
from ch15_reference_server import store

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


def envelope(request_id, **data) -> dict:
    """The response base comes first, then the answer's own data. RequestId appears only when the request sent one."""
    answer = {} if request_id is None else {"RequestId": request_id}
    answer.update({"Success": True, "Errors": [], **data})
    return answer


def view(quote: dict) -> dict:
    """The quote as a caller sees it. TotalPaid is the monthly payment times the number of months, rounded to cents."""
    shown = dict(quote)
    shown["TotalPaid"] = round(float(quote["MonthlyPayment"]) * quote["TermMonths"], 2)
    return shown


def read_query_request_id(errors: list) -> str | None:
    """A GET has no body, so RequestId comes from the query string. It's optional, but a blank one is refused."""
    if "RequestId" not in request.args:
        return None
    value = request.args["RequestId"]
    if value.strip():
        return value
    errors.append("RequestId must be text that isn't blank.")
    return None


@app.get("/loan-quotes/<quote_id>")
def get_quote(quote_id: str):
    errors = []
    request_id = read_query_request_id(errors)
    if errors:
        return rejected(400, None, errors)
    quote = store.find(quote_id)
    if quote is None:
        return rejected(404, request_id, [f"No quote has the Id {quote_id}."])
    return json_response(envelope(request_id, **view(quote)))


@app.post("/loan-quotes")
def create_quote():
    # Step 4 adds the checks. For now the body is trusted once it is a JSON object.
    body, error = read_body()
    if error is not None:
        return error
    request_id = body.get("RequestId")
    payment = monthly_payment(body["Amount"], body["AnnualRate"], body["TermMonths"])
    quote = store.add(body["Amount"], body["AnnualRate"], body["TermMonths"], float(payment))
    headers = {"Location": f"/loan-quotes/{quote['Id']}"}
    return Response(json.dumps(envelope(request_id, **view(quote))), status=201, mimetype="application/json", headers=headers)


if __name__ == "__main__":
    app.run(host="localhost", port=5000)
