# Automatic check for this step. The server must already be running on port 5000.
import json
import urllib.error
import urllib.request

BASE = "http://localhost:5000"
SEED = "7c9e6679-7425-40de-944b-e07fc1f90ae7"
BODY = {"RequestId": "test", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}


def send(method, path, body=None, headers=None):
    data = None if body is None else json.dumps(body).encode("utf-8")
    all_headers = {"Content-Type": "application/json"} if body is not None else {}
    all_headers.update(headers or {})
    request = urllib.request.Request(f"{BASE}{path}", data=data, headers=all_headers, method=method)
    try:
        with urllib.request.urlopen(request, timeout=5) as response:
            text = response.read().decode("utf-8")
            return response.status, (json.loads(text) if text else None), response.headers
    except urllib.error.HTTPError as error:
        text = error.read().decode("utf-8")
        return error.code, (json.loads(text) if text else None), error.headers


def test_v1_list_answers_200():
    status, answer, _ = send("GET", "/v1/loan-quotes?pageSize=1")
    assert status == 200
    assert "Quotes" in answer


def test_v1_create_answers_201():
    status, answer, _ = send("POST", "/v1/loan-quotes", BODY)
    assert status == 201
    assert answer["Amount"] == 10000


def test_v1_get_answers_the_seed_quote():
    status, answer, _ = send("GET", f"/v1/loan-quotes/{SEED}")
    assert status == 200
    assert answer["Id"] == SEED


def test_v1_unknown_quote_answers_404():
    status, _, _ = send("GET", "/v1/loan-quotes/00000000-0000-4000-8000-0000000000ff")
    assert status == 404
