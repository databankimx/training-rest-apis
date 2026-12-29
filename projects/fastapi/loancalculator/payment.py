"""Monthly payment and payment schedule. Every amount is rounded to cents, half away from zero."""
from decimal import Decimal, ROUND_HALF_UP

# Number of months in a year
MONTHS_PER_YEAR = 12

def round_to_cents(value: Decimal) -> Decimal:
    """Rounds the specified value to the nearest cent (two decimal places), using half-away-from-zero rounding.

    Args:
        value (Decimal): The value to round to cents.

    Returns:
        Decimal: The value rounded to cents.
    """
    return value.quantize(Decimal("0.01"), rounding=ROUND_HALF_UP)

def _decimal(value: int | float | Decimal) -> Decimal:
    """Converts the given value to a Decimal instance.

    Args:
        value (int | float | Decimal): The value to convert to Decimal.

    Returns:
        Decimal: The Decimal representation of the value.
    """
    return value if isinstance(value, Decimal) else Decimal(str(value))

def monthly_payment(amount: int | float | Decimal, annual_rate: int | float | Decimal, term_months: int) -> Decimal:
    """Calculates the monthly payment for a loan based on the amount, annual interest rate, and term in months.

    Args:
        amount (int | float | Decimal): The total loan amount.
        annual_rate (int | float | Decimal): The annual interest rate.
        term_months (int): The number of months in the loan term.

    Returns:
        Decimal: The monthly payment rounded to cents.
    """
    principal = _decimal(amount)
    rate = _decimal(annual_rate)
    months = int(term_months)
    if rate == 0:
        return round_to_cents(principal / months)
    monthly_rate = rate / MONTHS_PER_YEAR
    return round_to_cents(principal * monthly_rate / (1 - (1 + monthly_rate) ** -months))


def payment_schedule(amount: int | float | Decimal, annual_rate: int | float | Decimal, term_months: int) -> list[dict]:
    """Generates the payment schedule for a loan, including payment number, payment amount, interest, principal, and remaining balance.

    Args:
        amount (int | float | Decimal): The total loan amount.
        annual_rate (int | float | Decimal): The annual interest rate.
        term_months (int): The number of months in the loan term.

    Returns:
        list[dict]: A list of dictionaries representing each payment in the schedule.
    """
    principal = _decimal(amount)
    rate = _decimal(annual_rate)
    months = int(term_months)
    payment = monthly_payment(principal, rate, months)
    monthly_rate = Decimal(0) if rate == 0 else rate / MONTHS_PER_YEAR
    balance = principal
    rows = []
    for number in range(1, months + 1):
        interest = round_to_cents(balance * monthly_rate)
        if number < months:
            principal_part = payment - interest
            pay = payment
        else:
            principal_part = balance
            pay = principal_part + interest
        balance = balance - principal_part
        rows.append({
            "PaymentNumber": number,
            "Payment": pay,
            "Interest": interest,
            "Principal": principal_part,
            "RemainingBalance": balance,
        })
    return rows
