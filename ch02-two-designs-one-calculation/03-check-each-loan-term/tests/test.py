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


def test_missing_amount_is_reported():
    status, answer = post({"RequestId": "123ABC", "AnnualRate": 0.06, "TermMonths": 12})
    assert status == 400
    assert "Amount is required." in answer["Errors"]
