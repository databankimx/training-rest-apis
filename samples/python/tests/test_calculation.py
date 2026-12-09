from decimal import Decimal

from loancalculator.calculation import calculate_payment
from loancalculator.shapes import LoanRequest, to_json


def good_request():
    return LoanRequest(request_id="123ABC", amount=Decimal("10000"), annual_rate=Decimal("0.06"), term_months=12)


def test_a_valid_request_returns_the_payment():
    response = calculate_payment(good_request())
    assert response.success is True
    assert response.errors == []
    assert response.monthly_payment == Decimal("860.66")


def test_bad_terms_return_errors_and_no_payment():
    bad = LoanRequest(request_id="123ABC", amount=Decimal("0"), annual_rate=Decimal("7"), term_months=0)
    response = calculate_payment(bad)
    assert response.success is False
    assert len(response.errors) == 3
    assert response.monthly_payment is None


def test_the_request_serializes_with_pascal_case_names():
    assert to_json(good_request()) == '{"RequestId": "123ABC", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}'


def test_the_response_serializes_with_pascal_case_names():
    assert to_json(calculate_payment(good_request())) == (
        '{"RequestId": "123ABC", "Success": true, "Errors": [], "MonthlyPayment": 860.66}'
    )
