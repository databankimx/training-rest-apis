# Automatic checks for the loan quote stage. The server must already be running on port 5000.
import json
import urllib.error
import urllib.request

BASE = "http://localhost:5000"


def call(method, path, body=None):
    data = None if body is None else json.dumps(body).encode("utf-8")
    request = urllib.request.Request(f"{BASE}{path}", data=data, headers={"Content-Type": "application/json"}, method=method)
    try:
        with urllib.request.urlopen(request, timeout=5) as response:
            status, headers, text = response.status, response.headers, response.read().decode("utf-8")
    except urllib.error.HTTPError as error:
        status, headers, text = error.code, error.headers, error.read().decode("utf-8")
    return status, headers, (json.loads(text) if text else None)


def create_quote():
    status, _, answer = call("POST", "/loan-quotes", {"RequestId": "123ABC", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12})
    assert status == 201
    return answer["Id"]


def test_list_answers_with_the_quotes_it_holds():
    status, _, answer = call("GET", "/loan-quotes")
    assert status == 200
    assert answer["Success"] is True
    assert isinstance(answer["Quotes"], list)

def test_create_answers_201_with_a_location_and_the_payment():
    status, headers, answer = call("POST", "/loan-quotes", {"RequestId": "123ABC", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12})
    assert status == 201
    assert headers["Location"].startswith("/loan-quotes/")
    assert answer["MonthlyPayment"] == 860.66
    assert answer["Status"] == "Open"

def test_read_answers_the_quote_and_an_unknown_id_gets_404():
    quote_id = create_quote()
    status, _, answer = call("GET", f"/loan-quotes/{quote_id}")
    assert status == 200
    assert answer["Id"] == quote_id
    status, _, _ = call("GET", "/loan-quotes/does-not-exist")
    assert status == 404

def test_patch_changes_only_the_rate_and_put_replaces_the_terms():
    quote_id = create_quote()
    status, _, answer = call("PATCH", f"/loan-quotes/{quote_id}", {"RequestId": "123ABC", "AnnualRate": 0.05})
    assert status == 200
    assert answer["MonthlyPayment"] == 856.07
    assert answer["TermMonths"] == 12
    status, _, answer = call("PUT", f"/loan-quotes/{quote_id}", {"RequestId": "123ABC", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 24})
    assert status == 200
    assert answer["MonthlyPayment"] == 443.21

def test_delete_answers_204_and_a_second_delete_answers_404():
    quote_id = create_quote()
    status, _, _ = call("DELETE", f"/loan-quotes/{quote_id}")
    assert status == 204
    status, _, _ = call("GET", f"/loan-quotes/{quote_id}")
    assert status == 404
    status, _, _ = call("DELETE", f"/loan-quotes/{quote_id}")
    assert status == 404

def test_accepting_a_quote_blocks_a_second_accept_and_any_change():
    quote_id = create_quote()
    status, headers, _ = call("POST", f"/loan-quotes/{quote_id}/acceptance", {"RequestId": "123ABC"})
    assert status == 201
    assert headers["Location"] == f"/loan-quotes/{quote_id}/acceptance"
    status, _, _ = call("POST", f"/loan-quotes/{quote_id}/acceptance", {"RequestId": "123ABC"})
    assert status == 409
    status, _, _ = call("PATCH", f"/loan-quotes/{quote_id}", {"RequestId": "123ABC", "AnnualRate": 0.05})
    assert status == 409
    status, _, answer = call("GET", f"/loan-quotes/{quote_id}")
    assert answer["Status"] == "Accepted"
