"""The calculate-payment action (Chapter 2). It takes the request, works out the payment, and stores nothing."""
from loancalculator.payment import monthly_payment
from loancalculator.shapes import LoanRequest, PaymentResponse
from loancalculator.validation import validate_terms


def calculate_payment(request: LoanRequest) -> PaymentResponse:
    errors = validate_terms(request.amount, request.annual_rate, request.term_months)
    if errors:
        return PaymentResponse(request_id=request.request_id, success=False, errors=errors)
    payment = monthly_payment(request.amount, request.annual_rate, request.term_months)
    return PaymentResponse(request_id=request.request_id, success=True, monthly_payment=payment)
