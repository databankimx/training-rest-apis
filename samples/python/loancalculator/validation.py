"""Checks the loan terms against their limits. Each failed check adds one message."""
from decimal import Decimal, InvalidOperation

# Maximum allowed loan amount
MAX_AMOUNT = Decimal("10_000_000")

# Maximum allowed loan term in months
MAX_TERM_MONTHS = 600

def _to_decimal(value: float | int | str) -> Decimal | None:
    """Converts the given value to a Decimal instance if valid.

    Args:
        value (float | int | str): The value to convert to Decimal.

    Returns:
        Decimal | None: The Decimal representation of the value, or None if invalid.
    """
    if isinstance(value, bool):
        return None
    try:
        number = Decimal(str(value))
    except InvalidOperation:
        return None
    return number if number.is_finite() else None

def validate_terms(amount: float | int | str, annual_rate: float | int | str, term_months: float | int | str) -> list[str]:
    """Validates the loan terms against their limits. Each failed check adds one message to the returned list.

    Args:
        amount (float | int | str): The total loan amount.
        annual_rate (float | int | str): The annual interest rate.
        term_months (float | int | str): The number of months in the loan term.

    Returns:
        list[str]: A list of error messages for each failed validation.
    """
    errors = []
    amount_value = _to_decimal(amount)
    if amount_value is None:
        errors.append("Amount must be a number.")
    else:
        if amount_value <= 0:
            errors.append("Amount must be greater than 0.")
        if amount_value > MAX_AMOUNT:
            errors.append(f"Amount must be at most {MAX_AMOUNT:,}.")
    rate = _to_decimal(annual_rate)
    if rate is None or rate < 0 or rate > 1:
        errors.append("AnnualRate must be between 0 and 1.")
    term = _to_decimal(term_months)
    if term is None or term != term.to_integral_value() or term < 1 or term > MAX_TERM_MONTHS:
        errors.append("TermMonths must be between 1 and 600.")
    return errors
