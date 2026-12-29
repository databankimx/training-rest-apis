"""The reference server for the loan calculator in Python, built on FastAPI.

Start it from your project folder with `python -m ch01_reference_server.app`.
It listens on http://localhost:5000.
"""
import os
import time
import hashlib
import math
import re
from copy import deepcopy
from fastapi.openapi.utils import get_openapi
from fastapi.openapi.docs import get_swagger_ui_html
from urllib.parse import urlencode
import json
from datetime import datetime, timezone

import uvicorn
from fastapi import FastAPI, Request
from fastapi import Response
from fastapi.responses import JSONResponse, PlainTextResponse
from loancalculator.payment import monthly_payment
from loancalculator.validation import validate_terms
from ch01_reference_server import store

# Without this setting, GET /test/ would redirect to /test. With it, a missing value gets a 404.
app = FastAPI(title="Loan Calculator", version="1.0", redirect_slashes=False)

# How long a client may keep a copy of an answer. Each route passes this to its answer.
CACHE_HEADERS = {"Cache-Control": "max-age=60"}

# Saved answers, by Idempotency-Key. A retry with a key that was used before gets the saved answer back.
SAVED_ANSWERS: dict = {}

# An accept's answer is saved under a key that also names the quote, so a key can't replay another quote's accept.
def accept_key(quote_id: str, key: str) -> str:
    return f"acceptance {quote_id} {key}"

# How many creates one client may make in each 60-second window. The CREATE_LIMIT environment variable sets it.
CREATE_LIMIT = int(os.environ.get("CREATE_LIMIT", "20"))
CREATE_WINDOW_SECONDS = 60
# Each client's count and the start of its window. A client is named by its X-Client-Id header, or "anonymous".
CREATE_COUNTS: dict = {}


def quote_etag(quote: dict, version: str = "1") -> str:
    """A fingerprint of the quote's fields. It changes when any field changes. Each version has its own tags."""
    text = "|".join([quote["Id"], f"{quote['Amount']:.2f}", f"{quote['AnnualRate']:.4f}", str(quote["TermMonths"]), f"{quote['MonthlyPayment']:.2f}", quote["Status"]])
    if version != "1":
        text = f"v{version}|" + text
    return '"' + hashlib.sha256(text.encode("utf-8")).hexdigest()[:16] + '"'


def cached_answer(request: Request, payload: dict) -> Response:
    """Answer a list with an ETag of its own. A matching If-None-Match gets 304 with no body."""
    body = json.dumps(payload, separators=(",", ":")).encode("utf-8")
    tag = '"' + hashlib.sha256(body).hexdigest()[:16] + '"'
    headers = {**CACHE_HEADERS, "ETag": tag}
    if request.headers.get("if-none-match") == tag:
        return Response(status_code=304, headers=headers)
    return Response(content=body, media_type="application/json", headers=headers)


def is_json(request: Request) -> bool:
    return request.headers.get("content-type", "").lower().startswith("application/json")


def rejected(status: int, request_id: str | None, errors: list) -> JSONResponse:
    body = {}
    if request_id is not None:
        body["RequestId"] = request_id
    body["Success"] = False
    body["Errors"] = errors
    return JSONResponse(body, status_code=status)


def unsupported_type() -> JSONResponse:
    return rejected(415, None, ["The Content-Type must be application/json."])


# The description. Each path lists the methods it documents. A route that isn't listed here stays out of the description.
QUOTE_SCHEMA = {"type": "object"}
# The example answer. It has no RequestId, because a read answer carries one only when the request sent one.
QUOTE_EXAMPLE = {"Success": True, "Errors": [], "Id": "7c9e6679-7425-40de-944b-e07fc1f90ae7", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12, "MonthlyPayment": 860.66, "TotalPaid": 10327.92, "Status": "Open"}
CREATE_EXAMPLE = {"RequestId": "lesson-1", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}
ERROR_EXAMPLE = {"Success": False, "Errors": ["TermMonths must be a whole number."]}
# Responses and parameters that several routes share. Each one describes a shape once, so every route that can give it uses the same text.
ERROR_SCHEMA = {
    "type": "object",
    "required": ["Success", "Errors"],
    "properties": {
        "RequestId": {"type": ["string", "null"]},
        "Success": {"type": "boolean"},
        "Errors": {"type": "array", "items": {"type": "string"}},
    },
}
BAD_REQUEST = {"description": "The request isn't valid. Errors says what to fix.", "content": {"application/json": {"schema": ERROR_SCHEMA}}}
UNSUPPORTED_TYPE = {"description": "The Content-Type isn't application/json.", "content": {"application/json": {"schema": ERROR_SCHEMA}}}
NOT_FOUND = {"description": "No quote has that Id.", "content": {"application/json": {"schema": ERROR_SCHEMA}}}
CONFLICT = {"description": "The quote has been accepted, so it can't change, or it was accepted already.", "content": {"application/json": {"schema": ERROR_SCHEMA}}}
PRECONDITION_FAILED = {"description": "The quote changed after the ETag in If-Match was read, so nothing was accepted.", "content": {"application/json": {"schema": ERROR_SCHEMA}}}
TOO_MANY = {
    "description": "Too many quotes were created in a short time. Retry-After says how many seconds to wait.",
    "headers": {"Retry-After": {"description": "Seconds to wait before creating another quote.", "schema": {"type": "integer"}}},
    "content": {"application/json": {"schema": ERROR_SCHEMA}},
}
TEXT_ANSWER = {"description": "A plain text answer.", "content": {"text/plain": {"schema": {"type": "string"}}}}
TEST_EXAMPLE = {"RequestId": "lesson-1", "Success": True, "Errors": []}
PAYMENT_EXAMPLE = {"Success": True, "Errors": [], "MonthlyPayment": 860.66}
TEST_REQUEST = {"required": True, "content": {"application/json": {"schema": {"type": "object"}, "example": {"RequestId": "lesson-1"}}}}
PAYMENT_REQUEST = {"required": True, "content": {"application/json": {"schema": {"type": "object"}, "example": {"RequestId": "lesson-1", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}}}}


