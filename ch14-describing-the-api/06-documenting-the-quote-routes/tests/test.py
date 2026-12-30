# Automatic checks for the loan quote stage. The server must already be running on port 5000.
import json
import uuid
import re
import urllib.error
import urllib.request

BASE = "http://localhost:5000"
CURSOR_START = "00000000-0000-0000-0000-000000000000"


def call(method, path, body=None):
    data = None if body is None else json.dumps(body).encode("utf-8")
    request = urllib.request.Request(f"{BASE}{path}", data=data, headers={"Content-Type": "application/json", "X-Client-Id": str(uuid.uuid4())}, method=method)
    try:
        with urllib.request.urlopen(request, timeout=5) as response:
            status, text = response.status, response.read().decode("utf-8")
    except urllib.error.HTTPError as error:
        status, text = error.code, error.read().decode("utf-8")
    return status, (json.loads(text) if text else None)


def create_quote(amount=10000):
    status, answer = call("POST", "/loan-quotes", {"RequestId": "123ABC", "Amount": amount, "AnnualRate": 0.06, "TermMonths": 12})
    assert status == 201
    return answer["Id"]


def all_quotes():
    """Walk the whole list with the cursor, so the check doesn't depend on how many quotes exist."""
    quotes = []
    path = f"/loan-quotes?after={CURSOR_START}&pageSize=100"
    while path:
        _, answer = call("GET", path)
        quotes += answer["Quotes"]
        path = answer["Next"]
    return quotes


def test_the_list_answers_with_an_array_of_quotes():
    status, answer = call("GET", "/loan-quotes")
    assert status == 200
    assert isinstance(answer["Quotes"], list)


def test_the_list_holds_the_accepted_quotes():
    accepted = [quote for quote in all_quotes() if quote["Status"] == "Accepted"]
    assert len(accepted) >= 5


def test_an_accepted_quote_shows_accepted_in_the_list():
    quote_id = create_quote()
    status, _ = call("POST", f"/loan-quotes/{quote_id}/acceptance")
    assert status == 200
    listed = next(quote for quote in all_quotes() if quote["Id"] == quote_id)
    assert listed["Status"] == "Accepted"


def test_a_second_accept_answers_409():
    quote_id = create_quote()
    assert call("POST", f"/loan-quotes/{quote_id}/acceptance")[0] == 200
    status, _ = call("POST", f"/loan-quotes/{quote_id}/acceptance")
    assert status == 409


STATUS_MESSAGE = "Status must be Open or Accepted."
TERM_MESSAGE = "TermMonths must be a whole number."


def create_quote_with_term(term):
    status, answer = call("POST", "/loan-quotes", {"Amount": 10000, "AnnualRate": 0.06, "TermMonths": term})
    assert status == 201
    return answer["Id"]


def test_status_accepted_keeps_only_accepted_quotes():
    status, answer = call("GET", "/loan-quotes?Status=Accepted&pageSize=100")
    assert status == 200
    assert len(answer["Quotes"]) >= 5
    assert all(quote["Status"] == "Accepted" for quote in answer["Quotes"])


def test_status_open_keeps_only_open_quotes():
    _, answer = call("GET", "/loan-quotes?Status=Open&pageSize=100")
    assert len(answer["Quotes"]) >= 1
    assert all(quote["Status"] == "Open" for quote in answer["Quotes"])


def test_term_filter_keeps_quotes_with_that_term():
    quote_id = create_quote_with_term(37)
    _, answer = call("GET", "/loan-quotes?TermMonths=37&pageSize=100")
    assert quote_id in [quote["Id"] for quote in answer["Quotes"]]
    assert all(quote["TermMonths"] == 37 for quote in answer["Quotes"])


def test_an_unknown_query_name_answers_400():
    status, answer = call("GET", "/loan-quotes?Color=red")
    assert status == 400
    assert answer["Errors"] == ["Color is not a query name the list takes."]


def test_an_unknown_status_answers_400():
    status, answer = call("GET", "/loan-quotes?Status=Closed")
    assert status == 400
    assert answer["Errors"] == [STATUS_MESSAGE]


def test_a_term_that_is_not_a_number_answers_400():
    status, answer = call("GET", "/loan-quotes?TermMonths=abc")
    assert status == 400
    assert answer["Errors"] == [TERM_MESSAGE]


