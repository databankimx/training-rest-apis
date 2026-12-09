from loancalculator.validation import validate_terms


def test_valid_terms_have_no_errors():
    assert validate_terms(10000, 0.06, 12) == []


def test_zero_rate_is_allowed():
    assert validate_terms(10000, 0, 12) == []


def test_every_bad_term_gets_its_message():
    assert validate_terms(0, 7, 0) == [
        "Amount must be greater than 0.",
        "AnnualRate must be between 0 and 1.",
        "TermMonths must be between 1 and 600.",
    ]


def test_amount_above_the_maximum_is_rejected():
    assert validate_terms(10000001, 0.06, 12) == ["Amount must be at most 10,000,000."]


def test_a_fractional_term_is_rejected():
    assert validate_terms(10000, 0.06, 12.5) == ["TermMonths must be between 1 and 600."]
