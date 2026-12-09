from loancalculator.methods import describe_method
from loancalculator.statuses import describe_status, status_family


def test_get_is_safe_and_idempotent():
    assert describe_method("GET") == "GET: safe, idempotent"


def test_delete_is_idempotent_but_not_safe():
    assert describe_method("DELETE") == "DELETE: idempotent"


def test_post_is_neither():
    assert describe_method("POST") == "POST: neither safe nor idempotent"


def test_the_first_digit_gives_the_family():
    assert status_family(304) == "redirect"
    assert status_family(404) == "client error"


def test_describe_status_gives_code_name_and_family():
    assert describe_status(404) == "404 Not Found: client error"
    assert describe_status(200) == "200 OK: success"