def header(name, description):
    return {"name": name, "in": "header", "required": False, "description": description, "schema": {"type": "string"}}


def query(name, description):
    return {"name": name, "in": "query", "required": False, "description": description, "schema": {"type": "string"}}


IDEMPOTENCY_KEY = header("Idempotency-Key", "A key that makes a retry safe. A repeat with the same key and the same request gets the first answer back.")
CLIENT_ID = header("X-Client-Id", "Names the client for the create limit. A client without one is named anonymous.")
IF_NONE_MATCH = header("If-None-Match", "The ETag of a copy you already have. When it still matches, the answer is 304 Not Modified.")
IF_MATCH = header("If-Match", "The ETag of the quote you read. When it no longer matches, the accept is refused with 412.")
REQUEST_ID_QUERY = query("RequestId", "An optional id, sent back in the answer.")
LIST_PARAMETERS = [
    query("sort", "The field to order by: Id, Amount, AnnualRate, TermMonths, or MonthlyPayment. A leading - sorts descending."),
    query("page", "The page to answer, counting from 1."),
    query("pageSize", "How many quotes a page holds, from 1 to 100."),
    query("after", "The Id of the last quote you saw. Use it instead of page, and sort only by Id."),
    query("Status", "Open or Accepted."),
    query("TermMonths", "Only the quotes with this term, in months."),
    query("AmountMin", "Only the quotes at or above this amount."),
    query("AmountMax", "Only the quotes at or below this amount."),
    query("fields", "The fields to show, separated by commas. Id always shows. Version 2 uses PaymentAmount for the payment."),
    REQUEST_ID_QUERY,
]

# The quote examples. Version 1 names the payment MonthlyPayment, and for_version_two renames it for the version 2 paths.
QUOTE_EXAMPLE = {"Success": True, "Errors": [], "Id": "7c9e6679-7425-40de-944b-e07fc1f90ae7", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12, "MonthlyPayment": 860.66, "TotalPaid": 10327.92, "Status": "Open"}
ACCEPTED_EXAMPLE = {**QUOTE_EXAMPLE, "Status": "Accepted"}
LIST_EXAMPLE = {"Success": True, "Errors": [], "Quotes": [QUOTE_EXAMPLE], "Page": 1, "PageSize": 10, "TotalCount": 25, "Next": "/loan-quotes?page=2&pageSize=10"}
ACCEPTANCE_EXAMPLE = {"Success": True, "Errors": [], "QuoteId": "7c9e6679-7425-40de-944b-e07fc1f90ae7", "AcceptedAt": "2026-12-28T15:00:00Z"}
CREATE_EXAMPLE = {"RequestId": "lesson-1", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}
TERMS_EXAMPLE = {"RequestId": "lesson-1", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}
PATCH_EXAMPLE = {"RequestId": "lesson-1", "Amount": 5000}
CREATE_ERROR_EXAMPLE = {"Success": False, "Errors": ["TermMonths must be a whole number."]}
QUOTE_HEADERS = {
    "Cache-Control": {"description": "How long a cache may keep the answer.", "schema": {"type": "string"}},
    "ETag": {"description": "A fingerprint of the quote. Send it back in If-None-Match or If-Match.", "schema": {"type": "string"}},
    "Vary": {"description": "Says the answer depends on the API-Version header.", "schema": {"type": "string"}},
}
ACCEPT_HEADERS = {"Cache-Control": {"description": "The answer must not be reused from a cache.", "schema": {"type": "string"}}}
JSON_OBJECT = {"schema": {"type": "object"}}

