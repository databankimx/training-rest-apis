# Complete Files for Deploying the Flask Host

~~~paths
@all
Copy the files below into your project. Each file is complete, so it replaces the copy you have from an earlier lesson.
### `tests\test.py`

```python
"""Automatic checks for this step. The server must already be running; BASE_URL sets its address."""
import json
import os
import urllib.error
import urllib.request

BASE = os.environ.get("BASE_URL", "http://localhost:5000")

# The seed quote the store holds when the server starts.
SEED_ID = "7c9e6679-7425-40de-944b-e07fc1f90ae7"


def send(method, path, body=None, content_type="application/json"):
    """Send one request. Returns (status, content type, text, headers)."""
    data = None
    headers = {}
    if body is not None:
        data = body.encode("utf-8") if isinstance(body, str) else json.dumps(body).encode("utf-8")
        headers["Content-Type"] = content_type
    request = urllib.request.Request(f"{BASE}{path}", data=data, method=method, headers=headers)
    try:
        with urllib.request.urlopen(request, timeout=5) as response:
            return response.status, response.headers.get("Content-Type", ""), response.read().decode("utf-8"), response.headers
    except urllib.error.HTTPError as error:
        return error.code, error.headers.get("Content-Type", ""), error.read().decode("utf-8"), error.headers


def as_json(text):
    return json.loads(text)


def test_ping_answers_with_plain_text_and_the_online_message():
    status, kind, text, _ = send("GET", "/ping")
    assert status == 200
    assert "text/plain" in kind
    assert text.endswith(" - Loan Calculator is online")


def test_post_test_sends_the_request_id_back():
    status, _, text, _ = send("POST", "/test", {"RequestId": "123ABC"})
    assert status == 200
    assert as_json(text) == {"RequestId": "123ABC", "Success": True, "Errors": []}


def test_post_test_refuses_a_body_that_is_not_json_with_415():
    status, _, text, _ = send("POST", "/test", "RequestId=123", content_type="text/plain")
    assert status == 415
    assert as_json(text)["Success"] is False


def test_post_test_refuses_a_missing_request_id_with_400():
    status, _, text, _ = send("POST", "/test", {})
    assert status == 400
    assert as_json(text)["Errors"] == ["RequestId is required."]


def test_get_test_by_url_sends_the_request_id_back():
    status, _, text, _ = send("GET", "/test/xyz789")
    assert status == 200
    assert as_json(text) == {"RequestId": "xyz789", "Success": True, "Errors": []}


def test_get_one_quote_returns_the_seed_quote_with_total_paid():
    status, _, text, _ = send("GET", f"/loan-quotes/{SEED_ID}")
    quote = as_json(text)
    assert status == 200
    assert quote["Id"] == SEED_ID
    assert quote["Amount"] == 10000
    assert abs(quote["AnnualRate"] - 0.06) < 1e-9
    assert quote["TermMonths"] == 12
    assert abs(quote["MonthlyPayment"] - 860.66) < 0.005
    assert quote["Status"] == "Open"
    assert abs(quote["TotalPaid"] - 10327.92) < 0.005
    assert quote["Success"] is True


def test_get_one_quote_echoes_a_request_id_from_the_query_string():
    _, _, text, _ = send("GET", f"/loan-quotes/{SEED_ID}?RequestId=abc")
    assert as_json(text)["RequestId"] == "abc"


def test_get_one_quote_refuses_a_blank_request_id_with_400():
    status, _, text, _ = send("GET", f"/loan-quotes/{SEED_ID}?RequestId=%20")
    assert status == 400
    assert as_json(text)["Errors"] == ["RequestId must be text that isn't blank."]


def test_get_one_quote_answers_404_for_an_unknown_id():
    status, _, text, _ = send("GET", "/loan-quotes/no-such-id")
    assert status == 404
    assert as_json(text)["Errors"] == ["No quote has the Id no-such-id."]


def test_post_loan_quotes_creates_a_quote_with_201_and_a_location():
    status, _, text, headers = send("POST", "/loan-quotes", {"RequestId": "make-1", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12})
    quote = as_json(text)
    assert status == 201
    assert headers["Location"].startswith("/loan-quotes/")
    assert quote["RequestId"] == "make-1"
    assert quote["Status"] == "Open"
    assert abs(quote["MonthlyPayment"] - 860.66) < 0.005
    assert abs(quote["TotalPaid"] - 10327.92) < 0.005


def test_the_quote_from_post_can_be_read_back_with_get():
    _, _, text, _ = send("POST", "/loan-quotes", {"Amount": 5000, "AnnualRate": 0.05, "TermMonths": 24})
    created = as_json(text)
    status, _, read_text, _ = send("GET", f"/loan-quotes/{created['Id']}")
    assert status == 200
    assert as_json(read_text)["Amount"] == 5000


def test_post_loan_quotes_refuses_a_body_that_is_not_json_with_415():
    status, _, _, _ = send("POST", "/loan-quotes", "Amount=1", content_type="text/plain")
    assert status == 415


def test_post_loan_quotes_refuses_broken_json_with_400():
    status, _, text, _ = send("POST", "/loan-quotes", "{ broken")
    assert status == 400
    assert as_json(text)["Errors"] == ["The body must be valid JSON."]


def test_post_loan_quotes_refuses_a_json_array_with_400():
    status, _, text, _ = send("POST", "/loan-quotes", [1, 2])
    assert status == 400
    assert as_json(text)["Errors"] == ["The body must be a JSON object."]


def test_post_loan_quotes_reports_a_missing_term_with_400():
    status, _, text, _ = send("POST", "/loan-quotes", {"Amount": 1000, "AnnualRate": 0.05})
    assert status == 400
    assert as_json(text)["Errors"] == ["TermMonths is required."]


def test_post_loan_quotes_reports_a_term_that_is_not_a_whole_number():
    status, _, text, _ = send("POST", "/loan-quotes", {"Amount": 1000, "AnnualRate": 0.05, "TermMonths": 1.5})
    assert status == 400
    assert "TermMonths must be a whole number." in as_json(text)["Errors"]


def test_post_loan_quotes_reports_every_rule_that_fails():
    status, _, text, _ = send("POST", "/loan-quotes", {"RequestId": "bad-1", "Amount": 0, "AnnualRate": 2, "TermMonths": 1000})
    body = as_json(text)
    assert status == 400
    assert body["RequestId"] == "bad-1"
    assert "Amount must be greater than 0." in body["Errors"]
    assert "AnnualRate must be between 0 and 1." in body["Errors"]
    assert "TermMonths must be between 1 and 600." in body["Errors"]


def test_post_loan_quotes_refuses_a_blank_request_id_with_400():
    status, _, text, _ = send("POST", "/loan-quotes", {"RequestId": "  ", "Amount": 1000, "AnnualRate": 0.05, "TermMonths": 12})
    assert status == 400
    assert as_json(text)["Errors"] == ["RequestId must be text that isn't blank."]


def test_openapi_json_describes_the_five_routes():
    status, _, text, _ = send("GET", "/openapi.json")
    spec = as_json(text)
    assert status == 200
    assert spec["openapi"].startswith("3.")
    for path in ["/ping", "/test", "/test/{request_id}", "/loan-quotes", "/loan-quotes/{quote_id}"]:
        assert path in spec["paths"], f"missing {path}"


def test_docs_serves_the_swagger_page_for_this_api():
    status, kind, text, _ = send("GET", "/docs/")
    assert status == 200
    assert "text/html" in kind
    assert "swagger" in text.lower()
    assert "petstore" not in text.lower()


def test_the_deployed_host_still_answers_ping():
    status, _, text, _ = send("GET", "/ping")
    assert status == 200
    assert "Loan Calculator is online" in text
```

