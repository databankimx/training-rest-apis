# Automatic check for the calculation as an action. The server must already be running on port 5000.
import json
import urllib.request

BASE = "http://localhost:5000"


def call(method, path, body=None):
    data = json.dumps(body).encode("utf-8") if body is not None else None
    headers = {"Content-Type": "application/json"} if body is not None else {}
    request = urllib.request.Request(f"{BASE}{path}", data=data, headers=headers, method=method)
    with urllib.request.urlopen(request, timeout=5) as response:
        return response.status, json.loads(response.read().decode("utf-8"))


def test_the_calculation_answers_the_payment_and_stores_nothing():
    _, before = call("GET", "/loan-quotes")
    status, answer = call("POST", "/calculate-payment", {"RequestId": "123ABC", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12})
    assert status == 200
    assert answer["MonthlyPayment"] == 860.66
    _, after = call("GET", "/loan-quotes")
    assert len(after["Quotes"]) == len(before["Quotes"])


def test_the_action_and_the_resource_give_the_same_payment():
    terms = {"RequestId": "123ABC", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}
    _, action = call("POST", "/calculate-payment", terms)
    _, resource = call("POST", "/loan-quotes", terms)
    assert action["MonthlyPayment"] == 860.66
    assert resource["MonthlyPayment"] == 860.66