DOCS = {
    "/": {"get": {"responses": {200: TEXT_ANSWER}}},
    "/ping": {"get": {"responses": {200: TEXT_ANSWER}}},
    "/test": {
        "post": {
            "requestBody": TEST_REQUEST,
            "responses": {
                200: {"description": "The same RequestId, sent back.", "content": {"application/json": {"schema": ERROR_SCHEMA, "example": TEST_EXAMPLE}}},
                400: BAD_REQUEST,
                415: UNSUPPORTED_TYPE,
            },
        },
    },
    "/test/{request_id}": {
        "get": {"responses": {200: {"description": "The same RequestId, sent back.", "content": {"application/json": {"schema": ERROR_SCHEMA, "example": TEST_EXAMPLE}}}}},
    },
    "/calculate-payment": {
        "post": {
            "requestBody": PAYMENT_REQUEST,
            "responses": {
                200: {"description": "The monthly payment for the terms.", "content": {"application/json": {"example": PAYMENT_EXAMPLE}}},
                400: BAD_REQUEST,
                415: UNSUPPORTED_TYPE,
            },
        },
    },
    "/loan-quotes": {
        "get": {
            "parameters": LIST_PARAMETERS,
            "responses": {
                200: {"description": "A page of quotes.", "content": {"application/json": {"example": LIST_EXAMPLE}}},
                400: BAD_REQUEST,
            },
        },
        "post": {
            "parameters": [IDEMPOTENCY_KEY, CLIENT_ID],
            "requestBody": {"required": True, "content": {"application/json": {**JSON_OBJECT, "example": CREATE_EXAMPLE}}},
            "responses": {
                201: {
                    "description": "The quote was created. The Location header holds its address.",
                    "headers": {"Location": {"description": "The address of the new quote.", "schema": {"type": "string"}}},
                    "content": {"application/json": {**JSON_OBJECT, "example": QUOTE_EXAMPLE}},
                },
                400: {"description": "A term is missing, has the wrong type, or breaks a rule, or the Idempotency-Key is blank.", "content": {"application/json": {"example": CREATE_ERROR_EXAMPLE}}},
                415: UNSUPPORTED_TYPE,
                422: {"description": "A reused Idempotency-Key came with a different request.", "content": {"application/json": {"schema": ERROR_SCHEMA}}},
                429: TOO_MANY,
            },
        },
    },
    "/loan-quotes/{quote_id}": {
        "get": {
            "parameters": [IF_NONE_MATCH, REQUEST_ID_QUERY],
            "responses": {
                200: {"description": "The quote.", "headers": QUOTE_HEADERS, "content": {"application/json": {"example": QUOTE_EXAMPLE}}},
                304: {"description": "The copy you sent still matches. The body is empty."},
                404: NOT_FOUND,
            },
        },
        "put": {
            "requestBody": {"required": True, "content": {"application/json": {**JSON_OBJECT, "example": TERMS_EXAMPLE}}},
            "responses": {
                200: {"description": "The changed quote.", "content": {"application/json": {"example": QUOTE_EXAMPLE}}},
                400: BAD_REQUEST,
                404: NOT_FOUND,
                409: CONFLICT,
                415: UNSUPPORTED_TYPE,
            },
        },
        "patch": {
            "requestBody": {"required": True, "content": {"application/json": {**JSON_OBJECT, "example": PATCH_EXAMPLE}}},
            "responses": {
                200: {"description": "The changed quote.", "content": {"application/json": {"example": QUOTE_EXAMPLE}}},
                400: BAD_REQUEST,
                404: NOT_FOUND,
                409: CONFLICT,
                415: UNSUPPORTED_TYPE,
            },
        },
        "delete": {
            "parameters": [REQUEST_ID_QUERY],
            "responses": {
                204: {"description": "The quote was deleted. A RequestId header comes back when the request sent one."},
                404: NOT_FOUND,
            },
        },
    },
    "/loan-quotes/{quote_id}/acceptance": {
        "get": {
            "responses": {
                200: {"description": "When the quote was accepted.", "content": {"application/json": {"example": ACCEPTANCE_EXAMPLE}}},
                404: NOT_FOUND,
            },
        },
        "post": {
            "parameters": [IDEMPOTENCY_KEY, IF_MATCH],
            "requestBody": {"required": False, "content": {"application/json": {"schema": {"type": "object"}, "example": {"RequestId": "lesson-1"}}}},
            "responses": {
                200: {"description": "The accepted quote.", "headers": ACCEPT_HEADERS, "content": {"application/json": {"example": ACCEPTED_EXAMPLE}}},
                400: BAD_REQUEST,
                404: NOT_FOUND,
                409: CONFLICT,
                412: PRECONDITION_FAILED,
                415: UNSUPPORTED_TYPE,
            },
        },
    },
}

# The quote routes are described under each version's address. The version 2 examples call the payment PaymentAmount.
QUOTE_ROUTE_PREFIX = "/loan-quotes"


