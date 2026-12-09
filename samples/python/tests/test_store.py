from decimal import Decimal

from loancalculator.payment import monthly_payment
from loancalculator.store import QuoteStore


def test_a_created_quote_can_be_read_back():
    store = QuoteStore()
    quote = store.create(Decimal("10000"), Decimal("0.06"), 12)
    assert store.get(quote.id) == quote
    assert quote.monthly_payment == Decimal("860.66")


def test_each_quote_gets_its_own_id():
    store = QuoteStore()
    first = store.create(Decimal("10000"), Decimal("0.06"), 12)
    second = store.create(Decimal("10000"), Decimal("0.06"), 12)
    assert first.id != second.id
    assert len(store.list_all()) == 2


def test_update_keeps_the_id_and_recalculates_the_payment():
    store = QuoteStore()
    quote = store.create(Decimal("10000"), Decimal("0.06"), 12)
    updated = store.update(quote.id, Decimal("12000"), Decimal("0.05"), 24)
    assert updated.id == quote.id
    assert updated.monthly_payment == monthly_payment(Decimal("12000"), Decimal("0.05"), 24)
    assert store.get(quote.id).term_months == 24


def test_update_of_an_unknown_id_returns_none():
    assert QuoteStore().update("missing", Decimal("1000"), Decimal("0.05"), 12) is None


def test_delete_removes_the_quote_once():
    store = QuoteStore()
    quote = store.create(Decimal("10000"), Decimal("0.06"), 12)
    assert store.delete(quote.id) is True
    assert store.get(quote.id) is None
    assert store.delete(quote.id) is False


def test_schedule_ends_at_zero_with_the_adjusted_final_payment():
    store = QuoteStore()
    quote = store.create(Decimal("10000"), Decimal("0.06"), 12)
    rows = store.schedule(quote.id)
    assert len(rows) == 12
    assert rows[-1]["Payment"] == Decimal("860.70")
    assert rows[-1]["RemainingBalance"] == Decimal("0.00")


def test_schedule_of_an_unknown_id_is_none():
    assert QuoteStore().schedule("missing") is None
