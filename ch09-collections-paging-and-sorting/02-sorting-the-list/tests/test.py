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


def ids(answer):
    return [quote["Id"] for quote in answer["Quotes"]]


def test_sort_by_amount_puts_the_smallest_first():
    status, answer, _ = get("/loan-quotes?sort=Amount")
    assert status == 200
    assert ids(answer)[0] == ID(1)
    assert len(answer["Quotes"]) == 25


def test_a_minus_sign_reverses_the_order():
    status, answer, _ = get("/loan-quotes?sort=-Amount")
    assert ids(answer)[0] == ID(24)


def test_quotes_with_the_same_value_keep_their_id_order():
    status, answer, _ = get("/loan-quotes?sort=TermMonths")
    assert ids(answer)[:6] == [ID(1), ID(6), ID(11), ID(16), ID(21), SEED]


def test_an_unknown_field_answers_400():
    status, answer, _ = get("/loan-quotes?sort=Status")
    assert status == 400
    assert answer["Success"] is False
