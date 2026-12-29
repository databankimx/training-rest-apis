"""The FastAPI host for the loan calculator, in Python. This step adds Ping and Test.

Start it from your project folder with `python -m ch15_reference_server.app`.
It listens on http://localhost:5000.
"""
import json
import os
from datetime import datetime, timezone

import uvicorn
from fastapi import FastAPI, Request
from fastapi.responses import FileResponse
from fastapi.middleware.cors import CORSMiddleware
from fastapi.staticfiles import StaticFiles
from fastapi.responses import JSONResponse, PlainTextResponse

from fastapi.openapi.docs import get_swagger_ui_html
from loancalculator.payment import monthly_payment
from loancalculator.validation import validate_terms
from ch15_reference_server import store

app = FastAPI(title="Loan Calculator", version="1.0", description="Quotes for loans. Each quote has an Id, and you use that Id in its address.")

# A page opened from a file calls this host from another origin. These are the methods and headers the host accepts.
app.add_middleware(CORSMiddleware, allow_origins=["*"], allow_methods=["GET", "POST", "OPTIONS"], allow_headers=["Content-Type"])


def is_json(request: Request) -> bool:
    return request.headers.get("content-type", "").lower().startswith("application/json")


def rejected(status: int, request_id, errors: list) -> JSONResponse:
    body = {}
    if request_id is not None:
        body["RequestId"] = request_id
    body["Success"] = False
    body["Errors"] = errors
    return JSONResponse(body, status_code=status)


async def read_body(request: Request):
    """Reads a JSON object. Returns (body, None), or (None, the error answer)."""
    if not is_json(request):
        return None, rejected(415, None, ["The Content-Type must be application/json."])
    try:
        body = json.loads(await request.body())
    except ValueError:
        return None, rejected(400, None, ["The body must be valid JSON."])
    if not isinstance(body, dict):
        return None, rejected(400, None, ["The body must be a JSON object."])
    return body, None


def test_answer(request_id) -> JSONResponse:
    """The one answer both Test routes give: the same RequestId, back as a successful answer."""
    if not (isinstance(request_id, str) and request_id.strip()):
        return rejected(400, None, ["RequestId is required."])
    return JSONResponse({"RequestId": request_id, "Success": True, "Errors": []})


# The page in the static folder: index.html at / and its scripts under /static.
STATIC_DIR = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "static")
app.mount("/static", StaticFiles(directory=STATIC_DIR), name="static")


@app.get("/", include_in_schema=False)
def index():
    return FileResponse(os.path.join(STATIC_DIR, "index.html"))


@app.get("/ping")
def ping():
    stamp = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    return PlainTextResponse(f"{stamp} - Loan Calculator is online")


@app.post("/test")
async def test(request: Request):
    body, error = await read_body(request)
    if error is not None:
        return error
    return test_answer(body.get("RequestId"))


@app.get("/test/{request_id}")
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


def read_query_request_id(request: Request, errors: list) -> str | None:
    """A GET has no body, so RequestId comes from the query string. It's optional, but a blank one is refused."""
    if "RequestId" not in request.query_params:
        return None
    value = request.query_params["RequestId"]
    if value.strip():
        return value
    errors.append("RequestId must be text that isn't blank.")
    return None


@app.get("/loan-quotes/{quote_id}")
def get_quote(quote_id: str, request: Request):
    errors = []
    request_id = read_query_request_id(request, errors)
    if errors:
        return rejected(400, None, errors)
    quote = store.find(quote_id)
    if quote is None:
        return rejected(404, request_id, [f"No quote has the Id {quote_id}."])
    return JSONResponse(envelope(request_id, **view(quote)))


def read_request_id(body: dict, errors: list) -> str | None:
    """RequestId is optional in a body. When the body has one, it must be text that isn't blank."""
    if "RequestId" not in body:
        return None
    value = body["RequestId"]
    if isinstance(value, str) and value.strip():
        return value
    errors.append("RequestId must be text that isn't blank.")
    return None


def check_terms(body: dict, required: bool) -> list:
    """Checks that each term that's present is a number. When required is True, a missing term also adds its message."""
    errors = []
    for name in ("Amount", "AnnualRate", "TermMonths"):
        if name not in body:
            if required:
                errors.append(f"{name} is required.")
            continue
        value = body[name]
        if isinstance(value, bool) or not isinstance(value, (int, float)):
            errors.append(f"{name} must be a number.")
        elif name == "TermMonths" and not isinstance(value, int):
            errors.append("TermMonths must be a whole number.")
    return errors


@app.post("/loan-quotes")
async def create_quote(request: Request):
    body, error = await read_body(request)
    if error is not None:
        return error
    errors = []
    request_id = read_request_id(body, errors)
    if errors:
        return rejected(400, None, errors)
    errors = check_terms(body, required=True)
    if not errors:
        errors = validate_terms(body["Amount"], body["AnnualRate"], body["TermMonths"])
    if errors:
        return rejected(400, request_id, errors)
    payment = monthly_payment(body["Amount"], body["AnnualRate"], body["TermMonths"])
    quote = store.add(body["Amount"], body["AnnualRate"], body["TermMonths"], float(payment))
    headers = {"Location": f"/loan-quotes/{quote['Id']}"}
    return JSONResponse(envelope(request_id, **view(quote)), status_code=201, headers=headers)


# FastAPI serves its Swagger page at /docs and the description at /openapi.json. These two addresses answer the page too, so a browser that asks for them gets the same page.
@app.get("/docs/", include_in_schema=False)
@app.get("/docs/index.html", include_in_schema=False)
def docs_with_slash():
    return get_swagger_ui_html(openapi_url="/openapi.json", title="Loan Calculator")


if __name__ == "__main__":
    # PORT and HOST come from the environment on a real server. Without them, the host uses localhost and port 5000.
    port = int(os.environ.get("PORT", "5000"))
    host = os.environ.get("HOST", "localhost")
    uvicorn.run(app, host=host, port=port)
