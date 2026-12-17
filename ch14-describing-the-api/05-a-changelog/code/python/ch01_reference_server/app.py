"""The reference server for the loan calculator in Python, built on FastAPI.

Start it from your project folder with `python -m ch01_reference_server.app`.
It listens on http://localhost:5000.
"""
import hashlib
import json
import math
import time
from datetime import datetime, timezone

import uvicorn
from fastapi import FastAPI, Request, Response
from fastapi.openapi.docs import get_swagger_ui_html
from fastapi.openapi.utils import get_openapi
from fastapi.responses import JSONResponse, PlainTextResponse
from loancalculator.payment import monthly_payment
from loancalculator.validation import validate_terms
from ch01_reference_server import store

# Answers already given for an Idempotency-Key. A retried request gets the saved answer, not a second quote.
IDEMPOTENCY: dict[str, dict] = {}

# Creates are limited to 20 in any 60-second window. Retried requests with a saved answer don't count.
CREATE_LIMIT = 20
CREATE_WINDOW_SECONDS = 60
CREATE_TIMES: list[float] = []


def seconds_until_create_allowed() -> int:
    now = time.monotonic()
    while CREATE_TIMES and now - CREATE_TIMES[0] >= CREATE_WINDOW_SECONDS:
        CREATE_TIMES.pop(0)
    if len(CREATE_TIMES) < CREATE_LIMIT:
        return 0
    return max(1, math.ceil(CREATE_WINDOW_SECONDS - (now - CREATE_TIMES[0])))


def replay_answer(key: str, fingerprint: str):
    saved = IDEMPOTENCY.get(key)
    if saved is None:
        return None
    if saved["fingerprint"] != fingerprint:
        return rejected(422, None, ["This Idempotency-Key was used with a different request."])
    return JSONResponse(saved["answer"], status_code=saved["status"], headers=saved["headers"])

# Without this setting, GET /test/ would redirect to /test. With it, a missing value gets a 404.
app = FastAPI(title="Loan Calculator", version="1.0", description="Quotes for loans. Each quote has an Id, and you use that Id in its address.", redirect_slashes=False)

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


# FastAPI serves its Swagger UI page at /docs. With redirect_slashes off, /docs/ needs its own answer, so it gets the same page.
@app.get("/docs/", include_in_schema=False)
@app.get("/docs/index.html", include_in_schema=False)
def docs_with_slash():
    return get_swagger_ui_html(openapi_url="/openapi.json", title="Loan Calculator")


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
    request_id = body.get("RequestId")
    if not (isinstance(request_id, str) and request_id.strip()):
        return rejected(400, None, ["RequestId is required."])
    errors = check_terms_present(body)
    if not errors:
        errors = validate_terms(body["Amount"], body["AnnualRate"], body["TermMonths"])
    if errors:
        return rejected(400, request_id, errors)
    payment = monthly_payment(body["Amount"], body["AnnualRate"], body["TermMonths"])
    return JSONResponse({"RequestId": request_id, "Success": True, "Errors": [], "MonthlyPayment": float(payment)})


def version_of(request: Request) -> str:
    """The version a request asks for: the version in the URL, else the Api-Version header, else 1."""
    if request.url.path.startswith("/v2/"):
        return "2"
    return request.headers.get("api-version", "1")


def for_version(quote: dict, version: str) -> dict:
    """Version 2 calls MonthlyPayment by the name Payment. Version 1 keeps the name it always had."""
    if version != "2" or "MonthlyPayment" not in quote:
        return quote
    renamed = dict(quote)
    renamed["Payment"] = renamed.pop("MonthlyPayment")
    return renamed


# The loan quote endpoints. The quotes live in the store, so they last only as long as the server runs.

def envelope(request_id, **data) -> dict:
    """The response base comes first, then the answer's own data."""
    return {"RequestId": request_id, "Success": True, "Errors": [], **data}


