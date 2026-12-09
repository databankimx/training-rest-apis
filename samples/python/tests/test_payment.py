from decimal import Decimal

from loancalculator.payment import monthly_payment, payment_schedule, round_to_cents


def test_worked_examples_match_chapter_0():
    assert monthly_payment(10000, "0.06", 12) == Decimal("860.66")
    assert monthly_payment(10000, "0", 12) == Decimal("833.33")
    assert monthly_payment(250000, "0.045", 360) == Decimal("1266.71")


def test_halves_round_away_from_zero():
    assert round_to_cents(Decimal("0.125")) == Decimal("0.13")
    assert round_to_cents(Decimal("0.135")) == Decimal("0.14")


def test_schedule_ends_at_zero_with_adjusted_final_payment():
    rows = payment_schedule(10000, "0.06", 12)
    assert len(rows) == 12
    assert rows[0]["Interest"] == Decimal("50.00")
    assert rows[0]["RemainingBalance"] == Decimal("9189.34")
    assert rows[10]["RemainingBalance"] == Decimal("856.42")
    assert rows[-1]["Payment"] == Decimal("860.70")
    assert rows[-1]["RemainingBalance"] == Decimal("0.00")


def test_principal_adds_up_to_the_amount():
    rows = payment_schedule(10000, "0.06", 12)
    assert sum(row["Principal"] for row in rows) == Decimal("10000.00")


def test_zero_rate_schedule_has_no_interest():
    rows = payment_schedule(10000, "0", 12)
    assert all(row["Interest"] == Decimal("0.00") for row in rows)
    assert rows[-1]["RemainingBalance"] == Decimal("0.00")
