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


def test_page_two_names_page_three_as_next():
    status, answer, headers = get("/loan-quotes?page=2&pageSize=10")
    assert status == 200
    assert answer["Next"] == "/loan-quotes?page=3&pageSize=10"
    assert headers["Link"] == '</loan-quotes?page=3&pageSize=10>; rel="next"'


def test_the_last_page_has_no_next():
    status, answer, headers = get("/loan-quotes?page=3&pageSize=10")
    assert status == 200
    assert len(answer["Quotes"]) == 5
    assert answer["Next"] is None
    assert headers.get("Link") is None
