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


def test_the_list_answers_with_an_array_of_quotes():
    status, _, answer = call("GET", "/loan-quotes")
    assert status == 200
    assert isinstance(answer["Quotes"], list)


def test_a_new_quote_appears_in_the_list():
    quote_id = create_quote()
    _, _, answer = call("GET", "/loan-quotes")
    assert quote_id in [quote["Id"] for quote in answer["Quotes"]]


def test_the_list_returns_every_quote_in_one_answer():
    ids = [create_quote() for _ in range(25)]
    _, _, answer = call("GET", "/loan-quotes")
    listed = {quote["Id"] for quote in answer["Quotes"]}
    assert all(quote_id in listed for quote_id in ids)
