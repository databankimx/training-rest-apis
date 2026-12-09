from decimal import Decimal
from loancalculator.store import QuoteStore

store = QuoteStore()
quote = store.create(Decimal("10000"), Decimal("0.06"), 12)
print(store.get(quote.id).monthly_payment)
updated = store.update(quote.id, Decimal("12000"), Decimal("0.05"), 24)
print(updated.term_months, updated.monthly_payment)
