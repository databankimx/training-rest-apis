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


def test_a_minimum_amount_keeps_quotes_at_or_above_it():
    status, answer, _ = get("/loan-quotes?minAmount=60000")
    assert status == 200
    assert ids(answer) == [ID(23), ID(24)]


def test_a_maximum_amount_keeps_quotes_at_or_below_it():
    status, answer, _ = get("/loan-quotes?maxAmount=7500")
    assert ids(answer) == [ID(1), ID(2)]


def test_a_minimum_and_maximum_together_keep_the_quotes_between_them():
    status, answer, _ = get("/loan-quotes?minAmount=20000&maxAmount=30000")
    assert ids(answer) == [ID(n) for n in range(7, 12)]


def test_a_minimum_above_the_maximum_answers_400():
    status, answer, _ = get("/loan-quotes?minAmount=60000&maxAmount=5000")
    assert status == 400
    assert answer["Errors"] == ["minAmount can't be more than maxAmount."]


def test_a_range_value_that_is_not_a_number_answers_400():
    status, answer, _ = get("/loan-quotes?minAmount=abc")
    assert status == 400
    assert answer["Errors"] == ["minAmount must be a number."]
