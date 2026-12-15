# Automatic check for the calculate-payment stage. The server must already be running on port 5000.
import json
import urllib.request

BASE = "http://localhost:5000"


def test_zero_interest_divides_the_amount_evenly():
    body = json.dumps({"RequestId": "123ABC", "Amount": 10000, "AnnualRate": 0, "TermMonths": 12}).encode("utf-8")
    request = urllib.request.Request(f"{BASE}/calculate-payment", data=body, headers={"Content-Type": "application/json"}, method="POST")
    with urllib.request.urlopen(request, timeout=5) as response:
        assert response.status == 200
        answer = json.loads(response.read().decode("utf-8"))
    assert answer["MonthlyPayment"] == 833.33
