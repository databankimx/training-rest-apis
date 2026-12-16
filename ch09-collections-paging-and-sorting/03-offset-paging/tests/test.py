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


def test_without_paging_values_the_list_gives_the_first_ten():
    status, answer, _ = get("/loan-quotes")
    assert status == 200
    assert ids(answer) == [ID(n) for n in range(1, 11)]


def test_page_two_holds_quotes_eleven_to_twenty():
    status, answer, _ = get("/loan-quotes?page=2&pageSize=10")
    assert status == 200
    assert answer["Page"] == 2
    assert answer["PageSize"] == 10
    assert answer["TotalCount"] == 25
    assert ids(answer) == [ID(n) for n in range(11, 21)]
