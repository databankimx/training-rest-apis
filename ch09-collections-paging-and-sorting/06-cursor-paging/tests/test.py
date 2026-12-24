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


def create_quote(amount=10000):
    status, _, answer = call("POST", "/loan-quotes", {"RequestId": "123ABC", "Amount": amount, "AnnualRate": 0.06, "TermMonths": 12})
    assert status == 201
    return answer["Id"]


def ensure_quotes(minimum):
    _, _, answer = call("GET", "/loan-quotes")
    while answer["TotalCount"] < minimum:
        create_quote()
        _, _, answer = call("GET", "/loan-quotes")


SORT_MESSAGE = "sort must be Id, Amount, AnnualRate, TermMonths, or MonthlyPayment, with an optional leading -."
PAGE_MESSAGE = "page must be a whole number of 1 or more."
PAGE_SIZE_MESSAGE = "pageSize must be a whole number from 1 to 100."


def test_the_list_answers_with_an_array_of_quotes():
    status, _, answer = call("GET", "/loan-quotes")
    assert status == 200
    assert isinstance(answer["Quotes"], list)


def test_the_default_page_holds_ten_quotes():
    ensure_quotes(10)
    _, _, answer = call("GET", "/loan-quotes")
    assert answer["Page"] == 1
    assert answer["PageSize"] == 10
    assert len(answer["Quotes"]) == 10


def test_creating_a_quote_raises_the_total_count_by_one():
    _, _, before = call("GET", "/loan-quotes")
    create_quote()
    _, _, after = call("GET", "/loan-quotes")
    assert after["TotalCount"] == before["TotalCount"] + 1


def test_the_second_page_holds_the_next_quotes():
    ensure_quotes(20)
    _, _, first = call("GET", "/loan-quotes?page=1&pageSize=10")
    _, _, second = call("GET", "/loan-quotes?page=2&pageSize=10")
    assert second["Page"] == 2
    assert len(second["Quotes"]) == 10
    first_ids = {quote["Id"] for quote in first["Quotes"]}
    assert first_ids.isdisjoint(quote["Id"] for quote in second["Quotes"])


def test_a_page_past_the_end_is_empty():
    _, _, answer = call("GET", "/loan-quotes")
    past_the_end = answer["TotalCount"] // 10 + 2
    status, _, later = call("GET", f"/loan-quotes?page={past_the_end}")
    assert status == 200
    assert later["Quotes"] == []
    assert later["TotalCount"] == answer["TotalCount"]


def test_a_page_below_one_answers_400():
    status, _, answer = call("GET", "/loan-quotes?page=0")
    assert status == 400
    assert answer["Errors"] == [PAGE_MESSAGE]


def test_a_page_size_below_one_answers_400():
    status, _, answer = call("GET", "/loan-quotes?pageSize=0")
    assert status == 400
    assert answer["Errors"] == [PAGE_SIZE_MESSAGE]


def test_a_page_size_of_one_hundred_is_the_largest_allowed():
    ensure_quotes(101)
    status, _, answer = call("GET", "/loan-quotes?pageSize=100")
    assert status == 200
    assert answer["PageSize"] == 100
    assert len(answer["Quotes"]) == 100


def test_a_page_size_above_one_hundred_answers_400():
    status, _, answer = call("GET", "/loan-quotes?pageSize=101")
    assert status == 400
    assert answer["Errors"] == [PAGE_SIZE_MESSAGE]


def test_a_page_with_more_after_it_has_a_next_link():
    ensure_quotes(11)
    _, _, answer = call("GET", "/loan-quotes?page=1&pageSize=10")
    assert answer["Next"] == "/loan-quotes?page=2&pageSize=10"


def test_following_the_next_link_reaches_the_next_page():
    ensure_quotes(11)
    _, _, first = call("GET", "/loan-quotes?pageSize=10")
    status, _, second = call("GET", first["Next"])
    assert status == 200
    assert second["Page"] == 2


