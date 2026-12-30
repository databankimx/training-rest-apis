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


def test_both_designs_give_the_same_payment():
    _, _, calc = call("POST", "/calculate-payment", TERMS)
    _, _, quote = call("POST", "/loan-quotes", TERMS)
    assert abs(calc["MonthlyPayment"] - 860.66) < 0.005
    assert abs(quote["MonthlyPayment"] - 860.66) < 0.005


def test_the_action_answers_200_and_the_resource_answers_201():
    status, headers, _ = call("POST", "/calculate-payment", TERMS)
    assert status == 200
    assert headers.get("Location") is None
    status, headers, _ = call("POST", "/loan-quotes", TERMS)
    assert status == 201
    assert headers["Location"].startswith("/loan-quotes/")


def test_only_the_resource_design_keeps_a_quote():
    _, _, before = call("GET", "/loan-quotes")
    call("POST", "/calculate-payment", TERMS)
    _, _, after_calc = call("GET", "/loan-quotes")
    assert len(after_calc["Quotes"]) == len(before["Quotes"])
    call("POST", "/loan-quotes", TERMS)
    _, _, after_quote = call("GET", "/loan-quotes")
    assert len(after_quote["Quotes"]) == len(before["Quotes"]) + 1
