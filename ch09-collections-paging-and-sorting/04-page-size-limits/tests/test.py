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


def test_a_page_size_above_the_maximum_answers_400():
    status, answer, _ = get("/loan-quotes?pageSize=500")
    assert status == 400
    assert answer["Success"] is False
    assert answer["Errors"] == ["pageSize must be 100 or less."]


def test_a_page_size_of_zero_answers_400():
    status, _, _ = get("/loan-quotes?pageSize=0")
    assert status == 400


def test_a_page_that_is_not_a_number_answers_400():
    status, _, _ = get("/loan-quotes?page=abc")
    assert status == 400


def test_the_maximum_page_size_is_allowed():
    status, answer, _ = get("/loan-quotes?pageSize=100")
    assert status == 200
    assert len(answer["Quotes"]) == 25
