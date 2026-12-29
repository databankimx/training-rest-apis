"""Automatic check for this step. The server must already be running on port 5000."""
import json
import re
import urllib.error
import urllib.request

BASE = "http://localhost:5000"
SEED = "7c9e6679-7425-40de-944b-e07fc1f90ae7"
MISSING = "00000000-0000-4000-8000-0000000000ff"


def parse(text):
    # JSON answers become dictionaries. The docs page is HTML, so it stays text.
    try:
        return json.loads(text) if text else None
    except ValueError:
        return None


def send(method, path, body=None):
    data = None if body is None else json.dumps(body).encode("utf-8")
    headers = {"Content-Type": "application/json"} if body is not None else {}
    request = urllib.request.Request(f"{BASE}{path}", data=data, headers=headers, method=method)
    try:
        with urllib.request.urlopen(request, timeout=5) as response:
            text = response.read().decode("utf-8")
            return response.status, parse(text), text
    except urllib.error.HTTPError as error:
        text = error.read().decode("utf-8")
        return error.code, parse(text), text


def read_one_path(document):
    return next(key for key in document["paths"] if re.match(r"^/loan-quotes/\{[^}]+\}$", key))


def spec():
    return send("GET", "/openapi.json")[1]


def test_the_description_is_served_with_the_title():
    document = spec()
    assert document["info"]["title"] == "Loan Calculator"


def test_the_description_lists_only_the_documented_routes():
    assert set(spec()["paths"]) == {"/loan-quotes/{quote_id}", "/loan-quotes"}


def test_the_docs_page_loads_the_description_at_each_address():
    for path in ("/docs", "/docs/", "/docs/index.html"):
        status, _, text = send("GET", path)
        assert status == 200, path
        assert "/openapi.json" in text, path


def test_the_read_one_answer_has_an_example():
    document = spec()
    media = document["paths"][read_one_path(document)]["get"]["responses"]["200"]["content"]["application/json"]
    assert "example" in media


def test_the_create_route_has_a_request_example():
    media = spec()["paths"]["/loan-quotes"]["post"]["requestBody"]["content"]["application/json"]
    assert media["example"]["Amount"] == 10000


def test_documented_read_one_codes_match_the_real_answers():
    document = spec()
    documented = set(document["paths"][read_one_path(document)]["get"]["responses"])
    assert {"200", "404"} <= documented
    assert send("GET", f"/loan-quotes/{SEED}")[0] == 200
    assert send("GET", f"/loan-quotes/{MISSING}")[0] == 404


def test_the_read_one_example_fields_are_in_the_real_answer():
    document = spec()
    example = document["paths"][read_one_path(document)]["get"]["responses"]["200"]["content"]["application/json"]["example"]
    _, answer, _ = send("GET", f"/loan-quotes/{SEED}")
    assert set(example) <= set(answer)


def test_the_create_example_gets_201():
    example = spec()["paths"]["/loan-quotes"]["post"]["requestBody"]["content"]["application/json"]["example"]
    status, _, _ = send("POST", "/loan-quotes", example)
    assert status == 201
