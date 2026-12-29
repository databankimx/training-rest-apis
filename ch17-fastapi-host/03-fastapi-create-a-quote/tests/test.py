"""Automatic check for this step. The server must already be running on port 5000."""
import json
import re
import urllib.request

BASE = "http://localhost:5000"


def post(path, body):
    request = urllib.request.Request(
        f"{BASE}{path}",
        data=json.dumps(body).encode("utf-8"),
        method="POST",
        headers={"Content-Type": "application/json"},
    )
    with urllib.request.urlopen(request, timeout=5) as response:
        return response.status, json.loads(response.read().decode("utf-8")), response.headers


def test_create_answers_201_with_a_location_header_and_the_new_quote():
    status, answer, headers = post("/loan-quotes", {"RequestId": "create-1", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12})
    assert status == 201
    assert re.fullmatch(r"/loan-quotes/[0-9a-f-]{36}", headers["Location"])
    assert answer["RequestId"] == "create-1"
    assert answer["Success"] is True
    assert answer["Status"] == "Open"
    assert answer["MonthlyPayment"] == 860.66
    assert answer["TotalPaid"] == 10327.92
