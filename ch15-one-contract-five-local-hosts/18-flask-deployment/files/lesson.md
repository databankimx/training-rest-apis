# Complete Files for Deploying the Flask Host

Copy the files below into your project. They are complete, so each one replaces the copy you have from an earlier step.

### `ch15_reference_server/app.py`

```python
"""The Flask host for the loan calculator. This step reads the address from the environment, for a real server.

Start it from your project folder with `python -m ch15_reference_server.app`.
It listens on http://localhost:5000.
"""
import json
import os
from datetime import datetime, timezone

from flask import Flask, Response, redirect, request
from flask_smorest import Api, Blueprint

from loancalculator.payment import monthly_payment
from loancalculator.validation import validate_terms

from ch15_reference_server import store

app = Flask(__name__)

# The title, version and description become the top of the page at /docs. The page loads its scripts from jsDelivr, as the FastAPI page does.
app.config.update(
    API_TITLE="Loan Calculator",
    API_VERSION="1.0",
    OPENAPI_VERSION="3.0.3",
    API_DESCRIPTION="Quotes for loans. Each quote has an Id, and you use that Id in its address.",
    OPENAPI_URL_PREFIX="/",
    OPENAPI_SWAGGER_UI_PATH="/docs",
    OPENAPI_SWAGGER_UI_URL="https://cdn.jsdelivr.net/npm/swagger-ui-dist/",
)
api = Api(app)

# The loan quote routes live on a blueprint, because flask-smorest describes only the routes on blueprints.
loan_quotes = Blueprint("loan-quotes", __name__, description="Read and create loan quotes.")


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
QUOTE_EXAMPLE = {"RequestId": None, "Success": True, "Errors": [], "Id": "7c9e6679-7425-40de-944b-e07fc1f90ae7", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12, "MonthlyPayment": 860.66, "TotalPaid": 10327.92, "Status": "Open"}
CREATE_EXAMPLE = {"RequestId": "lesson-1", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}


@loan_quotes.route("/loan-quotes/<quote_id>", methods=["GET"])
@loan_quotes.doc(
    summary="Read one loan quote",
    responses={
        200: {"description": "The quote.", "content": {"application/json": {"example": QUOTE_EXAMPLE}}},
        404: {"description": "No quote has that Id."},
    },
)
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
@loan_quotes.route("/loan-quotes", methods=["POST"])
@loan_quotes.doc(
    summary="Create a loan quote",
    requestBody={"required": True, "content": {"application/json": {"example": CREATE_EXAMPLE}}},
    responses={
        201: {"description": "The quote was created. The Location header holds its address.", "content": {"application/json": {"example": QUOTE_EXAMPLE}}},
        400: {"description": "A term is missing or the wrong type, or the body is not a JSON object with a RequestId."},
        415: {"description": "The Content-Type is not application/json."},
        422: {"description": "The terms break a loan rule."},
    },
)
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


# The blueprint joins the app after its routes are defined, so the description sees all of them.
api.register_blueprint(loan_quotes)


# flask-smorest serves the page at /docs. The other two addresses send the caller on to it, so there is one page to keep.
@app.get("/docs/")
@app.get("/docs/index.html")
def docs_redirect():
    return redirect("/docs", code=301)


# A real server sets PORT and HOST. Without them, the host listens on http://localhost:5000, as in the lessons.
if __name__ == "__main__":
    app.run(host=os.environ.get("HOST", "localhost"), port=int(os.environ.get("PORT", "5000")))
```

### `ch15_reference_server/store.py`

