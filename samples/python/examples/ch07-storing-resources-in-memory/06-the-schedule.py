from decimal import Decimal
from loancalculator.store import QuoteStore

store = QuoteStore()
quote = store.create(Decimal("10000"), Decimal("0.06"), 12)
rows = store.schedule(quote.id)
print(rows[0]["Payment"], rows[-1]["Payment"], rows[-1]["RemainingBalance"])