def for_version_two(value):
    """Returns a copy with MonthlyPayment renamed to PaymentAmount, so version 2 examples show the name version 2 uses."""
    if isinstance(value, dict):
        return {("PaymentAmount" if key == "MonthlyPayment" else key): for_version_two(item) for key, item in value.items()}
    if isinstance(value, list):
        return [for_version_two(item) for item in value]
    return value


def documented_only():
    """Builds the description from the routes. It keeps the paths and methods in DOCS, and writes each quote path once per version."""
    if app.openapi_schema:
        return app.openapi_schema
    generated = get_openapi(title=app.title, version=app.version, description=app.description, routes=app.routes)
    described = {}
    for path, methods in DOCS.items():
        for method, extra in methods.items():
            operation = generated["paths"][path][method]
            extra = dict(extra)
            # FastAPI's path parameters stay; the parameters in DOCS are added to them.
            parameters = operation.get("parameters", []) + extra.pop("parameters", [])
            combined = {**operation, **extra}
            if parameters:
                combined["parameters"] = parameters
            if path.startswith(QUOTE_ROUTE_PREFIX):
                described.setdefault(f"/v1{path}", {})[method] = deepcopy(combined)
                described.setdefault(f"/v2{path}", {})[method] = for_version_two(combined)
            else:
                described.setdefault(path, {})[method] = deepcopy(combined)
    generated["paths"] = described
    app.openapi_schema = generated
    return generated


app.openapi = documented_only


# FastAPI serves its Swagger UI page at /docs. With the trailing slash, /docs/ needs its own answer, so it gets the same page.
@app.get("/docs/", include_in_schema=False)
@app.get("/docs/index.html", include_in_schema=False)
def docs_with_slash():
    return get_swagger_ui_html(openapi_url="/openapi.json", title="Loan Calculator")


@app.middleware("http")
async def versions(request: Request, call_next):
    # The version comes from the URL, such as /v1/loan-quotes. It is taken out of the path, so the routes never see it.
    path = request.scope["path"]
    match = re.match(r"^/v(\d+)(?=/|$)", path)
    if match:
        version = match.group(1)
        # A version the server doesn't have is refused. The answer names the versions that exist.
        if version not in ("1", "2"):
            return rejected(404, None, [f"There is no version v{version}. The supported versions are v1 and v2."])
        request.scope["path"] = path[match.end():] or "/"
    else:
        # With no version in the address, the API-Version header picks one. A header with any other value is refused.
        header = request.headers.get("api-version")
        if header and header not in ("1", "2"):
            return rejected(400, None, ["API-Version must be 1 or 2."])
        version = header if header in ("1", "2") else "1"
    # The routes read the version from the request state.
    request.scope.setdefault("state", {})["api_version"] = version
    response = await call_next(request)
    # Vary tells a cache that the answer depends on the API-Version header.
    response.headers["Vary"] = "API-Version"
    return response


@app.get("/")
def index():
    return PlainTextResponse("Loan Calculator reference server. Try GET /ping.")


@app.get("/ping")
def ping():
    stamp = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    return PlainTextResponse(f"{stamp} - Loan Calculator is online")


def test_answer(request_id) -> JSONResponse:
    """The one answer both Test endpoints give: the same RequestId, back as a successful response."""
    if not (isinstance(request_id, str) and request_id.strip()):
        return rejected(400, None, ["RequestId is required."])
    return JSONResponse({"RequestId": request_id, "Success": True, "Errors": []})


@app.post("/test")
async def test(request: Request):
    if not is_json(request):
        return unsupported_type()
    try:
        body = json.loads(await request.body())
    except ValueError:
        return rejected(400, None, ["The body must be valid JSON."])
    if not isinstance(body, dict):
        return rejected(400, None, ["The body must be a JSON object."])
    return test_answer(body.get("RequestId"))


@app.get("/test/{request_id}")
def test_by_url(request_id: str):
    return test_answer(request_id)


def check_terms_present(body: dict) -> list:
    """Checks that each loan term is present and a number. A missing term, or one of the wrong type, adds its message."""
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
    if not is_json(request):
        return unsupported_type()
    try:
        body = json.loads(await request.body())
    except ValueError:
        return rejected(400, None, ["The body must be valid JSON."])
    if not isinstance(body, dict):
        return rejected(400, None, ["The body must be a JSON object."])
    errors = []
    request_id = read_request_id(body, errors)
    if errors:
        return rejected(400, None, errors)
    errors = check_terms_present(body)
    if not errors:
        errors = validate_terms(body["Amount"], body["AnnualRate"], body["TermMonths"])
    if errors:
        return rejected(400, request_id, errors)
    payment = monthly_payment(body["Amount"], body["AnnualRate"], body["TermMonths"])
    return JSONResponse({**envelope(request_id), "MonthlyPayment": float(payment)})


# The loan quote endpoints. The quotes live in the store, so they last only as long as the server runs.

def envelope(request_id, **data) -> dict:
    """The response base comes first, then the answer's own data. RequestId appears only when the request sent one."""
    answer = {} if request_id is None else {"RequestId": request_id}
    answer.update({"Success": True, "Errors": [], **data})
    return answer


