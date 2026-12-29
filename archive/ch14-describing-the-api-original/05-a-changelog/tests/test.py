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


def test_the_read_one_answer_has_an_example():
    _, document, _ = send("GET", "/openapi.json")
    media = document["paths"][read_one_path(document)]["get"]["responses"]["200"]["content"]["application/json"]
    assert "example" in media


def test_the_create_route_has_a_request_example():
    _, document, _ = send("GET", "/openapi.json")
    media = document["paths"]["/loan-quotes"]["post"]["requestBody"]["content"]["application/json"]
    assert media["example"]["Amount"] == 10000


def test_documented_read_one_codes_match_the_real_answers():
    _, document, _ = send("GET", "/openapi.json")
    documented = set(document["paths"][read_one_path(document)]["get"]["responses"])
    seen = {send("GET", f"/loan-quotes/{SEED}")[0], send("GET", "/loan-quotes/00000000-0000-4000-8000-0000000000ff")[0]}
    assert {"200", "404"} <= documented
    assert seen == {200, 404}


def test_the_read_one_example_fields_are_in_the_real_answer():
    _, document, _ = send("GET", "/openapi.json")
    example = document["paths"][read_one_path(document)]["get"]["responses"]["200"]["content"]["application/json"]["example"]
    _, answer, _ = send("GET", f"/loan-quotes/{SEED}")
    assert set(example) <= set(answer)


def test_the_create_example_gets_201():
    _, document, _ = send("GET", "/openapi.json")
    example = document["paths"]["/loan-quotes"]["post"]["requestBody"]["content"]["application/json"]["example"]
    status, _, _ = send("POST", "/loan-quotes", example)
    assert status == 201
