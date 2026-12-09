from decimal import Decimal
from loancalculator.calculation import calculate_payment
from loancalculator.shapes import LoanRequest, to_json

request = LoanRequest(request_id="123ABC", amount=Decimal("10000"), annual_rate=Decimal("0.06"), term_months=12)
print(to_json(calculate_payment(request)))
