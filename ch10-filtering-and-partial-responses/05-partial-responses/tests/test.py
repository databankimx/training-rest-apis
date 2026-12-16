# Automatic check for this step. The server must already be running on port 5000.
import json
import urllib.error
import urllib.request

BASE = "http://localhost:5000"
SEED = "7c9e6679-7425-40de-944b-e07fc1f90ae7"


def ID(n):
    return f"00000000-0000-4000-8000-{n:012d}"


def get(path):
    try:
        with urllib.request.urlopen(f"{BASE}{path}", timeout=5) as response:
            return response.status, json.loads(response.read().decode("utf-8")), response.headers
    except urllib.error.HTTPError as error:
        return error.code, json.loads(error.read().decode("utf-8")), error.headers


def post(path, body):
    data = json.dumps(body).encode("utf-8")
    request = urllib.request.Request(f"{BASE}{path}", data=data, headers={"Content-Type": "application/json"}, method="POST")
    try:
        with urllib.request.urlopen(request, timeout=5) as response:
            return response.status
    except urllib.error.HTTPError as error:
        return error.code


def ids(answer):
    return [quote["Id"] for quote in answer["Quotes"]]


def keys(quote):
    return sorted(quote.keys())


def test_without_fields_every_field_comes_back():
    status, answer, _ = get("/loan-quotes")
    assert keys(answer["Quotes"][0]) == sorted(["Id", "Amount", "AnnualRate", "TermMonths", "MonthlyPayment", "Status"])


def test_fields_keep_only_the_named_fields_and_always_the_id():
    status, answer, _ = get("/loan-quotes?fields=Amount,Status")
    assert status == 200
    assert keys(answer["Quotes"][0]) == ["Amount", "Id", "Status"]


def test_a_fields_list_with_only_status_still_has_the_id():
    status, answer, _ = get("/loan-quotes?fields=Status")
    assert keys(answer["Quotes"][0]) == ["Id", "Status"]


def test_fields_works_with_a_filter():
    status, answer, _ = get("/loan-quotes?Status=Accepted&fields=Amount")
    assert len(answer["Quotes"]) == 4
    assert all(keys(quote) == ["Amount", "Id"] for quote in answer["Quotes"])


def test_an_unknown_field_name_answers_400():
    status, answer, _ = get("/loan-quotes?fields=Color")
    assert status == 400
    assert answer["Errors"] == ["fields has an unknown name: Color."]
