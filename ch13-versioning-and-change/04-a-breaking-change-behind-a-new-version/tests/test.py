# Automatic check for this step. The server must already be running on port 5000.
import json
import urllib.error
import urllib.request

BASE = "http://localhost:5000"
SEED = "7c9e6679-7425-40de-944b-e07fc1f90ae7"
BODY = {"RequestId": "test", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}


def send(method, path, body=None, headers=None):
    data = None if body is None else json.dumps(body).encode("utf-8")
    all_headers = {"Content-Type": "application/json"} if body is not None else {}
    all_headers.update(headers or {})
    request = urllib.request.Request(f"{BASE}{path}", data=data, headers=all_headers, method=method)
    try:
        with urllib.request.urlopen(request, timeout=5) as response:
            text = response.read().decode("utf-8")
            return response.status, (json.loads(text) if text else None), response.headers
    except urllib.error.HTTPError as error:
        text = error.read().decode("utf-8")
        return error.code, (json.loads(text) if text else None), error.headers


def test_v2_get_renames_the_payment():
    status, answer, _ = send("GET", f"/v2/loan-quotes/{SEED}")
    assert status == 200
    assert answer["Payment"] == 860.66
    assert "MonthlyPayment" not in answer


def test_v1_get_keeps_monthly_payment():
    status, answer, _ = send("GET", f"/loan-quotes/{SEED}")
    assert answer["MonthlyPayment"] == 860.66
    assert "Payment" not in answer


def test_header_2_renames_on_the_list():
    status, answer, _ = send("GET", "/loan-quotes?pageSize=1", headers={"Api-Version": "2"})
    assert status == 200
    assert "Payment" in answer["Quotes"][0]


def test_v2_create_answers_payment():
    status, answer, _ = send("POST", "/v2/loan-quotes", BODY)
    assert status == 201
    assert answer["Payment"] == 860.66


def test_unknown_header_answers_400_with_both_versions():
    status, answer, _ = send("GET", "/loan-quotes?pageSize=1", headers={"Api-Version": "3"})
    assert status == 400
    assert answer["Errors"] == ["Api-Version must be 1 or 2."]
