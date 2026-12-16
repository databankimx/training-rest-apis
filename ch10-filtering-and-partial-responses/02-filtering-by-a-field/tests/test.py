# Automatic check for this step. The server must already be running on port 5000.
import json
import urllib.error
import urllib.request

BASE = "http://localhost:5000"
SEED = "7c9e6679-7425-40de-944b-e07fc1f90ae7"


def ID(n):
    return f"00000000-0000-4000-8000-{n:012d}"


def get(path):
    try:
        with urllib.request.urlopen(f"{BASE}{path}", timeout=5) as response:
            return response.status, json.loads(response.read().decode("utf-8")), response.headers
    except urllib.error.HTTPError as error:
        return error.code, json.loads(error.read().decode("utf-8")), error.headers


def post(path, body):
    data = json.dumps(body).encode("utf-8")
    request = urllib.request.Request(f"{BASE}{path}", data=data, headers={"Content-Type": "application/json"}, method="POST")
    try:
        with urllib.request.urlopen(request, timeout=5) as response:
            return response.status
    except urllib.error.HTTPError as error:
        return error.code


def ids(answer):
    return [quote["Id"] for quote in answer["Quotes"]]


def test_filter_by_status_keeps_the_accepted_quotes():
    status, answer, _ = get("/loan-quotes?Status=Accepted")
    assert status == 200
    assert ids(answer) == [ID(5), ID(10), ID(15), ID(20)]


def test_filter_by_term_keeps_the_twelve_month_quotes():
    status, answer, _ = get("/loan-quotes?TermMonths=12")
    assert ids(answer) == [ID(1), ID(6), ID(11), ID(16), ID(21), SEED]


def test_a_filter_with_no_matches_is_an_empty_list_not_an_error():
    status, answer, _ = get("/loan-quotes?Status=Closed")
    assert status == 200
    assert answer["Quotes"] == []


def test_filters_combine_with_sort():
    status, answer, _ = get("/loan-quotes?Status=Accepted&sort=-Amount")
    assert ids(answer) == [ID(20), ID(15), ID(10), ID(5)]


def test_an_unknown_query_name_answers_400():
    status, answer, _ = get("/loan-quotes?Color=red")
    assert status == 400
    assert answer["Errors"] == ["Unknown query parameter: Color."]


def test_a_term_that_is_not_a_number_answers_400():
    status, answer, _ = get("/loan-quotes?TermMonths=abc")
    assert status == 400
    assert answer["Errors"] == ["TermMonths must be a whole number."]
