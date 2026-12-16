# Automatic check for this step. The server must already be running on port 5000.
import json
import urllib.error
import urllib.request

BASE = "http://localhost:5000"
SEED = "7c9e6679-7425-40de-944b-e07fc1f90ae7"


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


def make_quote():
    status, answer, _ = send("POST", "/loan-quotes", {"RequestId": "test", "Amount": 5000, "AnnualRate": 0.04, "TermMonths": 12})
    assert status == 201
    return answer["Id"]


def accept(quote_id, if_match=None):
    headers = {"If-Match": if_match} if if_match is not None else None
    return send("POST", f"/loan-quotes/{quote_id}/acceptance", {"RequestId": "accept"}, headers)


def etag_of(path):
    status, answer, headers = send("GET", path)
    return headers["ETag"]


def test_a_matching_etag_gets_304_and_no_body():
    tag = etag_of(f"/loan-quotes/{SEED}")
    status, answer, _ = send("GET", f"/loan-quotes/{SEED}", headers={"If-None-Match": tag})
    assert status == 304
    assert answer is None


def test_a_different_etag_gets_the_quote():
    status, answer, _ = send("GET", f"/loan-quotes/{SEED}", headers={"If-None-Match": '"not-this-one"'})
    assert status == 200
    assert answer["Id"] == SEED


def test_an_etag_from_before_a_change_gets_the_quote():
    quote_id = make_quote()
    tag = etag_of(f"/loan-quotes/{quote_id}")
    accept(quote_id)
    status, answer, _ = send("GET", f"/loan-quotes/{quote_id}", headers={"If-None-Match": tag})
    assert status == 200
    assert answer["Status"] == "Accepted"