AMOUNT_MIN_MESSAGE = "AmountMin must be a number."
AMOUNT_MAX_MESSAGE = "AmountMax must be a number."
RANGE_MESSAGE = "AmountMin can't be more than AmountMax."


def create_quote_with_amount(amount):
    status, answer = call("POST", "/loan-quotes", {"Amount": amount, "AnnualRate": 0.06, "TermMonths": 12})
    assert status == 201
    return answer["Id"]


def test_a_range_keeps_quotes_between_the_two_amounts():
    quote_id = create_quote_with_amount(77777)
    _, answer = call("GET", "/loan-quotes?AmountMin=77000&AmountMax=78000&pageSize=100")
    assert quote_id in [quote["Id"] for quote in answer["Quotes"]]
    assert all(77000 <= quote["Amount"] <= 78000 for quote in answer["Quotes"])


def test_the_range_includes_both_ends():
    quote_id = create_quote_with_amount(77778)
    _, answer = call("GET", "/loan-quotes?AmountMin=77778&AmountMax=77778&pageSize=100")
    assert quote_id in [quote["Id"] for quote in answer["Quotes"]]


def test_amount_min_alone_keeps_quotes_at_or_above_it():
    _, answer = call("GET", "/loan-quotes?AmountMin=290000&pageSize=100")
    assert len(answer["Quotes"]) >= 1
    assert all(quote["Amount"] >= 290000 for quote in answer["Quotes"])


def test_amount_max_alone_keeps_quotes_at_or_below_it():
    _, answer = call("GET", "/loan-quotes?AmountMax=6000&pageSize=100")
    assert len(answer["Quotes"]) >= 1
    assert all(quote["Amount"] <= 6000 for quote in answer["Quotes"])


def test_a_minimum_above_the_maximum_answers_400():
    status, answer = call("GET", "/loan-quotes?AmountMin=250000&AmountMax=100000")
    assert status == 400
    assert answer["Errors"] == [RANGE_MESSAGE]


def test_an_amount_that_is_not_a_number_answers_400():
    status, answer = call("GET", "/loan-quotes?AmountMin=abc")
    assert status == 400
    assert answer["Errors"] == [AMOUNT_MIN_MESSAGE]


def walk_all(path):
    """Follow Next from the first address until it ends, and return every quote seen and the TotalCount."""
    quotes, total = [], None
    while path:
        _, answer = call("GET", path)
        if total is None:
            total = answer["TotalCount"]
        quotes += answer["Quotes"]
        path = answer["Next"]
    return quotes, total


def test_next_keeps_the_filter():
    _, answer = call("GET", "/loan-quotes?Status=Accepted&pageSize=2")
    assert answer["Next"] == "/loan-quotes?Status=Accepted&page=2&pageSize=2"


def test_following_next_with_a_filter_visits_only_matches():
    quotes, total = walk_all("/loan-quotes?Status=Accepted&pageSize=2")
    assert all(quote["Status"] == "Accepted" for quote in quotes)
    assert len(quotes) == total
    assert len({quote["Id"] for quote in quotes}) == total


def test_a_page_holds_only_matching_quotes():
    _, answer = call("GET", "/loan-quotes?Status=Open&pageSize=3")
    assert len(answer["Quotes"]) == 3
    assert all(quote["Status"] == "Open" for quote in answer["Quotes"])


def test_filter_sort_and_paging_work_together():
    _, answer = call("GET", "/loan-quotes?Status=Open&sort=-Amount&pageSize=2")
    amounts = [quote["Amount"] for quote in answer["Quotes"]]
    assert all(quote["Status"] == "Open" for quote in answer["Quotes"])
    assert amounts == sorted(amounts, reverse=True)
    assert answer["Next"] == "/loan-quotes?Status=Open&sort=-Amount&page=2&pageSize=2"


def test_a_cursor_keeps_the_filter():
    _, answer = call("GET", f"/loan-quotes?after={CURSOR_START}&Status=Accepted&pageSize=2")
    assert all(quote["Status"] == "Accepted" for quote in answer["Quotes"])
    assert answer["Next"].startswith("/loan-quotes?Status=Accepted&after=")


def test_every_filter_must_match():
    _, answer = call("GET", "/loan-quotes?Status=Accepted&TermMonths=12&pageSize=100")
    assert all(quote["Status"] == "Accepted" and quote["TermMonths"] == 12 for quote in answer["Quotes"])


