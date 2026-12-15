# Automatic check for the calculate-payment stage. The server must already be running on port 5000.
import json
import urllib.error
import urllib.request

BASE = "http://localhost:5000"


def post(body: dict):
    data = json.dumps(body).encode("utf-8")
    request = urllib.request.Request(f"{BASE}/calculate-payment", data=data, headers={"Content-Type": "application/json"}, method="POST")
    try:
        with urllib.request.urlopen(request, timeout=5) as response:
            return response.status, json.loads(response.read().decode("utf-8"))
    except urllib.error.HTTPError as error:
        return error.code, json.loads(error.read().decode("utf-8"))


def test_a_negative_amount_answers_400_with_the_problem():
    status, answer = post({"RequestId": "123ABC", "Amount": -5, "AnnualRate": 0.06, "TermMonths": 12})
    assert status == 400
    assert "Amount must be greater than 0." in answer["Errors"]


def test_a_missing_term_answers_400_with_the_problem():
    status, answer = post({"RequestId": "123ABC", "Amount": 10000, "TermMonths": 12})
    assert status == 400
    assert "AnnualRate is required." in answer["Errors"]
