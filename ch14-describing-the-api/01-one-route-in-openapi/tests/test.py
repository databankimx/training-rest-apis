# Automatic check for this step. The server must already be running on port 5000.
import json
import re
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


def read_one_path(document):
    return next(key for key in document["paths"] if re.match(r"^/loan-quotes/\{[^}]+\}$", key))


def test_the_description_is_served():
    status, document, _ = send("GET", "/openapi.json")
    assert status == 200
    assert document["openapi"].startswith("3.")


def test_the_read_one_route_documents_200_and_404():
    _, document, _ = send("GET", "/openapi.json")
    responses = document["paths"][read_one_path(document)]["get"]["responses"]
    assert "200" in responses
    assert "404" in responses
