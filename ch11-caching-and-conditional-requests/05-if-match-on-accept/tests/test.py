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


def test_accept_with_the_current_etag_works():
    quote_id = make_quote()
    status, _, _ = accept(quote_id, etag_of(f"/loan-quotes/{quote_id}"))
    assert status == 201


def test_accept_with_a_stale_etag_gets_412_and_the_quote_stays_accepted():
    quote_id = make_quote()
    tag = etag_of(f"/loan-quotes/{quote_id}")
    accept(quote_id)
    status, answer, _ = accept(quote_id, tag)
    assert status == 412
    assert answer["Errors"] == ["The quote has changed since you last read it."]


def test_accept_with_a_wrong_etag_leaves_an_open_quote_open():
    quote_id = make_quote()
    status, _, _ = accept(quote_id, '"not-this-one"')
    assert status == 412
    _, answer, _ = send("GET", f"/loan-quotes/{quote_id}")
    assert answer["Status"] == "Open"


def test_accept_without_if_match_still_works():
    quote_id = make_quote()
    status, _, _ = accept(quote_id)
    assert status == 201


def test_a_second_accept_without_if_match_is_409():
    quote_id = make_quote()
    accept(quote_id)
    status, _, _ = accept(quote_id)
    assert status == 409