### `ch15_reference_server\__init__.py`

```python

```

### `ch15_reference_server\app.py`

```python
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

app = Flask(__name__)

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
def index():
    return Response("Loan Calculator reference server. Try GET /ping.", mimetype="text/plain")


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
```

### `ch15_reference_server\seed-quotes.json`

```python
[
  {
    "Id": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
    "Amount": 10000,
    "AnnualRate": 0.06,
    "TermMonths": 12,
    "MonthlyPayment": 860.66,
    "Status": "Open"
  },
  {
    "Id": "1a373aef-31f4-51b6-bf79-3b0a6e2971cd",
    "Amount": 5000,
    "AnnualRate": 0.045,
    "TermMonths": 24,
    "MonthlyPayment": 218.24,
    "Status": "Open"
  },
  {
    "Id": "b28b368a-c083-566a-acdb-387a7813eeb2",
    "Amount": 7500,
    "AnnualRate": 0.0525,
    "TermMonths": 36,
    "MonthlyPayment": 225.62,
    "Status": "Open"
  },
  {
    "Id": "5a9d82d6-6c4a-5b81-b670-12de3dcb2bf1",
    "Amount": 12000,
    "AnnualRate": 0.06,
    "TermMonths": 48,
    "MonthlyPayment": 281.82,
    "Status": "Open"
  },
  {
    "Id": "d4f21497-bd34-5490-b4cc-80d912da75ba",
    "Amount": 15000,
    "AnnualRate": 0.0725,
    "TermMonths": 60,
    "MonthlyPayment": 298.79,
    "Status": "Accepted"
  },
  {
    "Id": "39f8327d-ea4d-5393-ae17-797929c5fd28",
    "Amount": 18500,
    "AnnualRate": 0.035,
    "TermMonths": 72,
    "MonthlyPayment": 285.24,
    "Status": "Open"
  },
  {
    "Id": "b3bc8e82-1814-515a-bd8d-f79d2a8922c4",
    "Amount": 20000,
    "AnnualRate": 0.045,
    "TermMonths": 84,
    "MonthlyPayment": 278.0,
    "Status": "Open"
  },
  {
    "Id": "4222bbe7-759c-525d-8081-329434dbd275",
    "Amount": 22500,
    "AnnualRate": 0.0525,
    "TermMonths": 96,
    "MonthlyPayment": 287.53,
    "Status": "Open"
  },
  {
    "Id": "0ed6b2c2-c13e-5aef-b039-2620217d20d5",
    "Amount": 27500,
    "AnnualRate": 0.06,
    "TermMonths": 120,
    "MonthlyPayment": 305.31,
    "Status": "Open"
  },
  {
    "Id": "6c01aa4c-2532-5f00-b554-198c73394410",
    "Amount": 30000,
    "AnnualRate": 0.0725,
    "TermMonths": 144,
    "MonthlyPayment": 312.53,
    "Status": "Accepted"
  },
  {
    "Id": "7d1f144a-0101-597c-a8cd-21d78bf380d6",
    "Amount": 35000,
    "AnnualRate": 0.035,
    "TermMonths": 180,
    "MonthlyPayment": 250.21,
    "Status": "Open"
  },
  {
    "Id": "a564ef2e-68da-5b96-957c-5b2c8df9cd25",
    "Amount": 40000,
    "AnnualRate": 0.045,
    "TermMonths": 240,
    "MonthlyPayment": 253.06,
    "Status": "Open"
  },
  {
    "Id": "5a358646-7d6f-598c-84d6-7666846230e5",
    "Amount": 42500,
    "AnnualRate": 0.0525,
    "TermMonths": 300,
    "MonthlyPayment": 254.68,
    "Status": "Open"
  },
  {
    "Id": "6333058d-cc73-5fb4-a00c-320155e3962d",
    "Amount": 50000,
    "AnnualRate": 0.06,
    "TermMonths": 360,
    "MonthlyPayment": 299.78,
    "Status": "Open"
  },
  {
    "Id": "d10bd2e5-fc86-562a-a3e2-73f7a766fc11",
    "Amount": 62000,
    "AnnualRate": 0.0725,
    "TermMonths": 12,
    "MonthlyPayment": 5371.81,
    "Status": "Accepted"
  },
  {
    "Id": "4f04ca31-67d9-5149-be26-05658a533ab3",
    "Amount": 75000,
    "AnnualRate": 0.035,
    "TermMonths": 24,
    "MonthlyPayment": 3240.2,
    "Status": "Open"
  },
  {
    "Id": "a9689856-63d4-5fa8-9e49-333c0ea5e007",
    "Amount": 88000,
    "AnnualRate": 0.045,
    "TermMonths": 36,
    "MonthlyPayment": 2617.73,
    "Status": "Open"
  },
  {
    "Id": "d4f9922f-6f11-5514-9aa1-c995b16d6c8a",
    "Amount": 95000,
    "AnnualRate": 0.0525,
    "TermMonths": 48,
    "MonthlyPayment": 2198.56,
    "Status": "Open"
  },
  {
    "Id": "ca1a651c-7e78-5e98-a7e7-a8e4155faf82",
    "Amount": 120000,
    "AnnualRate": 0.06,
    "TermMonths": 60,
    "MonthlyPayment": 2319.94,
    "Status": "Open"
  },
  {
    "Id": "9daf2324-ce00-5c3f-8de4-f316ce7d36db",
    "Amount": 150000,
    "AnnualRate": 0.0725,
    "TermMonths": 72,
    "MonthlyPayment": 2575.4,
    "Status": "Accepted"
  },
  {
    "Id": "e7a7d0ed-5367-571d-b71a-d1061da3d204",
    "Amount": 180000,
    "AnnualRate": 0.035,
    "TermMonths": 84,
    "MonthlyPayment": 2419.17,
    "Status": "Open"
  },
  {
    "Id": "0f67d7b9-5de8-5f75-a92c-28a97f517dc1",
    "Amount": 200000,
    "AnnualRate": 0.045,
    "TermMonths": 96,
    "MonthlyPayment": 2484.65,
    "Status": "Open"
  },
  {
    "Id": "f1d23553-ddf6-5ded-b5ee-43862ba191b0",
    "Amount": 225000,
    "AnnualRate": 0.0525,
    "TermMonths": 120,
    "MonthlyPayment": 2414.06,
    "Status": "Open"
  },
  {
    "Id": "20d64562-5601-52b7-b67b-2ff2afe4aaa4",
    "Amount": 250000,
    "AnnualRate": 0.06,
    "TermMonths": 144,
    "MonthlyPayment": 2439.63,
    "Status": "Open"
  },
  {
    "Id": "33731d78-6e03-5abf-abdb-c19b98005a59",
    "Amount": 300000,
    "AnnualRate": 0.0725,
    "TermMonths": 180,
    "MonthlyPayment": 2738.59,
    "Status": "Accepted"
  }
]
```