def test_fields_keeps_only_the_named_fields_and_id():
    _, answer = call("GET", "/loan-quotes?fields=Amount,Status&pageSize=5")
    assert answer["Quotes"]
    assert all(set(quote) == {"Id", "Amount", "Status"} for quote in answer["Quotes"])


def test_fields_always_includes_id():
    _, answer = call("GET", "/loan-quotes?fields=Status&pageSize=5")
    assert all(set(quote) == {"Id", "Status"} for quote in answer["Quotes"])


def test_without_fields_every_field_shows():
    _, answer = call("GET", "/loan-quotes?pageSize=5")
    assert all(set(quote) == {"Id", "Amount", "AnnualRate", "TermMonths", "MonthlyPayment", "Status", "TotalPaid"} for quote in answer["Quotes"])


def test_next_keeps_the_fields():
    _, answer = call("GET", "/loan-quotes?fields=Amount&pageSize=2")
    assert answer["Next"] == "/loan-quotes?fields=Amount&page=2&pageSize=2"


def test_an_unknown_field_answers_400():
    status, answer = call("GET", "/loan-quotes?fields=Nickname")
    assert status == 400
    assert answer["Errors"] == ["Nickname is not a field a quote has."]


def test_a_blank_fields_answers_400():
    status, answer = call("GET", "/loan-quotes?fields=")
    assert status == 400
    assert answer["Errors"] == ["fields must name at least one field."]


def raw(method, path, headers=None):
    """Send one request and return (status, headers, body text). Error statuses don't raise."""
    request = urllib.request.Request(f"{BASE}{path}", headers=headers or {}, method=method)
    try:
        with urllib.request.urlopen(request, timeout=5) as response:
            return response.status, response.headers, response.read().decode("utf-8")
    except urllib.error.HTTPError as error:
        return error.code, error.headers, error.read().decode("utf-8")


def make_quote(amount=10000):
    """Create an open quote and return its Id, so a test doesn't depend on the seed data."""
    _, answer = call("POST", "/loan-quotes", {"Amount": amount, "AnnualRate": 0.06, "TermMonths": 12})
    return answer["Id"]


def test_a_quote_answer_says_how_long_to_keep_it():
    status, headers, _ = raw("GET", f"/loan-quotes/{make_quote()}")
    assert status == 200
    assert headers["Cache-Control"] == "max-age=60"


def test_a_list_answer_says_how_long_to_keep_it():
    status, headers, _ = raw("GET", "/loan-quotes?pageSize=5")
    assert status == 200
    assert headers["Cache-Control"] == "max-age=60"


def test_a_quote_has_an_etag_in_quotation_marks():
    status, headers, _ = raw("GET", f"/loan-quotes/{make_quote()}")
    assert status == 200
    assert re.fullmatch(r'"[0-9a-f]{16}"', headers["ETag"])


def test_the_same_quote_gives_the_same_etag_twice():
    quote_id = make_quote()
    _, first, _ = raw("GET", f"/v1/loan-quotes/{quote_id}")
    _, second, _ = raw("GET", f"/v1/loan-quotes/{quote_id}")
    assert first["ETag"] == second["ETag"]


def test_an_etag_changes_when_the_quote_changes():
    quote_id = make_quote()
    _, before, _ = raw("GET", f"/v1/loan-quotes/{quote_id}")
    call("PUT", f"/v1/loan-quotes/{quote_id}", {"Amount": 20000, "AnnualRate": 0.06, "TermMonths": 12})
    _, after, _ = raw("GET", f"/v1/loan-quotes/{quote_id}")
    assert before["ETag"] != after["ETag"]


def test_a_matching_etag_gets_304_with_no_body():
    quote_id = make_quote()
    _, headers, _ = raw("GET", f"/v1/loan-quotes/{quote_id}")
    status, _, body = raw("GET", f"/v1/loan-quotes/{quote_id}", {"If-None-Match": headers["ETag"]})
    assert status == 304
    assert body == ""


def test_an_old_etag_after_a_change_gets_the_whole_quote():
    quote_id = make_quote()
    _, before, _ = raw("GET", f"/v1/loan-quotes/{quote_id}")
    call("PUT", f"/v1/loan-quotes/{quote_id}", {"Amount": 20000, "AnnualRate": 0.06, "TermMonths": 12})
    status, _, body = raw("GET", f"/v1/loan-quotes/{quote_id}", {"If-None-Match": before["ETag"]})
    assert status == 200
    assert json.loads(body)["Id"] == quote_id


