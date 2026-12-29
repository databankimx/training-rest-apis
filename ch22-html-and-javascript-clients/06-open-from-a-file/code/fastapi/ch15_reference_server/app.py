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
from fastapi.responses import FileResponse, JSONResponse, PlainTextResponse
from fastapi.middleware.cors import CORSMiddleware
from fastapi.staticfiles import StaticFiles
from pydantic import BaseModel, StrictFloat, StrictInt, ValidationError

from ch15_reference_server import store
from loancalculator.payment import monthly_payment
from loancalculator.validation import validate_terms

# The title, version and description become the top of the page at /docs. redirect_slashes stays off, so /test/ is not sent on to /test.
app = FastAPI(title="Loan Calculator", version="1.0", description="Quotes for loans. Each quote has an Id, and you use that Id in its address.", redirect_slashes=False)

# The page in the static folder: index.html at / and its scripts under /static.
STATIC_DIR = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "static")
app.mount("/static", StaticFiles(directory=STATIC_DIR), name="static")

# A page opened from a file calls this host from another origin. These are the methods and headers the host accepts.
app.add_middleware(CORSMiddleware, allow_origins=["*"], allow_methods=["GET", "POST", "OPTIONS"], allow_headers=["Content-Type"])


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
    return FileResponse(os.path.join(STATIC_DIR, "index.html"), media_type="text/html")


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
