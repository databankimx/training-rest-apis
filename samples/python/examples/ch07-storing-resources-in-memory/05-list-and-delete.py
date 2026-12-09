from decimal import Decimal
from loancalculator.store import QuoteStore

store = QuoteStore()
first = store.create(Decimal("10000"), Decimal("0.06"), 12)
store.create(Decimal("12000"), Decimal("0.05"), 24)
print(len(store.list_all()))
store.delete(first.id)
print(store.get(first.id) is None, len(store.list_all()))
