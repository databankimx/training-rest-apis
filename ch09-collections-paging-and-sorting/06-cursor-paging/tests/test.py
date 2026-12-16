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


def ids(answer):
    return [quote["Id"] for quote in answer["Quotes"]]


def test_after_quote_ten_holds_quotes_eleven_to_twenty():
    status, answer, _ = get(f"/loan-quotes?after={ID(10)}")
    assert status == 200
    assert ids(answer) == [ID(n) for n in range(11, 21)]
    assert answer["NextCursor"] == ID(20)


def test_the_last_cursor_page_has_no_next_cursor():
    status, answer, _ = get(f"/loan-quotes?after={ID(20)}")
    assert status == 200
    assert ids(answer) == [ID(n) for n in range(21, 25)] + [SEED]
    assert answer["NextCursor"] is None


def test_an_unknown_cursor_answers_400():
    status, _, _ = get("/loan-quotes?after=not-a-quote")
    assert status == 400


def test_page_and_after_together_answer_400():
    status, _, _ = get(f"/loan-quotes?page=2&after={ID(10)}")
    assert status == 400
