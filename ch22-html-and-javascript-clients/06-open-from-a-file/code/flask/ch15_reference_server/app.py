"""The Flask host for the loan calculator, in Python. This step reads the address from the environment.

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

import os
from flask import send_from_directory

app = Flask(__name__, static_folder=None)

# A page opened from a file calls this host from another origin. Every answer says which methods and headers are accepted,
# and Flask's own answer to an OPTIONS request gets the same headers.
@app.after_request
def allow_page_from_file(response):
    response.headers["Access-Control-Allow-Origin"] = "*"
    response.headers["Access-Control-Allow-Methods"] = "GET, POST, OPTIONS"
    response.headers["Access-Control-Allow-Headers"] = "Content-Type"
    return response

# The page in the static folder: index.html at / and its scripts under /static.
STATIC_DIR = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "static")


@app.get("/static/<path:filename>")
def static_file(filename):
    return send_from_directory(STATIC_DIR, filename)

# The title, version and description become the top of the page at /docs.
app.config.update(
    API_TITLE="Loan Calculator",
    API_VERSION="1.0",
    OPENAPI_VERSION="3.1.0",
    API_DESCRIPTION="Quotes for loans. Each quote has an Id, and you use that Id in its address.",
    OPENAPI_URL_PREFIX="/",
    OPENAPI_SWAGGER_UI_PATH="/docs",
    OPENAPI_SWAGGER_UI_URL="https://cdn.jsdelivr.net/npm/swagger-ui-dist/",
)
api = Api(app)

# flask-smorest describes only the routes on blueprints, so every route in this host lives on one of these two.
host = Blueprint("host", __name__, description="Ping, Test, and the start page.")
loan_quotes = Blueprint("loan-quotes", __name__, description="Read and create loan quotes.")

# A response that is text is 200 with this content type. The example bodies below are what the Swagger page shows.
TEST_BODY = {"requestBody": {"required": True, "content": {"application/json": {"example": {"RequestId": "lesson-1"}}}}}
ERROR_SCHEMA = {"application/json": {"example": {"Success": False, "Errors": ["RequestId is required."]}}}
QUOTE_EXAMPLE = {"Success": True, "Errors": [], "Id": "7c9e6679-7425-40de-944b-e07fc1f90ae7", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12, "MonthlyPayment": 860.66, "TotalPaid": 10327.92, "Status": "Open"}
CREATE_EXAMPLE = {"RequestId": "lesson-1", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}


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


@host.route("/", methods=["GET"])
@host.doc(summary="The start page", responses={200: {"description": "A line of text that says to try the ping address."}})
def start_page():
    return send_from_directory(STATIC_DIR, "index.html")




@host.route("/ping", methods=["GET"])
@host.doc(summary="Check that the calculator is online", responses={200: {"description": "One line of text with the time and the name of the API.", "content": {"text/plain": {"schema": {"type": "string"}}}}})
def ping():
    stamp = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    return Response(f"{stamp} - Loan Calculator is online", mimetype="text/plain")


@host.route("/test", methods=["POST"])
@host.doc(summary="Send a RequestId in a JSON body and get it back", **TEST_BODY, responses={200: {"description": "The same RequestId, as a successful answer."}, 400: {"description": "The body isn't a JSON object, or the RequestId is missing.", "content": ERROR_SCHEMA}, 415: {"description": "The Content-Type isn't application/json.", "content": ERROR_SCHEMA}})
def test():
    body, error = read_body()
    if error is not None:
        return error
    return test_answer(body.get("RequestId"))


@host.route("/test/<request_id>", methods=["GET"])
@host.doc(summary="Send a RequestId in the address and get it back", responses={200: {"description": "The same RequestId, as a successful answer."}, 400: {"description": "The RequestId is blank.", "content": ERROR_SCHEMA}})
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


@loan_quotes.route("/loan-quotes/<quote_id>", methods=["GET"])
@loan_quotes.doc(summary="Read one loan quote", responses={200: {"description": "The quote.", "content": {"application/json": {"example": QUOTE_EXAMPLE}}}, 400: {"description": "The RequestId in the query string is blank.", "content": ERROR_SCHEMA}, 404: {"description": "No quote has that Id.", "content": ERROR_SCHEMA}})
def get_quote(quote_id: str):
    errors = []
    request_id = read_query_request_id(errors)
    if errors:
        return rejected(400, None, errors)
    quote = store.find(quote_id)
    if quote is None:
        return rejected(404, request_id, [f"No quote has the Id {quote_id}."])
    return json_response(envelope(request_id, **view(quote)))


@loan_quotes.route("/loan-quotes", methods=["POST"])
@loan_quotes.doc(summary="Create a loan quote", requestBody={"required": True, "content": {"application/json": {"example": CREATE_EXAMPLE}}}, responses={201: {"description": "The new quote. The Location header holds its address.", "content": {"application/json": {"example": QUOTE_EXAMPLE}}}, 400: {"description": "A loan term is missing or outside its limits. Each problem is listed in Errors.", "content": ERROR_SCHEMA}, 415: {"description": "The Content-Type isn't application/json.", "content": ERROR_SCHEMA}})
def create_quote():
    body, error = read_body()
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
    return Response(json.dumps(envelope(request_id, **view(quote))), status=201, mimetype="application/json", headers=headers)


# The blueprints join the app after their routes are defined, so the description sees all of them.
api.register_blueprint(host)
api.register_blueprint(loan_quotes)


# flask-smorest serves the page at /docs. The other two addresses send a browser on to it, so there is one page to keep.
@app.get("/docs/")
@app.get("/docs/index.html")
def docs_redirect():
    return redirect("/docs", code=301)


# PORT and HOST come from the environment on a real server. Without them, the host uses localhost and port 5000.
if __name__ == "__main__":
    app.run(host=os.environ.get("HOST", "localhost"), port=int(os.environ.get("PORT", "5000")))
