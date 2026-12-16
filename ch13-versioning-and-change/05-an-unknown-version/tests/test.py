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


def test_header_3_answers_400():
    status, answer, _ = send("GET", "/loan-quotes?pageSize=1", headers={"Api-Version": "3"})
    assert status == 400
    assert answer["Errors"] == ["Api-Version must be 1 or 2."]


def test_url_and_header_must_match():
    status, answer, _ = send("GET", f"/v2/loan-quotes/{SEED}", headers={"Api-Version": "1"})
    assert status == 400
    assert answer["Errors"] == ["The version in the URL and the Api-Version header must match."]


def test_matching_url_and_header_answer_200():
    assert send("GET", f"/v1/loan-quotes/{SEED}", headers={"Api-Version": "1"})[0] == 200


def test_unknown_url_version_answers_404():
    assert send("GET", f"/v3/loan-quotes/{SEED}")[0] == 404
