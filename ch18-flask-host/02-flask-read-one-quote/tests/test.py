"""Automatic check for this step. The server must already be running on port 5000."""
import json
import urllib.error
import urllib.request

BASE = "http://localhost:5000"
SEED = "7c9e6679-7425-40de-944b-e07fc1f90ae7"


def get(path):
    try:
        with urllib.request.urlopen(f"{BASE}{path}", timeout=5) as response:
            return response.status, json.loads(response.read().decode("utf-8"))
    except urllib.error.HTTPError as error:
        return error.code, json.loads(error.read().decode("utf-8"))


def test_read_one_quote_returns_the_seed_quote_with_its_total():
    status, answer = get(f"/loan-quotes/{SEED}")
    assert status == 200
    assert answer["Id"] == SEED
    assert answer["Amount"] == 10000
    assert answer["AnnualRate"] == 0.06
    assert answer["TermMonths"] == 12
    assert answer["MonthlyPayment"] == 860.66
    assert answer["TotalPaid"] == 10327.92
    assert answer["Status"] == "Open"


def test_read_one_quote_keeps_the_envelope_on_success():
    _, answer = get(f"/loan-quotes/{SEED}")
    assert answer["Success"] is True
    assert answer["Errors"] == []
    assert answer["RequestId"] is None


def test_read_one_quote_answers_404_for_an_id_that_isnt_there():
    status, answer = get("/loan-quotes/00000000-0000-4000-8000-000000000099")
    assert status == 404
    assert answer["Success"] is False
    assert answer["Errors"] == ["No quote has that Id."]
