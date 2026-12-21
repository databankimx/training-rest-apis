"""Automatic check for this step. The server must already be running on port 5000."""
import json
import re
import urllib.error
import urllib.request

BASE = "http://localhost:5000"


def send(method, path, body=None, headers=None):
    data = None
    request_headers = dict(headers or {})
    if body is not None:
        data = body.encode("utf-8") if isinstance(body, str) else json.dumps(body).encode("utf-8")
        request_headers.setdefault("Content-Type", "application/json")
    request = urllib.request.Request(f"{BASE}{path}", data=data, method=method, headers=request_headers)
    try:
        with urllib.request.urlopen(request, timeout=5) as response:
            return response.status, response.read().decode("utf-8")
    except urllib.error.HTTPError as error:
        return error.code, error.read().decode("utf-8")


def answer_of(text):
    return json.loads(text) if text else None


def test_ping_answers_with_a_time_stamp_and_that_the_calculator_is_online():
    status, text = send("GET", "/ping")
    assert status == 200
    assert re.fullmatch(r"\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}Z - Loan Calculator is online", text)


def test_test_echoes_the_request_id_from_a_json_body():
    status, text = send("POST", "/test", {"RequestId": "step-1"})
    answer = answer_of(text)
    assert status == 200
    assert answer["RequestId"] == "step-1"
    assert answer["Success"] is True


def test_test_answers_415_when_the_body_isnt_json():
    status, _ = send("POST", "/test", "RequestId=step-1", {"Content-Type": "text/plain"})
    assert status == 415


def test_test_answers_400_when_request_id_is_missing():
    status, text = send("POST", "/test", {"Other": 1})
    assert status == 400
    assert answer_of(text)["Success"] is False


def test_test_by_url_echoes_the_request_id_in_the_address():
    status, text = send("GET", "/test/abc123")
    assert status == 200
    assert answer_of(text)["RequestId"] == "abc123"
