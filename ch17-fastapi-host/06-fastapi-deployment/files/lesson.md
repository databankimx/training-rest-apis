# Complete Files for Deploying the FastAPI Host

Copy the files below into your project. They are complete, so each one replaces the copy you have from an earlier step.

### `ch15_reference_server/app.py`

```python
"""The FastAPI host for the loan calculator. This step reads the address from the environment, for a real server.

Start it from your project folder with `python -m ch15_reference_server.app`.
It listens on http://localhost:5000.
"""
import json
import os
from datetime import datetime, timezone

import uvicorn
from fastapi import FastAPI, Request
from fastapi.openapi.docs import get_swagger_ui_html
from fastapi.openapi.utils import get_openapi
from fastapi.responses import JSONResponse, PlainTextResponse
from pydantic import BaseModel, StrictFloat, StrictInt, ValidationError

from ch15_reference_server import store
from loancalculator.payment import monthly_payment
from loancalculator.validation import validate_terms

# The title, version and description become the top of the page at /docs. redirect_slashes stays off, so /test/ is not sent on to /test.
app = FastAPI(title="Loan Calculator", version="1.0", description="Quotes for loans. Each quote has an Id, and you use that Id in its address.", redirect_slashes=False)


# The example quote, as the read-one and create answers show it. The description uses it for the 200 and 201 answers.
QUOTE_EXAMPLE = {"RequestId": None, "Success": True, "Errors": [], "Id": "7c9e6679-7425-40de-944b-e07fc1f90ae7", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12, "MonthlyPayment": 860.66, "TotalPaid": 10327.92, "Status": "Open"}

# The example body for a create. FastAPI can't read it from the code, because the route takes the raw request, so it comes from openapi_extra.
CREATE_EXAMPLE = {"RequestId": "lesson-1", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}
CREATE_DOCS = {
    "status_code": 201,
    "responses": {201: {"description": "The quote was created. The Location header holds its address.", "content": {"application/json": {"example": QUOTE_EXAMPLE}}}},
    "openapi_extra": {"requestBody": {"required": True, "content": {"application/json": {"example": CREATE_EXAMPLE}}}},
}

# What the description says a read-one answer can be.
QUOTE_RESPONSES = {
    200: {"description": "The quote.", "content": {"application/json": {"example": QUOTE_EXAMPLE}}},
    404: {"description": "No quote has that Id."},
}

# The page describes only the routes this step covers. Other routes join the page in a later lesson.
DOCUMENTED_ROUTES = {"/loan-quotes/{quote_id}": ["get"], "/loan-quotes": ["post"]}


def documented_only():
    if app.openapi_schema:
        return app.openapi_schema
    schema = get_openapi(title=app.title, version=app.version, description=app.description, routes=app.routes)
    schema["paths"] = {
        path: {method: operation for method, operation in methods.items() if method in DOCUMENTED_ROUTES[path]}
        for path, methods in schema["paths"].items()
        if path in DOCUMENTED_ROUTES
    }
    app.openapi_schema = schema
    return schema


app.openapi = documented_only


# FastAPI serves its Swagger UI page at /docs. With redirect_slashes off, /docs/ and /docs/index.html need their own answer, so they get the same page.
@app.get("/docs/", include_in_schema=False)
@app.get("/docs/index.html", include_in_schema=False)
def docs_with_slash():
    return get_swagger_ui_html(openapi_url="/openapi.json", title="Loan Calculator")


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
@app.get("/loan-quotes/{quote_id}", summary="Read one loan quote", responses=QUOTE_RESPONSES)
def read_quote(quote_id: str):
    quote = store.find(quote_id)
    if quote is None:
        return rejected(404, None, ["No quote has that Id."])
    return JSONResponse(answer(None, with_total(quote)))


# The shape of a create body. StrictInt and StrictFloat refuse a number written as text, such as "10000".
class LoanRequest(BaseModel):
    RequestId: str
    Amount: StrictInt | StrictFloat
    AnnualRate: StrictInt | StrictFloat
    TermMonths: StrictInt


# Finds the RequestId in a body that may be broken, so the error answer can still echo it. Returns None when there isn't one.
def request_id_of(raw: bytes):
    try:
        body = json.loads(raw)
    except ValueError:
        return None
    if isinstance(body, dict) and isinstance(body.get("RequestId"), str) and body["RequestId"].strip():
        return body["RequestId"]
    return None


# Turns FastAPI's type errors into the contract's messages. Each message says what to fix.
def contract_messages(error: ValidationError) -> list[str]:
    messages = []
    for item in error.errors():
        field = str(item["loc"][0]) if item["loc"] else ""
        if item["type"] == "json_invalid":
            return ["The body must be valid JSON."]
        if not field:
            return ["The body must be a JSON object."]
        if field == "RequestId":
            messages.append("RequestId is required.")
        elif item["type"] == "missing":
            messages.append(f"{field} is required.")
        elif field == "TermMonths" and isinstance(item["input"], (int, float)) and not isinstance(item["input"], bool):
            messages.append("TermMonths must be a whole number.")
        else:
            messages.append(f"{field} must be a number.")
    return list(dict.fromkeys(messages))


# Creates a quote. A bad body gets 415 or 400, and terms that break a loan rule get 422.
@app.post("/loan-quotes", **CREATE_DOCS)
async def create_quote(request: Request):
    raw = await request.body()
    if not is_json(request):
        return rejected(415, None, ["The Content-Type must be application/json."])
    try:
        loan = LoanRequest.model_validate_json(raw)
    except ValidationError as error:
        return rejected(400, request_id_of(raw), contract_messages(error))
    if loan.RequestId.strip() == "":
        return rejected(400, None, ["RequestId is required."])
    errors = validate_terms(loan.Amount, loan.AnnualRate, loan.TermMonths)
    if errors:
        return rejected(422, loan.RequestId, errors)
    payment = float(monthly_payment(loan.Amount, loan.AnnualRate, loan.TermMonths))
    quote = store.add(loan.Amount, loan.AnnualRate, loan.TermMonths, payment)
    headers = {"Location": f"/loan-quotes/{quote['Id']}"}
    return JSONResponse(answer(loan.RequestId, with_total(quote)), status_code=201, headers=headers)


# A real server sets PORT and HOST. Without them, the host listens on http://localhost:5000, as in the lessons.
if __name__ == "__main__":
    uvicorn.run(app, host=os.environ.get("HOST", "localhost"), port=int(os.environ.get("PORT", "5000")))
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