### `ch15_reference_server\store.py`

```python
"""The in-memory store for loan quotes. It lives as long as the server process does."""
import json
import uuid
from pathlib import Path

# The quote that is here when the server starts. The lessons use its Id, so each request has a quote to work on.
SEED_ID = "7c9e6679-7425-40de-944b-e07fc1f90ae7"
# The quotes the store holds when the server starts. They come from seed-quotes.json, so every lesson starts from the same data.
SEED_FILE = Path(__file__).parent / "seed-quotes.json"
_quotes: dict[str, dict] = {quote["Id"]: quote for quote in json.loads(SEED_FILE.read_text(encoding="utf-8"))}


def all_quotes() -> list[dict]:
    return list(_quotes.values())


def find(quote_id: str) -> dict | None:
    return _quotes.get(quote_id)


def replace(quote_id: str, amount, annual_rate, term_months, payment: float) -> dict:
    quote = {
        "Id": quote_id,
        "Amount": amount,
        "AnnualRate": annual_rate,
        "TermMonths": term_months,
        "MonthlyPayment": payment,
        "Status": _quotes[quote_id]["Status"],
    }
    _quotes[quote_id] = quote
    return quote


def remove(quote_id: str) -> bool:
    return _quotes.pop(quote_id, None) is not None


def accept(quote_id: str) -> dict:
    quote = {**_quotes[quote_id], "Status": "Accepted"}
    _quotes[quote_id] = quote
    return quote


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
```

~~~
