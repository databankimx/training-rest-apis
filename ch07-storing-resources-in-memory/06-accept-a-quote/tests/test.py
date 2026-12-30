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
    assert "RequestId" not in answer


def test_list_repeats_the_request_id_when_one_is_sent():
    status, _, answer = call("GET", "/loan-quotes?RequestId=123ABC")
    assert status == 200
    assert answer["RequestId"] == "123ABC"


def test_create_answers_201_with_a_location_and_the_quote():
    status, headers, answer = call("POST", "/loan-quotes", {"RequestId": "123ABC", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12})
    assert status == 201
    assert headers["Location"] == f"/loan-quotes/{answer['Id']}"
    assert answer["RequestId"] == "123ABC"
    assert abs(answer["MonthlyPayment"] - 860.66) < 0.005
    assert answer["Status"] == "Open"


def test_create_without_a_request_id_still_creates_the_quote():
    status, _, answer = call("POST", "/loan-quotes", {"Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12})
    assert status == 201
    assert "RequestId" not in answer


def test_create_with_a_term_outside_its_limit_answers_400():
    status, _, answer = call("POST", "/loan-quotes", {"RequestId": "123ABC", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 0})
    assert status == 400
    assert "TermMonths must be between 1 and 600." in answer["Errors"]


READ_SEED_ID = "7c9e6679-7425-40de-944b-e07fc1f90ae7"


def test_read_answers_the_quote_with_its_id():
    status, _, answer = call("GET", f"/loan-quotes/{READ_SEED_ID}")
    assert status == 200
    assert answer["Id"] == READ_SEED_ID
    assert answer["Status"] == "Open"
    assert "RequestId" not in answer


def test_read_repeats_the_request_id_when_one_is_sent():
    status, _, answer = call("GET", f"/loan-quotes/{READ_SEED_ID}?RequestId=123ABC")
    assert status == 200
    assert answer["RequestId"] == "123ABC"


def test_read_of_an_unknown_id_answers_404():
    status, _, answer = call("GET", "/loan-quotes/00000000-0000-0000-0000-000000000000")
    assert status == 404
    assert answer["Errors"] == ["No quote has the Id 00000000-0000-0000-0000-000000000000."]
    assert "RequestId" not in answer


def test_read_of_an_unknown_id_repeats_the_request_id():
    status, _, answer = call("GET", "/loan-quotes/00000000-0000-0000-0000-000000000000?RequestId=123ABC")
    assert status == 404
    assert answer["RequestId"] == "123ABC"


def test_put_changes_the_terms_and_recomputes_the_payment():
    quote_id = create_quote()
    status, _, answer = call("PUT", f"/loan-quotes/{quote_id}", {"Amount": 10000, "AnnualRate": 0.06, "TermMonths": 24})
    assert status == 200
    assert answer["Id"] == quote_id
    assert answer["TermMonths"] == 24
    assert abs(answer["MonthlyPayment"] - 443.21) < 0.005
    assert answer["Status"] == "Open"


def test_put_repeats_the_request_id_when_one_is_sent():
    quote_id = create_quote()
    status, _, answer = call("PUT", f"/loan-quotes/{quote_id}", {"RequestId": "123ABC", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 24})
    assert status == 200
    assert answer["RequestId"] == "123ABC"


def test_put_to_an_unknown_id_answers_404():
    status, _, answer = call("PUT", "/loan-quotes/00000000-0000-0000-0000-000000000000", {"Amount": 10000, "AnnualRate": 0.06, "TermMonths": 24})
    assert status == 404
    assert answer["Errors"] == ["No quote has the Id 00000000-0000-0000-0000-000000000000."]


def test_put_with_a_bad_term_answers_400_and_keeps_the_quote():
    quote_id = create_quote()
    status, _, answer = call("PUT", f"/loan-quotes/{quote_id}", {"Amount": 10000, "AnnualRate": 0.06, "TermMonths": 0})
    assert status == 400
    assert "TermMonths must be between 1 and 600." in answer["Errors"]
    _, _, after = call("GET", f"/loan-quotes/{quote_id}")
    assert after["TermMonths"] == 12


def test_delete_answers_204_and_the_quote_is_gone():
    quote_id = create_quote()
    status, _, answer = call("DELETE", f"/loan-quotes/{quote_id}")
    assert status == 204
    assert answer is None
    status, _, _ = call("GET", f"/loan-quotes/{quote_id}")
    assert status == 404


def test_delete_repeats_the_request_id_in_a_header():
    quote_id = create_quote()
    status, headers, _ = call("DELETE", f"/loan-quotes/{quote_id}?RequestId=123ABC")
    assert status == 204
    assert headers["RequestId"] == "123ABC"


def test_delete_without_a_request_id_sends_no_header():
    quote_id = create_quote()
    _, headers, _ = call("DELETE", f"/loan-quotes/{quote_id}")
    assert headers.get("RequestId") is None


def test_delete_of_an_unknown_id_answers_404():
    status, _, answer = call("DELETE", "/loan-quotes/00000000-0000-0000-0000-000000000000?RequestId=123ABC")
    assert status == 404
    assert answer["Errors"] == ["No quote has the Id 00000000-0000-0000-0000-000000000000."]
    assert answer["RequestId"] == "123ABC"


def test_accept_answers_200_with_the_accepted_quote():
    quote_id = create_quote()
    status, _, answer = call("POST", f"/loan-quotes/{quote_id}/acceptance")
    assert status == 200
    assert answer["Id"] == quote_id
    assert answer["Status"] == "Accepted"


def test_accept_twice_answers_409():
    quote_id = create_quote()
    call("POST", f"/loan-quotes/{quote_id}/acceptance")
    status, _, answer = call("POST", f"/loan-quotes/{quote_id}/acceptance")
    assert status == 409
    assert answer["Errors"] == ["This quote has already been accepted."]


def test_put_after_accept_answers_409():
    quote_id = create_quote()
    call("POST", f"/loan-quotes/{quote_id}/acceptance")
    status, _, answer = call("PUT", f"/loan-quotes/{quote_id}", {"Amount": 10000, "AnnualRate": 0.06, "TermMonths": 24})
    assert status == 409
    assert answer["Errors"] == ["An accepted quote can't be changed."]


def test_accept_repeats_the_request_id_from_the_body():
    quote_id = create_quote()
    status, _, answer = call("POST", f"/loan-quotes/{quote_id}/acceptance", {"RequestId": "123ABC"})
    assert status == 200
    assert answer["RequestId"] == "123ABC"


def test_accept_of_an_unknown_id_answers_404():
    status, _, answer = call("POST", "/loan-quotes/00000000-0000-0000-0000-000000000000/acceptance")
    assert status == 404
    assert answer["Errors"] == ["No quote has the Id 00000000-0000-0000-0000-000000000000."]
