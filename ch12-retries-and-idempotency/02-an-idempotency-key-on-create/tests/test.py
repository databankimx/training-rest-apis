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


def create(key=None, body=BODY):
    return send("POST", "/loan-quotes", body, {"Idempotency-Key": key} if key else None)


def accept(quote_id, key=None, if_match=None):
    headers = {}
    if key:
        headers["Idempotency-Key"] = key
    if if_match:
        headers["If-Match"] = if_match
    return send("POST", f"/loan-quotes/{quote_id}/acceptance", {"RequestId": "accept"}, headers or None)


def total():
    _, answer, _ = send("GET", "/loan-quotes?pageSize=1")
    return answer["TotalCount"]


def test_the_same_key_sent_twice_makes_one_quote():
    before = total()
    first = create("retry-key-1")
    second = create("retry-key-1")
    assert first[0] == 201 and second[0] == 201
    assert first[1]["Id"] == second[1]["Id"]
    assert total() == before + 1


def test_the_replay_gets_the_same_location():
    first = create("retry-key-2")
    second = create("retry-key-2")
    assert first[2]["Location"] == second[2]["Location"]


def test_different_keys_make_different_quotes():
    first = create("retry-key-3")
    second = create("retry-key-4")
    assert first[1]["Id"] != second[1]["Id"]
