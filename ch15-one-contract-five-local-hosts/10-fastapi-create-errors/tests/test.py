"""Automatic check for this step. The server must already be running on port 5000."""
import json
import urllib.error
import urllib.request

BASE = "http://localhost:5000"
GOOD = {"RequestId": "create-1", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}


def post(data: bytes, content_type: str = "application/json"):
    request = urllib.request.Request(f"{BASE}/loan-quotes", data=data, method="POST", headers={"Content-Type": content_type})
    try:
        with urllib.request.urlopen(request, timeout=5) as response:
            return response.status, json.loads(response.read().decode("utf-8"))
    except urllib.error.HTTPError as error:
        return error.code, json.loads(error.read().decode("utf-8"))


def send_json(body):
    return post(json.dumps(body).encode("utf-8"))


def test_create_answers_415_when_the_body_isnt_json():
    status, answer = post(b"RequestId=create-1", "text/plain")
    assert status == 415
    assert answer["Success"] is False


def test_create_answers_400_when_a_term_isnt_a_number():
    status, answer = send_json({**GOOD, "Amount": "ten thousand"})
    assert status == 400
    assert answer["Errors"] == ["Amount must be a number."]
    assert answer["RequestId"] == "create-1"


def test_create_answers_400_when_request_id_is_missing():
    status, answer = send_json({"Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12})
    assert status == 400
    assert answer["Errors"] == ["RequestId is required."]


def test_create_answers_400_when_term_months_is_not_whole():
    status, answer = send_json({**GOOD, "TermMonths": 12.5})
    assert status == 400
    assert answer["Errors"] == ["TermMonths must be a whole number."]


def test_create_answers_400_when_the_body_is_not_valid_json():
    status, answer = post(b'{"RequestId": ')
    assert status == 400
    assert answer["Errors"] == ["The body must be valid JSON."]


def test_create_answers_400_when_the_body_is_not_an_object():
    status, answer = send_json([1, 2])
    assert status == 400
    assert answer["Errors"] == ["The body must be a JSON object."]


def test_create_answers_422_when_the_terms_break_a_loan_rule():
    status, answer = send_json({**GOOD, "Amount": -1})
    assert status == 422
    assert answer["Success"] is False
    assert answer["RequestId"] == "create-1"
    assert len(answer["Errors"]) > 0