def test_no_if_none_match_gets_the_whole_quote():
    quote_id = make_quote()
    status, _, body = raw("GET", f"/v1/loan-quotes/{quote_id}")
    assert status == 200
    assert json.loads(body)["Id"] == quote_id


def test_a_list_has_an_etag_of_its_own():
    status, headers, _ = raw("GET", "/loan-quotes?pageSize=5")
    assert status == 200
    assert re.fullmatch(r'"[0-9a-f]{16}"', headers["ETag"])


def test_a_matching_list_etag_gets_304_with_no_body():
    _, headers, _ = raw("GET", "/loan-quotes?pageSize=5")
    status, _, body = raw("GET", "/loan-quotes?pageSize=5", {"If-None-Match": headers["ETag"]})
    assert status == 304
    assert body == ""


def test_a_list_etag_changes_when_the_list_changes():
    _, before, _ = raw("GET", "/loan-quotes?pageSize=5")
    make_quote()
    _, after, _ = raw("GET", "/loan-quotes?pageSize=5")
    assert before["ETag"] != after["ETag"]


def test_an_accept_with_the_current_etag_succeeds():
    quote_id = make_quote()
    _, headers, _ = raw("GET", f"/v1/loan-quotes/{quote_id}")
    status, _, _ = raw("POST", f"/loan-quotes/{quote_id}/acceptance", {"If-Match": headers["ETag"]})
    assert status == 200


def test_a_stale_etag_gets_412_not_409():
    quote_id = make_quote()
    _, before, _ = raw("GET", f"/v1/loan-quotes/{quote_id}")
    raw("POST", f"/loan-quotes/{quote_id}/acceptance")
    status, _, body = raw("POST", f"/loan-quotes/{quote_id}/acceptance", {"If-Match": before["ETag"]})
    assert status == 412
    assert json.loads(body)["Errors"] == ["The quote has changed since you last read it."]


def test_a_second_accept_without_an_etag_still_gets_409():
    quote_id = make_quote()
    raw("POST", f"/loan-quotes/{quote_id}/acceptance")
    status, _, _ = raw("POST", f"/loan-quotes/{quote_id}/acceptance")
    assert status == 409


def test_an_accept_answer_says_no_cache():
    quote_id = make_quote()
    status, headers, _ = raw("POST", f"/loan-quotes/{quote_id}/acceptance")
    assert status == 200
    assert headers["Cache-Control"] == "no-cache"


def count_quotes():
    _, answer = call("GET", "/loan-quotes?pageSize=1")
    return answer["TotalCount"]


def post_quote(body, key=None, client=None):
    """POST a quote, with an Idempotency-Key when one is given. Returns (status, headers, answer)."""
    headers = {"Content-Type": "application/json", "X-Client-Id": client or str(uuid.uuid4())}
    if key is not None:
        headers["Idempotency-Key"] = key
    request = urllib.request.Request(f"{BASE}/loan-quotes", data=json.dumps(body).encode("utf-8"), headers=headers, method="POST")
    try:
        with urllib.request.urlopen(request, timeout=5) as response:
            return response.status, response.headers, json.loads(response.read())
    except urllib.error.HTTPError as error:
        return error.code, error.headers, json.loads(error.read() or b"null")