def read_request_id(body: dict, errors: list) -> str | None:
    """RequestId is optional in a body. When the body has one, it must be text that isn't blank."""
    if "RequestId" not in body:
        return None
    value = body["RequestId"]
    if isinstance(value, str) and value.strip():
        return value
    errors.append("RequestId must be text that isn't blank.")
    return None


def read_query_request_id(request: Request, errors: list) -> str | None:
    """A GET has no body, so RequestId comes from the query string. It's optional, with the same rule."""
    if "RequestId" not in request.query_params:
        return None
    value = request.query_params["RequestId"]
    if value.strip():
        return value
    errors.append("RequestId must be text that isn't blank.")
    return None


def check_terms(body: dict, required: bool) -> list:
    """Checks each term that's present is a number. When required is True, a missing term also adds its message."""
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


async def read_body(request: Request):
    """Reads a JSON object. Returns (body, None), or (None, the error answer)."""
    if not is_json(request):
        return None, unsupported_type()
    try:
        body = json.loads(await request.body())
    except ValueError:
        return None, rejected(400, None, ["The body must be valid JSON."])
    if not isinstance(body, dict):
        return None, rejected(400, None, ["The body must be a JSON object."])
    return body, None


@app.post("/loan-quotes")
async def create_quote(request: Request):
    # Read the body. This returns an error answer when the content type or the JSON is wrong.
    body, error = await read_body(request)
    if error is not None:
        return error
    # Check the optional RequestId. If it's present, it must be text that isn't blank.
    errors = []
    request_id = read_request_id(body, errors)
    if errors:
        return rejected(400, None, errors)
    # Check that each term is present and is a number.
    errors = check_terms(body, required=True)
    # Check the rules for the terms. Skip them when a term is missing or isn't a number.
    if not errors:
        errors = validate_terms(body["Amount"], body["AnnualRate"], body["TermMonths"])
    if errors:
        return rejected(400, request_id, errors)
    # The Idempotency-Key is read after the body is checked, so an invalid request is never saved.
    # The fingerprint stands for the request: the amount, the rate, and the term. Two requests with the same values match.
    fingerprint = f"{float(body['Amount']):.2f}|{float(body['AnnualRate']):.4f}|{int(body['TermMonths'])}"
    key = request.headers.get("idempotency-key")
    if key is not None:
        if key.strip() == "":
            return rejected(400, request_id, ["Idempotency-Key must be text that isn't blank."])
        saved = SAVED_ANSWERS.get(key)
        if saved is not None:
            # The same key with a different request is a mistake, so refuse it. Nothing is replayed or created.
            if saved["Fingerprint"] != fingerprint:
                return rejected(422, request_id, ["This Idempotency-Key was already used for a different request."])
            # This key was used before for the same request, so send back the saved answer. Nothing new is created.
            return JSONResponse(saved["Body"], status_code=saved["Status"], headers=saved["Headers"])
    # Count this create against the client's window. A full window answers 429 with Retry-After and creates nothing.
    client = request.headers.get("x-client-id", "anonymous")
    now = time.time()
    count, started = CREATE_COUNTS.get(client, (0, now))
    if now - started >= CREATE_WINDOW_SECONDS:
        count, started = 0, now
    if count >= CREATE_LIMIT:
        response = rejected(429, request_id, ["Too many quotes were created in a short time. Wait, then try again."])
        response.headers["Retry-After"] = str(math.ceil(started + CREATE_WINDOW_SECONDS - now))
        return response
    CREATE_COUNTS[client] = (count + 1, started)
    # Work out the payment, then store the new quote. Its status starts as Open.
    payment = monthly_payment(body["Amount"], body["AnnualRate"], body["TermMonths"])
    quote = store.add(body["Amount"], body["AnnualRate"], body["TermMonths"], float(payment))
    # Answer 201 Created, and point the Location header at the new quote. Save the answer under the key, if there is one.
    answer_body = envelope(request_id, **view(quote, request.state.api_version))
    headers = {"Location": f"/loan-quotes/{quote['Id']}"}
    if key is not None:
        SAVED_ANSWERS[key] = {"Status": 201, "Headers": headers, "Body": answer_body, "Fingerprint": fingerprint}
    return JSONResponse(answer_body, status_code=201, headers=headers)


SORT_FIELDS = ("Id", "Amount", "AnnualRate", "TermMonths", "MonthlyPayment")
SORT_MESSAGE = "sort must be Id, Amount, AnnualRate, TermMonths, or MonthlyPayment, with an optional leading -."
LIST_QUERY_NAMES = ("sort", "page", "pageSize", "after", "Status", "TermMonths", "AmountMin", "AmountMax", "fields", "RequestId")
QUOTE_FIELDS = ("Id", "Amount", "AnnualRate", "TermMonths", "MonthlyPayment", "Status", "TotalPaid")
FIELDS_BLANK_MESSAGE = "fields must name at least one field."
AMOUNT_MIN_MESSAGE = "AmountMin must be a number."
AMOUNT_MAX_MESSAGE = "AmountMax must be a number."
RANGE_MESSAGE = "AmountMin can't be more than AmountMax."