def with_total(quote: dict) -> dict:
    """Adds TotalPaid, the monthly payment times the number of months. A caller that doesn't read the field doesn't notice it."""
    return {**quote, "TotalPaid": round(quote["MonthlyPayment"] * quote["TermMonths"], 2)}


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
    """Reads a JSON object with a RequestId. Returns (body, None), or (None, the error answer)."""
    if not is_json(request):
        return None, unsupported_type()
    try:
        body = json.loads(await request.body())
    except ValueError:
        return None, rejected(400, None, ["The body must be valid JSON."])
    if not isinstance(body, dict):
        return None, rejected(400, None, ["The body must be a JSON object."])
    request_id = body.get("RequestId")
    if not (isinstance(request_id, str) and request_id.strip()):
        return None, rejected(400, None, ["RequestId is required."])
    return body, None


from urllib.parse import urlencode

SORTABLE = ["Id", "Amount", "AnnualRate", "TermMonths", "MonthlyPayment"]
SORT_MESSAGE = "sort must be Id, Amount, AnnualRate, TermMonths or MonthlyPayment, with a - in front to reverse the order."
DEFAULT_PAGE_SIZE = 10
MAX_PAGE_SIZE = 100

ALLOWED_QUERY = {"page", "pageSize", "sort", "after", "fields", "Status", "TermMonths", "minAmount", "maxAmount", "minMonthlyPayment", "maxMonthlyPayment"}


def parse_positive(text, name, default, maximum=None):
    # Returns the number and any errors. An empty value means the default.
    if text is None or text == "":
        return default, []
    if not text.isdigit() or int(text) < 1:
        return None, [f"{name} must be a whole number of 1 or more."]
    value = int(text)
    if maximum is not None and value > maximum:
        return None, [f"{name} must be {maximum} or less."]
    return value, []


def sort_quotes(quotes, text):
    # Returns the quotes in the order asked for, or None when the field isn't one we can sort by.
    # Sorting by Id first means quotes with the same value keep their Id order.
    if not text:
        return quotes
    descending = text.startswith("-")
    field = text[1:] if descending else text
    if field not in SORTABLE:
        return None
    by_id = sorted(quotes, key=lambda quote: quote["Id"])
    return sorted(by_id, key=lambda quote: quote[field], reverse=descending)


def parse_number(text, name, errors):
    try:
        return float(text)
    except ValueError:
        errors.append(f"{name} must be a number.")
        return None


def range_filter(quotes, query, field, low_name, high_name, errors):
    low = query.get(low_name)
    high = query.get(high_name)
    low_value = parse_number(low, low_name, errors) if low is not None else None
    high_value = parse_number(high, high_name, errors) if high is not None else None
    if low_value is not None and high_value is not None and low_value > high_value:
        errors.append(f"{low_name} can't be more than {high_name}.")
    if low_value is not None:
        quotes = [quote for quote in quotes if quote[field] >= low_value]
    if high_value is not None:
        quotes = [quote for quote in quotes if quote[field] <= high_value]
    return quotes


def filter_quotes(quotes, query):
    # Each filter keeps only the quotes that match it. A filter with a value that breaks its rule adds an error.
    errors = []
    status = query.get("Status")
    if status is not None:
        quotes = [quote for quote in quotes if quote["Status"] == status]
    term = query.get("TermMonths")
    if term is not None:
        if term.isdigit():
            quotes = [quote for quote in quotes if quote["TermMonths"] == int(term)]
        else:
            errors.append("TermMonths must be a whole number.")
    quotes = range_filter(quotes, query, "Amount", "minAmount", "maxAmount", errors)
    quotes = range_filter(quotes, query, "MonthlyPayment", "minMonthlyPayment", "maxMonthlyPayment", errors)
    return quotes, errors


def next_page_link(query, page):
    # The next page keeps every other query value the caller sent, and sets page last.
    pairs = [(name, value) for name, value in query.multi_items() if name != "page"]
    pairs.append(("page", str(page)))
    return "/loan-quotes?" + urlencode(pairs)


