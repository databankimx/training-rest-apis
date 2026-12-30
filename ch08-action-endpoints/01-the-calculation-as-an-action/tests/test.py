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


def test_calculation_answers_the_payment():
    status, _, answer = call("POST", "/calculate-payment", {"RequestId": "123ABC", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12})
    assert status == 200
    assert abs(answer["MonthlyPayment"] - 860.66) < 0.005
    assert answer["RequestId"] == "123ABC"


def test_calculation_has_no_location_header():
    _, headers, _ = call("POST", "/calculate-payment", {"Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12})
    assert headers.get("Location") is None


def test_calculation_stores_nothing():
    _, _, before = call("GET", "/loan-quotes")
    call("POST", "/calculate-payment", {"Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12})
    _, _, after = call("GET", "/loan-quotes")
    assert len(after["Quotes"]) == len(before["Quotes"])
