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


def test_the_next_link_keeps_the_filter():
    status, answer, headers = get("/loan-quotes?Status=Open&page=2&pageSize=10")
    assert status == 200
    assert answer["TotalCount"] == 21
    assert len(answer["Quotes"]) == 10
    assert answer["Next"] == "/loan-quotes?Status=Open&pageSize=10&page=3"
    assert headers["Link"] == '</loan-quotes?Status=Open&pageSize=10&page=3>; rel="next"'


def test_the_last_filtered_page_has_no_next():
    status, answer, headers = get("/loan-quotes?Status=Open&page=3&pageSize=10")
    assert status == 200
    assert len(answer["Quotes"]) == 1
    assert answer["Next"] is None
    assert headers.get("Link") is None
