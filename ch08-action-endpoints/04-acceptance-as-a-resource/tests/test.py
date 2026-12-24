# Automatic checks for the loan quote stage. The server must already be running on port 5000.
import json
import urllib.error
import urllib.request

BASE = "http://localhost:5000"


def call(method, path, body=None):
    data = None if body is None else json.dumps(body).encode("utf-8")
    request = urllib.request.Request(f"{BASE}{path}", data=data, headers={"Content-Type": "application/json"}, method=method)
    try:
        with urllib.request.urlopen(request, timeout=5) as response:
            status, headers, text = response.status, response.headers, response.read().decode("utf-8")
    except urllib.error.HTTPError as error:
        status, headers, text = error.code, error.headers, error.read().decode("utf-8")
    return status, headers, (json.loads(text) if text else None)


def create_quote():
    status, _, answer = call("POST", "/loan-quotes", {"RequestId": "123ABC", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12})
    assert status == 201
    return answer["Id"]


TERMS = {"Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}


def test_accept_answers_200_with_the_accepted_quote():
    quote_id = create_quote()
    status, _, answer = call("POST", f"/loan-quotes/{quote_id}/acceptance")
    assert status == 200
    assert answer["Id"] == quote_id
    assert answer["Status"] == "Accepted"


def test_a_second_accept_answers_409():
    quote_id = create_quote()
    call("POST", f"/loan-quotes/{quote_id}/acceptance")
    status, _, answer = call("POST", f"/loan-quotes/{quote_id}/acceptance")
    assert status == 409
    assert answer["Errors"] == ["This quote has already been accepted."]


def test_the_list_shows_the_quote_as_accepted():
    quote_id = create_quote()
    call("POST", f"/loan-quotes/{quote_id}/acceptance")
    _, _, listing = call("GET", "/loan-quotes")
    quote = next(q for q in listing["Quotes"] if q["Id"] == quote_id)
    assert quote["Status"] == "Accepted"