def parse_amount(text):
    """Return the number the caller sent, or None when the text isn't a finite number."""
    try:
        value = float(text)
    except ValueError:
        return None
    return value if math.isfinite(value) else None
STATUS_MESSAGE = "Status must be Open or Accepted."
TERM_MESSAGE = "TermMonths must be a whole number."


def next_address(request, **changes):
    """Build the address of the next page. It keeps every query value the caller sent, except the paging values, which change."""
    kept = [(name, value) for name, value in request.query_params.multi_items() if name not in ("page", "after", "pageSize")]
    return "/loan-quotes?" + urlencode(kept + list(changes.items()))
PAGE_MESSAGE = "page must be a whole number of 1 or more."
PAGE_SIZE_MESSAGE = "pageSize must be a whole number from 1 to 100."
AFTER_BLANK_MESSAGE = "after must be the Id of a quote, not blank."
AFTER_PAGE_MESSAGE = "after can't be used with page. Send only the Next address to move through the list."
AFTER_SORT_MESSAGE = "after works only in Id order. Leave out sort, or use sort=Id."


def view(quote: dict, version: str) -> dict:
    """The quote as a caller sees it. Every version adds TotalPaid, the monthly payment times the number of months."""
    shown = dict(quote)
    shown["TotalPaid"] = round(float(quote["MonthlyPayment"]) * quote["TermMonths"], 2)
    # Version 2 calls the payment PaymentAmount. The stored quote keeps its own name.
    if version == "2":
        shown["PaymentAmount"] = shown.pop("MonthlyPayment")
    return shown


def field_names(version: str) -> tuple:
    """The field names a version shows, for the fields query. Version 2 calls MonthlyPayment PaymentAmount."""
    return tuple("PaymentAmount" if version == "2" and name == "MonthlyPayment" else name for name in QUOTE_FIELDS)


def pick(quote: dict, names):
    """The fields to show for one quote. With no fields asked for (None), the whole quote shows."""
    if names is None:
        return quote
    return {name: quote[name] for name in names}


