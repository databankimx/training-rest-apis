# Automatic check for the calculate-payment stage. The server must already be running on port 5000.
import json
import urllib.request

BASE = "http://localhost:5000"


def test_calculate_payment_uses_the_terms_it_is_sent():
    body = json.dumps({"RequestId": "123ABC", "Amount": 250000, "AnnualRate": 0.045, "TermMonths": 360}).encode("utf-8")
    request = urllib.request.Request(f"{BASE}/calculate-payment", data=body, headers={"Content-Type": "application/json"}, method="POST")
    with urllib.request.urlopen(request, timeout=5) as response:
        assert response.status == 200
        answer = json.loads(response.read().decode("utf-8"))
    assert abs(answer["MonthlyPayment"] - 1266.71) < 0.005