FIELDS = ["Id", "Amount", "AnnualRate", "TermMonths", "MonthlyPayment", "Status"]


def shape(quotes, requested):
    # Each quote with only the requested fields. Id is always included.
    if not requested:
        return quotes
    names = ["Id"] + [name for name in requested if name != "Id"]
    return [{name: quote[name] for name in names} for quote in quotes]


def cached_answer(request: Request, payload: dict, extra_headers: dict | None = None) -> Response:
    # The ETag is a fingerprint of the whole answer, so any change to the list changes it.
    body = json.dumps(payload).encode("utf-8")
    tag = '"' + hashlib.sha256(body).hexdigest()[:16] + '"'
    headers = {"Cache-Control": "max-age=60", "ETag": tag, **(extra_headers or {})}
    if request.headers.get("if-none-match") == tag:
        return Response(status_code=304, headers=headers)
    return Response(content=body, media_type="application/json", headers=headers)


# The versions this server answers. Version 1 is the only one so far.
SUPPORTED_VERSIONS = ["1", "2"]


def version_problem(request: Request):
    """Returns an error answer when the Api-Version header asks for a version this server doesn't have, or None when the request is fine."""
    header = request.headers.get("api-version")
    if header is not None and header not in SUPPORTED_VERSIONS:
        return rejected(400, None, ["Api-Version must be 1 or 2."])
    path = request.url.path
    url_version = "2" if path.startswith("/v2/") else "1" if path.startswith("/v1/") else None
    if url_version is not None and header is not None and header != url_version:
        return rejected(400, None, ["The version in the URL and the Api-Version header must match."])
    return None