```python
"""The in-memory store for loan quotes. It lives as long as the server process does."""
import uuid

# The quote that is here when the server starts. The lessons use its Id, so each request has a quote to work on.
SEED_ID = "7c9e6679-7425-40de-944b-e07fc1f90ae7"
# Twenty-four more quotes, generated from fixed terms, so a list has enough quotes to page through.
_quotes: dict[str, dict] = {
    "7c9e6679-7425-40de-944b-e07fc1f90ae7": {"Id": "7c9e6679-7425-40de-944b-e07fc1f90ae7", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12, "MonthlyPayment": 860.66, "Status": "Open"},
    "00000000-0000-4000-8000-000000000001": {"Id": "00000000-0000-4000-8000-000000000001", "Amount": 5000, "AnnualRate": 0.03, "TermMonths": 12, "MonthlyPayment": 423.47, "Status": "Open"},
    "00000000-0000-4000-8000-000000000002": {"Id": "00000000-0000-4000-8000-000000000002", "Amount": 7500, "AnnualRate": 0.035, "TermMonths": 24, "MonthlyPayment": 324.02, "Status": "Open"},
    "00000000-0000-4000-8000-000000000003": {"Id": "00000000-0000-4000-8000-000000000003", "Amount": 10000, "AnnualRate": 0.04, "TermMonths": 36, "MonthlyPayment": 295.24, "Status": "Open"},
    "00000000-0000-4000-8000-000000000004": {"Id": "00000000-0000-4000-8000-000000000004", "Amount": 12500, "AnnualRate": 0.045, "TermMonths": 48, "MonthlyPayment": 285.04, "Status": "Open"},
    "00000000-0000-4000-8000-000000000005": {"Id": "00000000-0000-4000-8000-000000000005", "Amount": 15000, "AnnualRate": 0.05, "TermMonths": 60, "MonthlyPayment": 283.07, "Status": "Accepted"},
    "00000000-0000-4000-8000-000000000006": {"Id": "00000000-0000-4000-8000-000000000006", "Amount": 17500, "AnnualRate": 0.055, "TermMonths": 12, "MonthlyPayment": 1502.14, "Status": "Open"},
    "00000000-0000-4000-8000-000000000007": {"Id": "00000000-0000-4000-8000-000000000007", "Amount": 20000, "AnnualRate": 0.06, "TermMonths": 24, "MonthlyPayment": 886.41, "Status": "Open"},
    "00000000-0000-4000-8000-000000000008": {"Id": "00000000-0000-4000-8000-000000000008", "Amount": 22500, "AnnualRate": 0.065, "TermMonths": 36, "MonthlyPayment": 689.6, "Status": "Open"},
    "00000000-0000-4000-8000-000000000009": {"Id": "00000000-0000-4000-8000-000000000009", "Amount": 25000, "AnnualRate": 0.03, "TermMonths": 48, "MonthlyPayment": 553.36, "Status": "Open"},
    "00000000-0000-4000-8000-000000000010": {"Id": "00000000-0000-4000-8000-000000000010", "Amount": 27500, "AnnualRate": 0.035, "TermMonths": 60, "MonthlyPayment": 500.27, "Status": "Accepted"},
    "00000000-0000-4000-8000-000000000011": {"Id": "00000000-0000-4000-8000-000000000011", "Amount": 30000, "AnnualRate": 0.04, "TermMonths": 12, "MonthlyPayment": 2554.5, "Status": "Open"},
    "00000000-0000-4000-8000-000000000012": {"Id": "00000000-0000-4000-8000-000000000012", "Amount": 32500, "AnnualRate": 0.045, "TermMonths": 24, "MonthlyPayment": 1418.55, "Status": "Open"},
    "00000000-0000-4000-8000-000000000013": {"Id": "00000000-0000-4000-8000-000000000013", "Amount": 35000, "AnnualRate": 0.05, "TermMonths": 36, "MonthlyPayment": 1048.98, "Status": "Open"},
    "00000000-0000-4000-8000-000000000014": {"Id": "00000000-0000-4000-8000-000000000014", "Amount": 37500, "AnnualRate": 0.055, "TermMonths": 48, "MonthlyPayment": 872.12, "Status": "Open"},
    "00000000-0000-4000-8000-000000000015": {"Id": "00000000-0000-4000-8000-000000000015", "Amount": 40000, "AnnualRate": 0.06, "TermMonths": 60, "MonthlyPayment": 773.31, "Status": "Accepted"},
    "00000000-0000-4000-8000-000000000016": {"Id": "00000000-0000-4000-8000-000000000016", "Amount": 42500, "AnnualRate": 0.065, "TermMonths": 12, "MonthlyPayment": 3667.6, "Status": "Open"},
    "00000000-0000-4000-8000-000000000017": {"Id": "00000000-0000-4000-8000-000000000017", "Amount": 45000, "AnnualRate": 0.03, "TermMonths": 24, "MonthlyPayment": 1934.15, "Status": "Open"},
    "00000000-0000-4000-8000-000000000018": {"Id": "00000000-0000-4000-8000-000000000018", "Amount": 47500, "AnnualRate": 0.035, "TermMonths": 36, "MonthlyPayment": 1391.85, "Status": "Open"},
    "00000000-0000-4000-8000-000000000019": {"Id": "00000000-0000-4000-8000-000000000019", "Amount": 50000, "AnnualRate": 0.04, "TermMonths": 48, "MonthlyPayment": 1128.95, "Status": "Open"},
    "00000000-0000-4000-8000-000000000020": {"Id": "00000000-0000-4000-8000-000000000020", "Amount": 52500, "AnnualRate": 0.045, "TermMonths": 60, "MonthlyPayment": 978.76, "Status": "Accepted"},
    "00000000-0000-4000-8000-000000000021": {"Id": "00000000-0000-4000-8000-000000000021", "Amount": 55000, "AnnualRate": 0.05, "TermMonths": 12, "MonthlyPayment": 4708.41, "Status": "Open"},
    "00000000-0000-4000-8000-000000000022": {"Id": "00000000-0000-4000-8000-000000000022", "Amount": 57500, "AnnualRate": 0.055, "TermMonths": 24, "MonthlyPayment": 2535.5, "Status": "Open"},
    "00000000-0000-4000-8000-000000000023": {"Id": "00000000-0000-4000-8000-000000000023", "Amount": 60000, "AnnualRate": 0.06, "TermMonths": 36, "MonthlyPayment": 1825.32, "Status": "Open"},
    "00000000-0000-4000-8000-000000000024": {"Id": "00000000-0000-4000-8000-000000000024", "Amount": 62500, "AnnualRate": 0.065, "TermMonths": 48, "MonthlyPayment": 1482.18, "Status": "Open"},
}
_acceptances: dict[str, str] = {
    "00000000-0000-4000-8000-000000000005": "2026-11-30T15:00:00Z",
    "00000000-0000-4000-8000-000000000010": "2026-11-30T15:00:00Z",
    "00000000-0000-4000-8000-000000000015": "2026-11-30T15:00:00Z",
    "00000000-0000-4000-8000-000000000020": "2026-11-30T15:00:00Z",
}


def all_quotes() -> list[dict]:
    # Sorted by Id, so every request sees the same order. A page is only meaningful if the order is fixed.
    return sorted(_quotes.values(), key=lambda quote: quote["Id"])


def find(quote_id: str) -> dict | None:
    return _quotes.get(quote_id)


def add(amount, annual_rate, term_months, payment: float) -> dict:
    quote_id = str(uuid.uuid4())
    quote = {
        "Id": quote_id,
        "Amount": amount,
        "AnnualRate": annual_rate,
        "TermMonths": term_months,
        "MonthlyPayment": payment,
        "Status": "Open",
    }
    _quotes[quote_id] = quote
    return quote


def replace(quote_id: str, amount, annual_rate, term_months, payment: float) -> dict | None:
    existing = _quotes.get(quote_id)
    if existing is None:
        return None
    updated = {**existing, "Amount": amount, "AnnualRate": annual_rate, "TermMonths": term_months, "MonthlyPayment": payment}
    _quotes[quote_id] = updated
    return updated


def remove(quote_id: str) -> bool:
    _acceptances.pop(quote_id, None)
    return _quotes.pop(quote_id, None) is not None


def accept(quote_id: str, accepted_at: str) -> None:
    _quotes[quote_id] = {**_quotes[quote_id], "Status": "Accepted"}
    _acceptances[quote_id] = accepted_at


def accepted_at(quote_id: str) -> str | None:
    return _acceptances.get(quote_id)
```

### `ch15_reference_server/__init__.py`

This file is empty.