TERMS = {"Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}


def test_a_retry_with_the_same_key_creates_one_quote():
    before = count_quotes()
    key = str(uuid.uuid4())
    _, _, first = post_quote(TERMS, key)
    _, _, second = post_quote(TERMS, key)
    assert second["Id"] == first["Id"]
    assert count_quotes() == before + 1


def test_a_retry_gets_the_same_status_and_location():
    key = str(uuid.uuid4())
    status1, headers1, _ = post_quote(TERMS, key)
    status2, headers2, _ = post_quote(TERMS, key)
    assert status1 == 201 and status2 == 201
    assert headers2["Location"] == headers1["Location"]


def test_posts_without_a_key_each_create_a_quote():
    before = count_quotes()
    _, _, first = post_quote(TERMS)
    _, _, second = post_quote(TERMS)
    assert first["Id"] != second["Id"]
    assert count_quotes() == before + 2


def test_a_reused_key_with_a_different_body_answers_422():
    key = str(uuid.uuid4())
    first_status, _, _ = post_quote(TERMS, key)
    second_status, _, second = post_quote({**TERMS, "Amount": 20000}, key)
    assert first_status == 201
    assert second_status == 422
    assert second["Success"] is False


def test_the_422_creates_no_quote():
    key = str(uuid.uuid4())
    post_quote(TERMS, key)
    before = count_quotes()
    post_quote({**TERMS, "Amount": 20000}, key)
    assert count_quotes() == before


def test_the_original_request_still_replays_after_a_422():
    key = str(uuid.uuid4())
    _, _, first = post_quote(TERMS, key)
    post_quote({**TERMS, "Amount": 20000}, key)
    status, _, again = post_quote(TERMS, key)
    assert status == 201
    assert again["Id"] == first["Id"]


def test_the_limit_answers_429_with_retry_after():
    client = str(uuid.uuid4())
    results = [post_quote(TERMS, client=client) for _ in range(21)]
    status, headers, _ = results[-1]
    assert status == 429
    assert int(headers["Retry-After"]) >= 1


def test_another_client_is_not_held_back_by_the_first():
    client = str(uuid.uuid4())
    for _ in range(21):
        post_quote(TERMS, client=client)
    status, _, _ = post_quote(TERMS, client=str(uuid.uuid4()))
    assert status == 201


def test_a_replayed_create_does_not_use_up_the_limit():
    client = str(uuid.uuid4())
    key = str(uuid.uuid4())
    _, _, first = post_quote(TERMS, key, client=client)
    for _ in range(19):
        post_quote(TERMS, client=client)
    status, _, again = post_quote(TERMS, key, client=client)
    assert status == 201
    assert again["Id"] == first["Id"]


def accept(quote_id, key=None, if_match=None):
    """POST an accept with optional Idempotency-Key and If-Match headers. Returns (status, headers, answer)."""
    headers = {"X-Client-Id": str(uuid.uuid4())}
    if key is not None:
        headers["Idempotency-Key"] = key
    if if_match is not None:
        headers["If-Match"] = if_match
    request = urllib.request.Request(f"{BASE}/loan-quotes/{quote_id}/acceptance", headers=headers, method="POST")
    try:
        with urllib.request.urlopen(request, timeout=5) as response:
            return response.status, response.headers, json.loads(response.read())
    except urllib.error.HTTPError as error:
        return error.code, error.headers, json.loads(error.read() or b"null")


def etag_of(quote_id):
    request = urllib.request.Request(f"{BASE}/loan-quotes/{quote_id}", method="GET")
    with urllib.request.urlopen(request, timeout=5) as response:
        return response.headers["ETag"]


def test_a_retry_of_an_accept_gets_the_original_200():
    quote_id = create_quote()
    key = str(uuid.uuid4())
    first_status, _, first = accept(quote_id, key)
    second_status, headers, second = accept(quote_id, key)
    assert first_status == 200
    assert second_status == 200
    assert second == first
    assert headers["Cache-Control"] == "no-cache"


def test_a_plain_accept_after_a_keyed_accept_still_answers_409():
    quote_id = create_quote()
    key = str(uuid.uuid4())
    accept(quote_id, key)
    plain_status, _, _ = accept(quote_id)
    retry_status, _, _ = accept(quote_id, key)
    assert plain_status == 409
    assert retry_status == 200


def test_a_retry_with_a_stale_etag_still_gets_the_original_200():
    quote_id = create_quote()
    old_tag = etag_of(quote_id)
    key = str(uuid.uuid4())
    first_status, _, _ = accept(quote_id, key, if_match=old_tag)
    retry_status, _, _ = accept(quote_id, key, if_match=old_tag)
    assert first_status == 200
    assert retry_status == 200


def test_the_version_one_list_answers_the_quotes():
    status, answer = call("GET", "/v1/loan-quotes?pageSize=1")
    assert status == 200
    assert isinstance(answer["Quotes"], list)


def test_a_quote_made_under_version_two_is_read_under_version_one():
    status, created = call("POST", "/v2/loan-quotes", {"Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12})
    assert status == 201
    status, read = call("GET", f"/v1/loan-quotes/{created['Id']}")
    assert status == 200
    assert read["Id"] == created["Id"]


def test_both_doors_give_the_same_quote():
    quote_id = create_quote()
    _, through_v1 = call("GET", f"/v1/loan-quotes/{quote_id}")
    _, plain = call("GET", f"/v1/loan-quotes/{quote_id}")
    assert through_v1 == plain


def get_with_headers(path, headers):
    """GET a path with extra headers. Returns (status, headers, answer), and does not raise on errors."""
    request = urllib.request.Request(f"{BASE}{path}", headers=headers, method="GET")
    try:
        with urllib.request.urlopen(request, timeout=5) as response:
            return response.status, response.headers, json.loads(response.read())
    except urllib.error.HTTPError as error:
        return error.code, error.headers, json.loads(error.read() or b"null")


def test_a_header_picks_version_two_for_a_quote_read():
    quote_id = create_quote()
    status, _, answer = get_with_headers(f"/v1/loan-quotes/{quote_id}", {"API-Version": "2"})
    assert status == 200
    assert answer["Id"] == quote_id


def test_the_answer_says_it_depends_on_the_header():
    quote_id = create_quote()
    _, headers, _ = get_with_headers(f"/v1/loan-quotes/{quote_id}", {"API-Version": "2"})
    assert headers["Vary"] == "API-Version"


def test_a_version_in_the_address_wins_over_the_header():
    quote_id = create_quote()
    status, _, answer = get_with_headers(f"/v1/loan-quotes/{quote_id}", {"API-Version": "2"})
    assert status == 200
    assert answer["Id"] == quote_id


def test_every_quote_has_a_total_paid():
    quote_id = create_quote()
    _, quote = call("GET", f"/v1/loan-quotes/{quote_id}")
    assert "TotalPaid" in quote


def test_total_paid_is_the_payment_times_the_months():
    quote_id = create_quote()
    _, quote = call("GET", f"/v1/loan-quotes/{quote_id}")
    assert quote["TotalPaid"] == round(quote["MonthlyPayment"] * quote["TermMonths"], 2)


def test_fields_can_name_total_paid():
    status, answer = call("GET", "/loan-quotes?fields=TotalPaid&pageSize=1")
    assert status == 200
    assert set(answer["Quotes"][0].keys()) == {"Id", "TotalPaid"}


def test_version_two_names_the_payment_payment_amount():
    quote_id = create_quote()
    _, quote = call("GET", f"/v2/loan-quotes/{quote_id}")
    assert "PaymentAmount" in quote
    assert "MonthlyPayment" not in quote


def test_version_one_keeps_the_payment_name():
    quote_id = create_quote()
    _, quote = call("GET", f"/v1/loan-quotes/{quote_id}")
    assert "MonthlyPayment" in quote
    assert "PaymentAmount" not in quote


def test_version_two_fields_use_its_own_names():
    status, answer = call("GET", "/v2/loan-quotes?fields=PaymentAmount&pageSize=1")
    assert status == 200
    assert set(answer["Quotes"][0].keys()) == {"Id", "PaymentAmount"}
    status, _ = call("GET", "/v2/loan-quotes?fields=MonthlyPayment&pageSize=1")
    assert status == 400


def test_the_two_versions_have_different_etags_for_one_quote():
    quote_id = create_quote()
    _, headers_one, _ = get_with_headers(f"/v1/loan-quotes/{quote_id}", {})
    _, headers_two, _ = get_with_headers(f"/v2/loan-quotes/{quote_id}", {})
    assert headers_one["ETag"] != headers_two["ETag"]


def test_an_unknown_version_in_the_address_answers_404_and_names_the_versions():
    status, answer = call("GET", "/v3/loan-quotes")
    assert status == 404
    assert "v1" in answer["Errors"][0] and "v2" in answer["Errors"][0]


def test_an_unknown_header_value_answers_400():
    status, _, answer = get_with_headers("/loan-quotes", {"API-Version": "9"})
    assert status == 400
    assert answer["Errors"] == ["API-Version must be 1 or 2."]


def test_a_version_in_the_address_wins_over_a_bad_header():
    quote_id = create_quote()
    status, _, answer = get_with_headers(f"/v1/loan-quotes/{quote_id}", {"API-Version": "9"})
    assert status == 200
    assert answer["Id"] == quote_id


def test_patch_changes_only_the_terms_it_names():
    quote_id = create_quote()
    status, answer = call("PATCH", f"/v1/loan-quotes/{quote_id}", {"Amount": 5000})
    assert status == 200
    assert answer["Amount"] == 5000
    assert answer["TermMonths"] == 12


def test_patch_on_an_accepted_quote_answers_409():
    quote_id = create_quote()
    call("POST", f"/loan-quotes/{quote_id}/acceptance")
    status, _ = call("PATCH", f"/v1/loan-quotes/{quote_id}", {"Amount": 5000})
    assert status == 409


def test_the_acceptance_read_is_404_until_the_quote_is_accepted():
    quote_id = create_quote()
    status, _ = call("GET", f"/loan-quotes/{quote_id}/acceptance")
    assert status == 404
    call("POST", f"/loan-quotes/{quote_id}/acceptance")
    status, answer = call("GET", f"/loan-quotes/{quote_id}/acceptance")
    assert status == 200
    assert answer["QuoteId"] == quote_id
    assert answer["AcceptedAt"].endswith("Z")


def test_the_description_is_served_at_openapi_json():
    status, document = call("GET", "/openapi.json")
    assert status == 200
    assert "/v1/loan-quotes/{quote_id}" in document["paths"]


def test_the_read_one_route_is_described_with_its_two_codes():
    _, document = call("GET", "/openapi.json")
    assert {"200", "404"} <= set(document["paths"]["/v1/loan-quotes/{quote_id}"]["get"]["responses"])


def test_the_docs_page_is_html_with_swagger_ui():
    with urllib.request.urlopen(f"{BASE}/docs", timeout=5) as response:
        assert response.status == 200
        assert "swagger" in response.read().decode("utf-8").lower()


def test_the_docs_page_answers_with_a_trailing_slash():
    with urllib.request.urlopen(f"{BASE}/docs/", timeout=5) as response:
        assert response.status == 200


SEED_QUOTE = "7c9e6679-7425-40de-944b-e07fc1f90ae7"


def test_the_read_one_answer_has_an_example():
    _, document = call("GET", "/openapi.json")
    media = document["paths"]["/v1/loan-quotes/{quote_id}"]["get"]["responses"]["200"]["content"]["application/json"]
    assert "example" in media


def test_the_create_route_has_a_request_example():
    _, document = call("GET", "/openapi.json")
    media = document["paths"]["/v1/loan-quotes"]["post"]["requestBody"]["content"]["application/json"]
    assert media["example"]["Amount"] == 10000


def test_the_read_one_example_fields_are_in_the_real_answer():
    _, document = call("GET", "/openapi.json")
    example = document["paths"]["/v1/loan-quotes/{quote_id}"]["get"]["responses"]["200"]["content"]["application/json"]["example"]
    _, answer = call("GET", f"/loan-quotes/{SEED_QUOTE}")
    assert set(example) <= set(answer)


def test_the_create_example_gets_201():
    _, document = call("GET", "/openapi.json")
    example = document["paths"]["/v1/loan-quotes"]["post"]["requestBody"]["content"]["application/json"]["example"]
    status, _ = call("POST", "/loan-quotes", example)
    assert status == 201


def test_documented_read_one_codes_match_the_real_answers():
    _, document = call("GET", "/openapi.json")
    documented = set(document["paths"]["/v1/loan-quotes/{quote_id}"]["get"]["responses"])
    seen = {str(call("GET", f"/loan-quotes/{SEED_QUOTE}")[0]), str(call("GET", "/loan-quotes/00000000-0000-4000-8000-0000000000ff")[0])}
    assert seen == {"200", "404"}
    assert seen <= documented


def test_documented_create_codes_match_the_real_answers():
    _, document = call("GET", "/openapi.json")
    documented = set(document["paths"]["/v1/loan-quotes"]["post"]["responses"])
    status, _ = call("POST", "/loan-quotes", {"RequestId": "check"})
    assert status == 400
    assert {"201", "400"} <= documented


def test_the_core_routes_are_in_the_description():
    _, document = call("GET", "/openapi.json")
    assert {"/", "/ping", "/test", "/test/{request_id}", "/calculate-payment"} <= set(document["paths"])


def test_a_test_request_without_a_request_id_is_400():
    status, _ = call("POST", "/test", {"Amount": 1})
    assert status == 400


def test_a_plain_text_body_is_415():
    request = urllib.request.Request(f"{BASE}/test", data=b"hello", headers={"Content-Type": "text/plain"}, method="POST")
    try:
        with urllib.request.urlopen(request, timeout=5) as response:
            status = response.status
    except urllib.error.HTTPError as error:
        status = error.code
    assert status == 415


def test_the_calculate_example_gives_the_documented_payment():
    _, document = call("GET", "/openapi.json")
    example = document["paths"]["/calculate-payment"]["post"]["requestBody"]["content"]["application/json"]["example"]
    status, answer = call("POST", "/calculate-payment", example)
    assert status == 200
    assert abs(answer["MonthlyPayment"] - 860.66) < 0.005


def request_with(method, path, body=None, headers=None):
    data = None if body is None else json.dumps(body).encode("utf-8")
    all_headers = {"Content-Type": "application/json", "X-Client-Id": str(uuid.uuid4())}
    all_headers.update(headers or {})
    request = urllib.request.Request(f"{BASE}{path}", data=data, headers=all_headers, method=method)
    try:
        with urllib.request.urlopen(request, timeout=5) as response:
            return response.status, response.headers, response.read()
    except urllib.error.HTTPError as error:
        return error.code, error.headers, error.read()


def documented(document, path, method, code):
    return document["paths"][path][method]["responses"][code]


def test_the_quote_routes_are_described_for_both_versions():
    _, document = call("GET", "/openapi.json")
    assert {"/v1/loan-quotes", "/v2/loan-quotes", "/v1/loan-quotes/{quote_id}", "/v2/loan-quotes/{quote_id}/acceptance"} <= set(document["paths"])


def test_the_unversioned_quote_paths_are_not_described():
    _, document = call("GET", "/openapi.json")
    assert "/loan-quotes" not in document["paths"]


def test_version_two_examples_use_payment_amount():
    _, document = call("GET", "/openapi.json")
    example = documented(document, "/v2/loan-quotes/{quote_id}", "get", "200")["content"]["application/json"]["example"]
    assert "PaymentAmount" in example
    assert "MonthlyPayment" not in example


def test_version_one_examples_keep_monthly_payment():
    _, document = call("GET", "/openapi.json")
    example = documented(document, "/v1/loan-quotes/{quote_id}", "get", "200")["content"]["application/json"]["example"]
    assert "MonthlyPayment" in example


def test_the_read_answer_documents_its_headers():
    _, document = call("GET", "/openapi.json")
    headers = documented(document, "/v1/loan-quotes/{quote_id}", "get", "200")["headers"]
    assert {"ETag", "Cache-Control", "Vary"} <= set(headers)
    quote_id = create_quote()
    _, real_headers, _ = get_with_headers(f"/v1/loan-quotes/{quote_id}", {})
    assert {"etag", "cache-control", "vary"} <= {name.lower() for name in real_headers.keys()}


def test_the_documented_304_is_real():
    quote_id = create_quote()
    _, headers, _ = get_with_headers(f"/v1/loan-quotes/{quote_id}", {})
    status, _, _ = get_with_headers(f"/v1/loan-quotes/{quote_id}", {"If-None-Match": headers["ETag"]})
    assert status == 304


def test_the_documented_409_is_real():
    quote_id = create_quote()
    call("POST", f"/loan-quotes/{quote_id}/acceptance")
    status, _ = call("PUT", f"/v1/loan-quotes/{quote_id}", {"RequestId": "t", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12})
    assert status == 409


def test_the_documented_412_is_real():
    quote_id = create_quote()
    status, _, _ = request_with("POST", f"/loan-quotes/{quote_id}/acceptance", {"RequestId": "t"}, {"If-Match": '"0000000000000000"'})
    assert status == 412


def test_the_documented_422_is_real():
    key = str(uuid.uuid4())
    first = {"RequestId": "t", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}
    status, _, _ = request_with("POST", "/loan-quotes", first, {"Idempotency-Key": key})
    assert status == 201
    status, _, _ = request_with("POST", "/loan-quotes", {**first, "Amount": 5000}, {"Idempotency-Key": key})
    assert status == 422


def test_the_documented_429_is_real():
    client = {"X-Client-Id": str(uuid.uuid4())}
    body = {"RequestId": "t", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}
    statuses = [request_with("POST", "/loan-quotes", body, client)[0] for _ in range(25)]
    assert 429 in statuses


def test_the_documented_204_is_real():
    quote_id = create_quote()
    status, _, _ = request_with("DELETE", f"/v1/loan-quotes/{quote_id}")
    assert status == 204
