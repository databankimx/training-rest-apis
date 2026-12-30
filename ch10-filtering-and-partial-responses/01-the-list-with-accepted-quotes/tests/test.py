# Automatic checks for the loan quote stage. The server must already be running on port 5000.
import json
import urllib.error
import urllib.request

BASE = "http://localhost:5000"
CURSOR_START = "00000000-0000-0000-0000-000000000000"


def call(method, path, body=None):
    data = None if body is None else json.dumps(body).encode("utf-8")
    request = urllib.request.Request(f"{BASE}{path}", data=data, headers={"Content-Type": "application/json"}, method=method)
    try:
        with urllib.request.urlopen(request, timeout=5) as response:
            status, text = response.status, response.read().decode("utf-8")
    except urllib.error.HTTPError as error:
        status, text = error.code, error.read().decode("utf-8")
    return status, (json.loads(text) if text else None)


def create_quote(amount=10000):
    status, answer = call("POST", "/loan-quotes", {"RequestId": "123ABC", "Amount": amount, "AnnualRate": 0.06, "TermMonths": 12})
    assert status == 201
    return answer["Id"]


def all_quotes():
    """Walk the whole list with the cursor, so the check doesn't depend on how many quotes exist."""
    quotes = []
    path = f"/loan-quotes?after={CURSOR_START}&pageSize=100"
    while path:
        _, answer = call("GET", path)
        quotes += answer["Quotes"]
        path = answer["Next"]
    return quotes


def test_the_list_answers_with_an_array_of_quotes():
    status, answer = call("GET", "/loan-quotes")
    assert status == 200
    assert isinstance(answer["Quotes"], list)


def test_the_list_holds_the_accepted_quotes():
    accepted = [quote for quote in all_quotes() if quote["Status"] == "Accepted"]
    assert len(accepted) >= 5


def test_an_accepted_quote_shows_accepted_in_the_list():
    quote_id = create_quote()
    status, _ = call("POST", f"/loan-quotes/{quote_id}/acceptance")
    assert status == 200
    listed = next(quote for quote in all_quotes() if quote["Id"] == quote_id)
    assert listed["Status"] == "Accepted"


def test_a_second_accept_answers_409():
    quote_id = create_quote()
    assert call("POST", f"/loan-quotes/{quote_id}/acceptance")[0] == 200
    status, _ = call("POST", f"/loan-quotes/{quote_id}/acceptance")
    assert status == 409
