"""Monthly payment and payment schedule. Every amount is rounded to cents, half away from zero (Chapter 0, step 6)."""
from decimal import Decimal, ROUND_HALF_UP

MONTHS_PER_YEAR = 12


def round_to_cents(value: Decimal) -> Decimal:
    return value.quantize(Decimal("0.01"), rounding=ROUND_HALF_UP)


def _decimal(value) -> Decimal:
    return value if isinstance(value, Decimal) else Decimal(str(value))


def monthly_payment(amount, annual_rate, term_months) -> Decimal:
    principal = _decimal(amount)
    rate = _decimal(annual_rate)
    months = int(term_months)
    if rate == 0:
        return round_to_cents(principal / months)
    monthly_rate = rate / MONTHS_PER_YEAR
    return round_to_cents(principal * monthly_rate / (1 - (1 + monthly_rate) ** -months))


def payment_schedule(amount, annual_rate, term_months) -> list[dict]:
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