@app.get("/v2/loan-quotes")
@app.get("/v1/loan-quotes")
@app.get("/loan-quotes")
def list_quotes(request: Request):
    problem = version_problem(request)
    if problem is not None:
        return problem
    version = version_of(request)
    query = request.query_params
    unknown = [name for name in query.keys() if name not in ALLOWED_QUERY]
    if unknown:
        return rejected(400, None, [f"Unknown query parameter: {name}." for name in unknown])
    page_size, size_errors = parse_positive(query.get("pageSize"), "pageSize", DEFAULT_PAGE_SIZE, MAX_PAGE_SIZE)
    quotes, filter_errors = filter_quotes(store.all_quotes(), query)
    sorted_quotes = sort_quotes(quotes, query.get("sort"))
    requested = [name for name in query.get("fields", "").split(",") if name]
    field_errors = [f"fields has an unknown name: {name}." for name in requested if name not in FIELDS]
    errors = size_errors + filter_errors + field_errors + ([] if sorted_quotes is not None else [SORT_MESSAGE])
    if errors:
        return rejected(400, None, errors)
    if "after" in query:
        if "page" in query:
            return rejected(400, None, ["Send either page or after, not both."])
        after = query["after"]
        start = 0
        if after:
            ids = [quote["Id"] for quote in sorted_quotes]
            if after not in ids:
                return rejected(400, None, ["after must be the Id of a quote on the list."])
            start = ids.index(after) + 1
        items = sorted_quotes[start:start + page_size]
        next_cursor = items[-1]["Id"] if start + page_size < len(sorted_quotes) and items else None
        return cached_answer(request, envelope(None, Quotes=[for_version(quote, version) for quote in shape(items, requested)], PageSize=page_size, TotalCount=len(sorted_quotes), NextCursor=next_cursor))
    page, page_errors = parse_positive(query.get("page"), "page", 1)
    if page_errors:
        return rejected(400, None, page_errors)
    start = (page - 1) * page_size
    last_page = max(1, (len(sorted_quotes) + page_size - 1) // page_size)
    next_link = next_page_link(query, page + 1) if page < last_page else None
    headers = {"Link": f'<{next_link}>; rel="next"'} if next_link else {}
    return cached_answer(
        request,
        envelope(None, Quotes=[for_version(quote, version) for quote in shape(sorted_quotes[start:start + page_size], requested)], Page=page, PageSize=page_size, TotalCount=len(sorted_quotes), Next=next_link),
        headers,
    )
QUOTE_EXAMPLE = {"RequestId": None, "Success": True, "Errors": [], "Id": "7c9e6679-7425-40de-944b-e07fc1f90ae7", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12, "MonthlyPayment": 860.66, "TotalPaid": 10327.92, "Status": "Open"}
CREATE_EXAMPLE = {"RequestId": "lesson-1", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}
CREATE_DOCS = {
    "status_code": 201,
    "responses": {201: {"description": "The quote was created. The Location header holds its address.", "content": {"application/json": {"example": QUOTE_EXAMPLE}}}},
    "openapi_extra": {"requestBody": {"required": True, "content": {"application/json": {"example": CREATE_EXAMPLE}}}},
}


@app.post("/v2/loan-quotes", **CREATE_DOCS)
@app.post("/v1/loan-quotes", **CREATE_DOCS)
@app.post("/loan-quotes", **CREATE_DOCS)
async def create_quote(request: Request):
    problem = version_problem(request)
    if problem is not None:
        return problem
    version = version_of(request)
    body, error = await read_body(request)
    if error is not None:
        return error
    request_id = body["RequestId"]
    errors = check_terms(body, required=True)
    if errors:
        return rejected(400, request_id, errors)
    errors = validate_terms(body["Amount"], body["AnnualRate"], body["TermMonths"])
    if errors:
        return rejected(422, request_id, errors)
    key = request.headers.get("idempotency-key")
    fingerprint = json.dumps([body["Amount"], body["AnnualRate"], body["TermMonths"], version])
    if key is not None:
        saved = replay_answer(key, fingerprint)
        if saved is not None:
            return saved
    wait = seconds_until_create_allowed()
    if wait > 0:
        limited = rejected(429, request_id, ["Too many quotes were created recently. Wait for the Retry-After time, then try again."])
        limited.headers["Retry-After"] = str(wait)
        return limited
    payment = float(monthly_payment(body["Amount"], body["AnnualRate"], body["TermMonths"]))
    quote = store.add(body["Amount"], body["AnnualRate"], body["TermMonths"], payment)
    CREATE_TIMES.append(time.monotonic())
    answer = envelope(request_id, **for_version(with_total(quote), version))
    headers = {"Location": f"/loan-quotes/{quote['Id']}"}
    if key is not None:
        IDEMPOTENCY[key] = {"answer": answer, "status": 201, "headers": headers, "fingerprint": fingerprint}
    return JSONResponse(answer, status_code=201, headers=headers)

def quote_etag(quote: dict) -> str:
    # The fields that make up the quote, written the same way in every language, so the ETag matches across the three servers.
    text = "|".join([quote["Id"], f"{quote['Amount']:.2f}", f"{quote['AnnualRate']:.4f}", str(quote["TermMonths"]), f"{quote['MonthlyPayment']:.2f}", quote["Status"]])
    return '"' + hashlib.sha256(text.encode("utf-8")).hexdigest()[:16] + '"'


# What the description says a read-one answer can be. FastAPI builds the description from these declarations.
QUOTE_RESPONSES = {
    200: {"description": "The quote.", "content": {"application/json": {"example": QUOTE_EXAMPLE}}},
    404: {"description": "No quote has that Id."},
}


@app.get("/v2/loan-quotes/{quote_id}", summary="Read one loan quote", responses=QUOTE_RESPONSES)
@app.get("/v1/loan-quotes/{quote_id}", summary="Read one loan quote", responses=QUOTE_RESPONSES)
@app.get("/loan-quotes/{quote_id}", summary="Read one loan quote", responses=QUOTE_RESPONSES)
def get_quote(quote_id: str, request: Request):
    problem = version_problem(request)
    if problem is not None:
        return problem
    version = version_of(request)
    quote = store.find(quote_id)
    if quote is None:
        return rejected(404, None, ["No quote has that Id."])
    tag = quote_etag(quote)
    headers = {"Cache-Control": "max-age=60", "ETag": tag, "Vary": "Api-Version"}
    if request.headers.get("if-none-match") == tag:
        return Response(status_code=304, headers=headers)
    return JSONResponse(envelope(None, **for_version(with_total(quote), version)), headers=headers)

async def change_quote(request: Request, quote_id: str, replacing: bool):
    body, error = await read_body(request)
    if error is not None:
        return error
    request_id = body["RequestId"]
    quote = store.find(quote_id)
    if quote is None:
        return rejected(404, request_id, ["No quote has that Id."])
    if quote["Status"] == "Accepted":
        return rejected(409, request_id, ["The quote has been accepted, so its terms can't change."])
    errors = check_terms(body, required=replacing)
    if errors:
        return rejected(400, request_id, errors)
    amount = body.get("Amount", quote["Amount"])
    annual_rate = body.get("AnnualRate", quote["AnnualRate"])
    term_months = body.get("TermMonths", quote["TermMonths"])
    errors = validate_terms(amount, annual_rate, term_months)
    if errors:
        return rejected(422, request_id, errors)
    payment = float(monthly_payment(amount, annual_rate, term_months))
    updated = store.replace(quote_id, amount, annual_rate, term_months, payment)
    return JSONResponse(envelope(request_id, **for_version(with_total(updated), version_of(request))))


@app.put("/loan-quotes/{quote_id}")
async def replace_quote(quote_id: str, request: Request):
    return await change_quote(request, quote_id, replacing=True)


@app.patch("/loan-quotes/{quote_id}")
async def change_quote_fields(quote_id: str, request: Request):
    return await change_quote(request, quote_id, replacing=False)

@app.delete("/loan-quotes/{quote_id}")
def delete_quote(quote_id: str):
    if not store.remove(quote_id):
        return rejected(404, None, ["No quote has that Id."])
    return Response(status_code=204)

@app.post("/loan-quotes/{quote_id}/acceptance")
async def accept_quote(quote_id: str, request: Request):
    body, error = await read_body(request)
    if error is not None:
        return error
    request_id = body["RequestId"]
    key = request.headers.get("idempotency-key")
    fingerprint = f"accept:{quote_id}"
    if key is not None:
        saved = replay_answer(key, fingerprint)
        if saved is not None:
            return saved
    quote = store.find(quote_id)
    if quote is None:
        return rejected(404, request_id, ["No quote has that Id."])
    tag = request.headers.get("if-match")
    if tag is not None and tag != quote_etag(quote):
        return rejected(412, request_id, ["The quote has changed since you last read it."])
    if store.accepted_at(quote_id) is not None:
        return rejected(409, request_id, ["The quote has already been accepted."])
    stamp = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    store.accept(quote_id, stamp)
    answer = envelope(request_id, QuoteId=quote_id, AcceptedAt=stamp)
    headers = {"Location": f"/loan-quotes/{quote_id}/acceptance"}
    if key is not None:
        IDEMPOTENCY[key] = {"answer": answer, "status": 201, "headers": headers, "fingerprint": fingerprint}
    return JSONResponse(answer, status_code=201, headers=headers)


@app.get("/loan-quotes/{quote_id}/acceptance")
def get_acceptance(quote_id: str):
    stamp = store.accepted_at(quote_id)
    if stamp is None:
        return rejected(404, None, ["No quote has been accepted with that Id."])
    return JSONResponse(envelope(None, QuoteId=quote_id, AcceptedAt=stamp))


if __name__ == "__main__":
    uvicorn.run(app, host="localhost", port=5000)
