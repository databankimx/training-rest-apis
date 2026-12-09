"""The in-memory quote store for the resource design (Chapter 7). Quotes are lost when the program stops."""
import threading
import uuid
from dataclasses import dataclass
from decimal import Decimal

from loancalculator.payment import monthly_payment, payment_schedule


@dataclass(frozen=True)
class Quote:
    id: str
    amount: Decimal
    annual_rate: Decimal
    term_months: int
    monthly_payment: Decimal


class QuoteStore:
    def __init__(self):
        self._quotes: dict[str, Quote] = {}
        self._lock = threading.Lock()

    def create(self, amount, annual_rate, term_months) -> Quote:
        quote = Quote(str(uuid.uuid4()), amount, annual_rate, term_months,
                      monthly_payment(amount, annual_rate, term_months))
        with self._lock:
            self._quotes[quote.id] = quote
        return quote

    def get(self, quote_id) -> Quote | None:
        with self._lock:
            return self._quotes.get(quote_id)

    def update(self, quote_id, amount, annual_rate, term_months) -> Quote | None:
        with self._lock:
            if quote_id not in self._quotes:
                return None
            quote = Quote(quote_id, amount, annual_rate, term_months,
                          monthly_payment(amount, annual_rate, term_months))
            self._quotes[quote_id] = quote
            return quote

    def list_all(self) -> list[Quote]:
        with self._lock:
            return list(self._quotes.values())

    def delete(self, quote_id) -> bool:
        with self._lock:
            return self._quotes.pop(quote_id, None) is not None

    def schedule(self, quote_id) -> list[dict] | None:
        quote = self.get(quote_id)
        if quote is None:
            return None
        return payment_schedule(quote.amount, quote.annual_rate, quote.term_months)
