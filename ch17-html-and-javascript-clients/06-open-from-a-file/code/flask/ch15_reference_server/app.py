"""The Flask host for the loan calculator. This step reads the address from the environment, for a real server.

Start it from your project folder with `python -m ch15_reference_server.app`.
It listens on http://localhost:5000.
"""
import json
import os
from datetime import datetime, timezone

from flask import Flask, Response, redirect, request, send_from_directory
from flask_smorest import Api, Blueprint

from loancalculator.payment import monthly_payment
from loancalculator.validation import validate_terms

from ch15_reference_server import store

app = Flask(__name__, static_folder=None)

# The page in the static folder: index.html at / and its scripts under /static.
STATIC_DIR = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "static")


# A page opened from a file calls this host from another origin. Every answer says which methods and headers are accepted,
# and Flask's own answer to an OPTIONS request gets the same headers.
@app.after_request
def allow_page_from_file(response):
    response.headers["Access-Control-Allow-Origin"] = "*"
    response.headers["Access-Control-Allow-Methods"] = "GET, POST, OPTIONS"
    response.headers["Access-Control-Allow-Headers"] = "Content-Type"
    return response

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
    return send_from_directory(STATIC_DIR, "index.html")


@app.get("/static/<path:filename>")
def static_file(filename):
    return send_from_directory(STATIC_DIR, filename)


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