def test_the_next_link_keeps_the_sort():
    ensure_quotes(11)
    _, _, answer = call("GET", "/loan-quotes?sort=Amount&pageSize=10")
    assert answer["Next"] == "/loan-quotes?sort=Amount&page=2&pageSize=10"


def test_the_last_page_has_no_next_link():
    _, _, first = call("GET", "/loan-quotes?pageSize=10")
    last = (first["TotalCount"] + 9) // 10
    _, _, answer = call("GET", f"/loan-quotes?page={last}&pageSize=10")
    assert answer["Next"] is None


CURSOR_START = "00000000-0000-0000-0000-000000000000"
AFTER_BLANK_MESSAGE = "after must be the Id of a quote, not blank."
AFTER_PAGE_MESSAGE = "after can't be used with page. Send only the Next address to move through the list."
AFTER_SORT_MESSAGE = "after works only in Id order. Leave out sort, or use sort=Id."


def test_a_cursor_returns_quotes_after_the_given_id_in_id_order():
    _, _, answer = call("GET", f"/loan-quotes?after={CURSOR_START}&pageSize=5")
    ids = [quote["Id"] for quote in answer["Quotes"]]
    assert len(ids) == 5
    assert ids == sorted(ids)
    assert answer["Page"] is None


def test_the_cursor_next_link_continues_without_repeats():
    ensure_quotes(12)
    _, _, first = call("GET", f"/loan-quotes?after={CURSOR_START}&pageSize=5")
    _, _, second = call("GET", first["Next"])
    first_ids = [quote["Id"] for quote in first["Quotes"]]
    second_ids = [quote["Id"] for quote in second["Quotes"]]
    assert len(second_ids) == 5
    assert second_ids[0] > first_ids[-1]


def test_walking_with_next_visits_every_quote_once():
    ensure_quotes(30)
    _, _, answer = call("GET", f"/loan-quotes?after={CURSOR_START}&pageSize=7")
    total = answer["TotalCount"]
    seen = []
    while True:
        seen += [quote["Id"] for quote in answer["Quotes"]]
        if answer["Next"] is None:
            break
        _, _, answer = call("GET", answer["Next"])
    assert len(seen) == total
    assert len(set(seen)) == total


def test_after_with_page_answers_400():
    status, _, answer = call("GET", f"/loan-quotes?after={CURSOR_START}&page=2")
    assert status == 400
    assert answer["Errors"] == [AFTER_PAGE_MESSAGE]


def test_after_with_a_sort_answers_400():
    status, _, answer = call("GET", f"/loan-quotes?after={CURSOR_START}&sort=Amount")
    assert status == 400
    assert answer["Errors"] == [AFTER_SORT_MESSAGE]


def test_a_blank_after_answers_400():
    status, _, answer = call("GET", "/loan-quotes?after=")
    assert status == 400
    assert answer["Errors"] == [AFTER_BLANK_MESSAGE]


def test_sort_by_amount_puts_the_smallest_first():
    _, _, answer = call("GET", "/loan-quotes?sort=Amount")
    amounts = [quote["Amount"] for quote in answer["Quotes"]]
    assert amounts == sorted(amounts)


def test_sort_by_negative_amount_puts_the_largest_first():
    _, _, answer = call("GET", "/loan-quotes?sort=-Amount")
    amounts = [quote["Amount"] for quote in answer["Quotes"]]
    assert amounts == sorted(amounts, reverse=True)


def test_ties_are_broken_by_id():
    create_quote(999999)
    create_quote(999999)
    _, _, answer = call("GET", "/loan-quotes?sort=-Amount&pageSize=100")
    ids = [quote["Id"] for quote in answer["Quotes"] if quote["Amount"] == 999999]
    assert len(ids) >= 2
    assert ids == sorted(ids)


def test_an_unknown_sort_answers_400():
    status, _, answer = call("GET", "/loan-quotes?sort=Nope")
    assert status == 400
    assert answer["Errors"] == [SORT_MESSAGE]
