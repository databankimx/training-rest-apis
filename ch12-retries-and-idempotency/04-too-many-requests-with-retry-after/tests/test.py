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


def test_a_create_under_the_limit_works():
    status, answer, headers = create()
    assert status == 201
    assert "Retry-After" not in headers


def test_the_limit_answers_429_with_retry_after_and_a_replay_still_works():
    first = create("retry-key-20")
    assert first[0] == 201
    status = 201
    headers = None
    for _ in range(25):
        status, answer, headers = create()
        if status == 429:
            break
    assert status == 429
    assert int(headers["Retry-After"]) >= 1
    replay = create("retry-key-20")
    assert replay[0] == 201
    assert replay[1]["Id"] == first[1]["Id"]
