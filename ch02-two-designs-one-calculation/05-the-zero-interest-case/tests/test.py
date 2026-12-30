import json
import urllib.error
import urllib.request

BASE = "http://localhost:5000"


def post(body):
    data = json.dumps(body).encode("utf-8")
    request = urllib.request.Request(f"{BASE}/calculate-payment", data=data, headers={"Content-Type": "application/json"}, method="POST")
    try:
        with urllib.request.urlopen(request, timeout=5) as response:
            return response.status, json.loads(response.read().decode("utf-8"))
    except urllib.error.HTTPError as error:
        return error.code, json.loads(error.read().decode("utf-8"))


def test_zero_interest_divides_the_amount_evenly():
    status, answer = post({"RequestId": "123ABC", "Amount": 10000, "AnnualRate": 0, "TermMonths": 12})
    assert status == 200
    assert abs(answer["MonthlyPayment"] - 833.33) < 0.005