@app.get("/loan-quotes")
def list_quotes(request: Request):
    # The RequestId comes from the query string. It's optional.
    errors = []
    request_id = read_query_request_id(request, errors)
    if errors:
        return rejected(400, None, errors)
    # sort names the field to order by. A leading - sorts descending. The default is Id.
    sort_value = request.query_params.get("sort", "Id")
    descending = sort_value.startswith("-")
    field = sort_value[1:] if descending else sort_value
    if field not in SORT_FIELDS:
        return rejected(400, request_id, [SORT_MESSAGE])
    # Order by Id first, so ties keep the Id order. Python's sort is stable, so the second sort keeps that order.
    # Each query name must be one the list takes. A name it doesn't know is refused, so a typo can't pass silently.
    for name in request.query_params.keys():
        if name not in LIST_QUERY_NAMES:
            return rejected(400, request_id, [f"{name} is not a query name the list takes."])
    # fields picks which fields each quote shows. Id always comes first, even when the caller leaves it out.
    wanted = None
    if "fields" in request.query_params:
        fields_text = request.query_params["fields"]
        if fields_text.strip() == "":
            return rejected(400, request_id, [FIELDS_BLANK_MESSAGE])
        wanted = ["Id"]
        for name in fields_text.split(","):
            if name not in field_names(request.state.api_version):
                return rejected(400, request_id, [f"{name} is not a field a quote has."])
            if name not in wanted:
                wanted.append(name)
    # Filters keep only the quotes that match. They run before sorting and paging, so TotalCount counts matches only.
    quotes = store.all_quotes()
    if "Status" in request.query_params:
        status = request.query_params["Status"]
        if status not in ("Open", "Accepted"):
            return rejected(400, request_id, [STATUS_MESSAGE])
        quotes = [quote for quote in quotes if quote["Status"] == status]
    if "TermMonths" in request.query_params:
        term_text = request.query_params["TermMonths"]
        if not term_text.isdigit():
            return rejected(400, request_id, [TERM_MESSAGE])
        quotes = [quote for quote in quotes if quote["TermMonths"] == int(term_text)]
    # AmountMin and AmountMax keep the quotes between two amounts, both included. Either one can be left out.
    minimum = maximum = None
    if "AmountMin" in request.query_params:
        minimum = parse_amount(request.query_params["AmountMin"])
        if minimum is None:
            return rejected(400, request_id, [AMOUNT_MIN_MESSAGE])
    if "AmountMax" in request.query_params:
        maximum = parse_amount(request.query_params["AmountMax"])
        if maximum is None:
            return rejected(400, request_id, [AMOUNT_MAX_MESSAGE])
    if minimum is not None and maximum is not None and minimum > maximum:
        return rejected(400, request_id, [RANGE_MESSAGE])
    if minimum is not None:
        quotes = [quote for quote in quotes if quote["Amount"] >= minimum]
    if maximum is not None:
        quotes = [quote for quote in quotes if quote["Amount"] <= maximum]
    by_id = sorted(quotes, key=lambda quote: quote["Id"])
    ordered = sorted(by_id, key=lambda quote: quote[field], reverse=descending)
    # page picks which slice of the sorted list to answer, counting from 1. pageSize says how many quotes a slice holds.
    page_text = request.query_params.get("page", "1")
    page_size_text = request.query_params.get("pageSize", "10")
    if not page_text.isdigit() or int(page_text) < 1:
        return rejected(400, request_id, [PAGE_MESSAGE])
    if not page_size_text.isdigit() or not 1 <= int(page_size_text) <= 100:
        return rejected(400, request_id, [PAGE_SIZE_MESSAGE])
    page = int(page_text)
    page_size = int(page_size_text)
    # after is a cursor: the Id of the last quote the caller saw. It works only in Id order, and it replaces page.
    if "after" in request.query_params:
        after = request.query_params.get("after", "")
        if after.strip() == "":
            return rejected(400, request_id, [AFTER_BLANK_MESSAGE])
        if "page" in request.query_params:
            return rejected(400, request_id, [AFTER_PAGE_MESSAGE])
        if "sort" in request.query_params and sort_value != "Id":
            return rejected(400, request_id, [AFTER_SORT_MESSAGE])
        # Ids are compared as text, which keeps the same order as the Id sort above.
        remaining = [quote for quote in by_id if quote["Id"] > after]
        items = remaining[:page_size]
        next_link = None
        if len(remaining) > page_size:
            next_link = next_address(request, after=items[-1]["Id"], pageSize=page_size)
        return cached_answer(request, envelope(request_id, Quotes=[pick(view(quote, request.state.api_version), wanted) for quote in items], Page=None, PageSize=page_size, TotalCount=len(ordered), Next=next_link))
    # Skip the quotes on the earlier pages, then take one page's worth. A page past the end is empty.
    start = (page - 1) * page_size
    items = ordered[start:start + page_size]
    # Next is the address of the page after this one, or null when this is the last page. It keeps the sort and the page size.
    next_link = None
    if start + page_size < len(ordered):
        next_link = next_address(request, page=page + 1, pageSize=page_size)
    return cached_answer(request, envelope(request_id, Quotes=[pick(view(quote, request.state.api_version), wanted) for quote in items], Page=page, PageSize=page_size, TotalCount=len(ordered), Next=next_link))


@app.get("/loan-quotes/{quote_id}")
def get_quote(quote_id: str, request: Request):
    # A GET has no body, so the RequestId comes from the query string. It's optional.
    errors = []
    request_id = read_query_request_id(request, errors)
    if errors:
        return rejected(400, None, errors)
    # Look up the quote by its Id. None means the store doesn't hold it.
    quote = store.find(quote_id)
    if quote is None:
        return rejected(404, request_id, [f"No quote has the Id {quote_id}."])
    # Answer 200 OK with the quote.
    tag = quote_etag(quote, request.state.api_version)
    headers = {**CACHE_HEADERS, "ETag": tag}
    # If the client's copy has this ETag, nothing has changed. Answer 304 with no body.
    if request.headers.get("if-none-match") == tag:
        return Response(status_code=304, headers=headers)
    return JSONResponse(envelope(request_id, **view(quote, request.state.api_version)), headers=headers)


# The accept time of each accepted quote. It is kept apart from the quote, so the quote answer keeps its fields.
ACCEPTED_AT: dict[str, str] = {}


@app.put("/loan-quotes/{quote_id}")
async def change_quote(quote_id: str, request: Request):
    # Read the body, as the create route does.
    body, error = await read_body(request)
    if error is not None:
        return error
    # Check the optional RequestId.
    errors = []
    request_id = read_request_id(body, errors)
    if errors:
        return rejected(400, None, errors)
    # The quote must exist before it can be changed.
    quote = store.find(quote_id)
    if quote is None:
        return rejected(404, request_id, [f"No quote has the Id {quote_id}."])
    # An accepted quote can't be changed.
    if quote["Status"] == "Accepted":
        return rejected(409, request_id, ["An accepted quote can't be changed."])
    # A PUT replaces all three terms, so each one must be present and a number.
    errors = check_terms(body, required=True)
    if not errors:
        errors = validate_terms(body["Amount"], body["AnnualRate"], body["TermMonths"])
    if errors:
        return rejected(400, request_id, errors)
    # Work out the payment for the new terms, and replace the quote. The status is kept.
    payment = monthly_payment(body["Amount"], body["AnnualRate"], body["TermMonths"])
    changed = store.replace(quote_id, body["Amount"], body["AnnualRate"], body["TermMonths"], float(payment))
    # Answer 200 OK with the changed quote.
    return JSONResponse(envelope(request_id, **view(changed, request.state.api_version)))


