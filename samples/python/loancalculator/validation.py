"""Checks the loan terms against their limits (Chapter 0, step 4). Each failed check adds one message."""
from decimal import Decimal, InvalidOperation

MAX_AMOUNT = Decimal("10000000")
MAX_TERM_MONTHS = 600


def _to_decimal(value):
    if isinstance(value, bool):
        return None
    try:
        number = Decimal(str(value))
    except InvalidOperation:
        return None
    return number if number.is_finite() else None


def validate_terms(amount, annual_rate, term_months) -> list[str]:
    errors = []
    amount_value = _to_decimal(amount)
    if amount_value is None:
        errors.append("Amount must be a number.")
    else:
        if amount_value <= 0:
            errors.append("Amount must be greater than 0.")
        if amount_value > MAX_AMOUNT:
            errors.append("Amount must be at most 10,000,000.")
    rate = _to_decimal(annual_rate)
    if rate is None or rate < 0 or rate > 1:
        errors.append("AnnualRate must be between 0 and 1.")
    term = _to_decimal(term_months)
    if term is None or term != term.to_integral_value() or term < 1 or term > MAX_TERM_MONTHS:
        errors.append("TermMonths must be between 1 and 600.")
    return errors
