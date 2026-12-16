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


def test_a_retried_accept_gets_the_saved_answer():
    quote_id = create()[1]["Id"]
    first = accept(quote_id, key="accept-key-1")
    second = accept(quote_id, key="accept-key-1")
    assert first[0] == 201
    assert second[0] == 201
    assert second[1]["AcceptedAt"] == first[1]["AcceptedAt"]


def test_a_retried_accept_after_the_etag_changed_still_gets_201():
    quote_id = create()[1]["Id"]
    _, _, headers = send("GET", f"/loan-quotes/{quote_id}")
    tag = headers["ETag"]
    first = accept(quote_id, key="accept-key-2", if_match=tag)
    second = accept(quote_id, key="accept-key-2", if_match=tag)
    assert first[0] == 201
    assert second[0] == 201


def test_a_key_used_for_another_quote_gets_422():
    first_quote = create()[1]["Id"]
    second_quote = create()[1]["Id"]
    assert accept(first_quote, key="accept-key-3")[0] == 201
    status, answer, _ = accept(second_quote, key="accept-key-3")
    assert status == 422


def test_an_accept_without_a_key_still_gets_409_when_repeated():
    quote_id = create()[1]["Id"]
    assert accept(quote_id)[0] == 201
    assert accept(quote_id)[0] == 409


def test_a_create_key_reused_on_an_accept_gets_422():
    created = create("shared-key-1")
    status, _, _ = accept(created[1]["Id"], key="shared-key-1")
    assert status == 422
