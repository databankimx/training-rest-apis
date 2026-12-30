"""Automatic checks for this step. The server must already be running; BASE_URL sets its address."""
import json
import os
import urllib.error
import urllib.request

BASE = os.environ.get("BASE_URL", "http://127.0.0.1:5000")

# The seed quote the store holds when the server starts.
SEED_ID = "7c9e6679-7425-40de-944b-e07fc1f90ae7"


def send(method, path, body=None, content_type="application/json"):
    """Send one request. Returns (status, content type, text, headers)."""
    data = None
    headers = {}
    if body is not None:
        data = body.encode("utf-8") if isinstance(body, str) else json.dumps(body).encode("utf-8")
        headers["Content-Type"] = content_type
    request = urllib.request.Request(f"{BASE}{path}", data=data, method=method, headers=headers)
    try:
        with urllib.request.urlopen(request, timeout=5) as response:
            return response.status, response.headers.get("Content-Type", ""), response.read().decode("utf-8"), response.headers
    except urllib.error.HTTPError as error:
        return error.code, error.headers.get("Content-Type", ""), error.read().decode("utf-8"), error.headers


def as_json(text):
    return json.loads(text)


def test_ping_answers_with_plain_text_and_the_online_message():
    status, kind, text, _ = send("GET", "/ping")
    assert status == 200
    assert "text/plain" in kind
    assert text.endswith(" - Loan Calculator is online")


def test_post_test_sends_the_request_id_back():
    status, _, text, _ = send("POST", "/test", {"RequestId": "123ABC"})
    assert status == 200
    assert as_json(text) == {"RequestId": "123ABC", "Success": True, "Errors": []}


def test_post_test_refuses_a_body_that_is_not_json_with_415():
    status, _, text, _ = send("POST", "/test", "RequestId=123", content_type="text/plain")
    assert status == 415
    assert as_json(text)["Success"] is False


def test_post_test_refuses_a_missing_request_id_with_400():
    status, _, text, _ = send("POST", "/test", {})
    assert status == 400
    assert as_json(text)["Errors"] == ["RequestId is required."]


def test_get_test_by_url_sends_the_request_id_back():
    status, _, text, _ = send("GET", "/test/xyz789")
    assert status == 200
    assert as_json(text) == {"RequestId": "xyz789", "Success": True, "Errors": []}


def test_get_one_quote_returns_the_seed_quote_with_total_paid():
    status, _, text, _ = send("GET", f"/loan-quotes/{SEED_ID}")
    quote = as_json(text)
    assert status == 200
    assert quote["Id"] == SEED_ID
    assert quote["Amount"] == 10000
    assert abs(quote["AnnualRate"] - 0.06) < 1e-9
    assert quote["TermMonths"] == 12
    assert abs(quote["MonthlyPayment"] - 860.66) < 0.005
    assert quote["Status"] == "Open"
    assert abs(quote["TotalPaid"] - 10327.92) < 0.005
    assert quote["Success"] is True


def test_get_one_quote_echoes_a_request_id_from_the_query_string():
    _, _, text, _ = send("GET", f"/loan-quotes/{SEED_ID}?RequestId=abc")
    assert as_json(text)["RequestId"] == "abc"


def test_get_one_quote_refuses_a_blank_request_id_with_400():
    status, _, text, _ = send("GET", f"/loan-quotes/{SEED_ID}?RequestId=%20")
    assert status == 400
    assert as_json(text)["Errors"] == ["RequestId must be text that isn't blank."]


def test_get_one_quote_answers_404_for_an_unknown_id():
    status, _, text, _ = send("GET", "/loan-quotes/no-such-id")
    assert status == 404
    assert as_json(text)["Errors"] == ["No quote has the Id no-such-id."]


def test_post_loan_quotes_creates_a_quote_with_201_and_a_location():
    status, _, text, headers = send("POST", "/loan-quotes", {"RequestId": "make-1", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12})
    quote = as_json(text)
    assert status == 201
    assert headers["Location"].startswith("/loan-quotes/")
    assert quote["RequestId"] == "make-1"
    assert quote["Status"] == "Open"
    assert abs(quote["MonthlyPayment"] - 860.66) < 0.005
    assert abs(quote["TotalPaid"] - 10327.92) < 0.005


def test_the_quote_from_post_can_be_read_back_with_get():
    _, _, text, _ = send("POST", "/loan-quotes", {"Amount": 5000, "AnnualRate": 0.05, "TermMonths": 24})
    created = as_json(text)
    status, _, read_text, _ = send("GET", f"/loan-quotes/{created['Id']}")
    assert status == 200
    assert as_json(read_text)["Amount"] == 5000


def test_post_loan_quotes_refuses_a_body_that_is_not_json_with_415():
    status, _, _, _ = send("POST", "/loan-quotes", "Amount=1", content_type="text/plain")
    assert status == 415


def test_post_loan_quotes_refuses_broken_json_with_400():
    status, _, text, _ = send("POST", "/loan-quotes", "{ broken")
    assert status == 400
    assert as_json(text)["Errors"] == ["The body must be valid JSON."]


def test_post_loan_quotes_refuses_a_json_array_with_400():
    status, _, text, _ = send("POST", "/loan-quotes", [1, 2])
    assert status == 400
    assert as_json(text)["Errors"] == ["The body must be a JSON object."]


def test_post_loan_quotes_reports_a_missing_term_with_400():
    status, _, text, _ = send("POST", "/loan-quotes", {"Amount": 1000, "AnnualRate": 0.05})
    assert status == 400
    assert as_json(text)["Errors"] == ["TermMonths is required."]


def test_post_loan_quotes_reports_a_term_that_is_not_a_whole_number():
    status, _, text, _ = send("POST", "/loan-quotes", {"Amount": 1000, "AnnualRate": 0.05, "TermMonths": 1.5})
    assert status == 400
    assert "TermMonths must be a whole number." in as_json(text)["Errors"]


def test_post_loan_quotes_reports_every_rule_that_fails():
    status, _, text, _ = send("POST", "/loan-quotes", {"RequestId": "bad-1", "Amount": 0, "AnnualRate": 2, "TermMonths": 1000})
    body = as_json(text)
    assert status == 400
    assert body["RequestId"] == "bad-1"
    assert "Amount must be greater than 0." in body["Errors"]
    assert "AnnualRate must be between 0 and 1." in body["Errors"]
    assert "TermMonths must be between 1 and 600." in body["Errors"]


def test_post_loan_quotes_refuses_a_blank_request_id_with_400():
    status, _, text, _ = send("POST", "/loan-quotes", {"RequestId": "  ", "Amount": 1000, "AnnualRate": 0.05, "TermMonths": 12})
    assert status == 400
    assert as_json(text)["Errors"] == ["RequestId must be text that isn't blank."]


def test_openapi_json_describes_the_five_routes():
    status, _, text, _ = send("GET", "/openapi.json")
    spec = as_json(text)
    assert status == 200
    assert spec["openapi"].startswith("3.")
    for path in ["/ping", "/test", "/test/{request_id}", "/loan-quotes", "/loan-quotes/{quote_id}"]:
        assert path in spec["paths"], f"missing {path}"


def test_docs_serves_the_swagger_page_for_this_api():
    status, kind, text, _ = send("GET", "/docs/")
    assert status == 200
    assert "text/html" in kind
    assert "swagger" in text.lower()
    assert "petstore" not in text.lower()


def test_the_deployed_host_still_answers_ping():
    status, _, text, _ = send("GET", "/ping")
    assert status == 200
    assert "Loan Calculator is online" in text