@app.patch("/loan-quotes/{quote_id}")
async def change_quote_fields(quote_id: str, request: Request):
    # A PATCH changes only the terms it names. The terms it leaves out keep their current values.
    body, error = await read_body(request)
    if error is not None:
        return error
    errors = []
    request_id = read_request_id(body, errors)
    if errors:
        return rejected(400, None, errors)
    quote = store.find(quote_id)
    if quote is None:
        return rejected(404, request_id, [f"No quote has the Id {quote_id}."])
    if quote["Status"] == "Accepted":
        return rejected(409, request_id, ["An accepted quote can't be changed."])
    errors = check_terms(body, required=False)
    if errors:
        return rejected(400, request_id, errors)
    amount = body.get("Amount", quote["Amount"])
    annual_rate = body.get("AnnualRate", quote["AnnualRate"])
    term_months = body.get("TermMonths", quote["TermMonths"])
    errors = validate_terms(amount, annual_rate, term_months)
    if errors:
        return rejected(400, request_id, errors)
    payment = monthly_payment(amount, annual_rate, term_months)
    changed = store.replace(quote_id, amount, annual_rate, term_months, float(payment))
    return JSONResponse(envelope(request_id, **view(changed, request.state.api_version)))


@app.delete("/loan-quotes/{quote_id}")
def delete_quote(quote_id: str, request: Request):
    # A DELETE has no body, so the RequestId comes from the query string. It's optional.
    errors = []
    request_id = read_query_request_id(request, errors)
    if errors:
        return rejected(400, None, errors)
    # Remove the quote. remove returns False when the store didn't hold it.
    if not store.remove(quote_id):
        return rejected(404, request_id, [f"No quote has the Id {quote_id}."])
    # A 204 has no body, so the RequestId goes in a header, and only when the request sent one.
    headers = {} if request_id is None else {"RequestId": request_id}
    # Answer 204 No Content.
    return Response(status_code=204, headers=headers)


@app.get("/loan-quotes/{quote_id}/acceptance")
def get_acceptance(quote_id: str, request: Request):
    # Answers with the accept time. A quote that was never accepted has no acceptance to read, so it answers 404.
    errors = []
    request_id = read_query_request_id(request, errors)
    if errors:
        return rejected(400, None, errors)
    stamp = ACCEPTED_AT.get(quote_id)
    if store.find(quote_id) is None or stamp is None:
        return rejected(404, request_id, ["No quote has been accepted with that Id."])
    return JSONResponse(envelope(request_id, QuoteId=quote_id, AcceptedAt=stamp))


@app.post("/loan-quotes/{quote_id}/acceptance")
async def accept_quote(quote_id: str, request: Request):
    # The body is optional. Read it only when the request sent one.
    body = {}
    if (await request.body()).strip():
        body, error = await read_body(request)
        if error is not None:
            return error
    # Check the optional RequestId.
    errors = []
    request_id = read_request_id(body, errors)
    if errors:
        return rejected(400, None, errors)
    # An Idempotency-Key that was used for this accept before gets the saved answer back. This runs before the checks below, so a retry never fails them.
    key = request.headers.get("idempotency-key")
    if key is not None:
        if key.strip() == "":
            return rejected(400, request_id, ["Idempotency-Key must be text that isn't blank."])
        saved = SAVED_ANSWERS.get(accept_key(quote_id, key))
        if saved is not None:
            return JSONResponse(saved["Body"], status_code=saved["Status"], headers=saved["Headers"])
    # The quote must exist.
    quote = store.find(quote_id)
    if quote is None:
        return rejected(404, request_id, [f"No quote has the Id {quote_id}."])
    # If the client sent If-Match, it must hold the quote's current ETag. A changed quote answers 412 and accepts nothing.
    tag = request.headers.get("if-match")
    if tag is not None and tag != quote_etag(quote, request.state.api_version):
        return rejected(412, request_id, ["The quote has changed since you last read it."])
    # A quote can only be accepted once.
    if quote["Status"] == "Accepted":
        return rejected(409, request_id, ["This quote has already been accepted."])
    # Accept the quote, and answer 200 OK with the accepted quote.
    accepted = store.accept(quote_id)
    ACCEPTED_AT[quote_id] = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    # An accept changes the quote, so its answer must not be reused from a cache.
    answer_body = envelope(request_id, **view(accepted, request.state.api_version))
    headers = {"Cache-Control": "no-cache"}
    if key is not None:
        SAVED_ANSWERS[accept_key(quote_id, key)] = {"Status": 200, "Headers": headers, "Body": answer_body}
    return JSONResponse(answer_body, headers=headers)


if __name__ == "__main__":
    uvicorn.run(app, host="localhost", port=5000)
