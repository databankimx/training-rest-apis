# The Store

The store is a dictionary. Its keys are quote ids, and its values are quotes. At this level, that's all a store is: a place to put a value under a key and get it back.

A quote is the store's record of one calculation. It holds the `Id`, the three loan terms, and the monthly payment. The library's `QuoteStore` keeps quotes this way in `store.py`, `store.js`, and `QuoteStore.cs`. Its `create` method works out the payment, gives the quote an `Id`, and keeps it. Its `get` method looks a quote up by its `Id`, and it returns nothing when the `Id` isn't in the store.

The method names follow each language's rules. C# uses `Create` and `Get`, in PascalCase, and Python and JavaScript use `create` and `get`.

## Try it

Run the example. It creates one quote and reads its payment back. The payment is the same 860.66 you worked out in Chapter 0, because the store calls the same formula. The `Id` is different every time you run it, and that's the point of the previous step.

~~~examples readonly
```csharp
using LoanCalculator;

var store = new QuoteStore();
var quote = store.Create(10000m, 0.06m, 12);
Console.WriteLine(store.Get(quote.Id)!.MonthlyPayment);
```
```python
from decimal import Decimal
from loancalculator.store import QuoteStore

store = QuoteStore()
quote = store.create(Decimal("10000"), Decimal("0.06"), 12)
print(store.get(quote.id).monthly_payment)
```
```javascript
import { QuoteStore } from './loancalculator/store.js';

const store = new QuoteStore();
const quote = store.create(10000, 0.06, 12);
console.log(store.get(quote.id).monthlyPayment.toFixed(2));
```
~~~

## The library code behind these calls

The examples above call the library. Here is the code that runs inside those calls, in each language.

~~~examples readonly
```csharp
// From samples/csharp/LoanCalculator/QuoteStore.cs
public sealed record Quote(string Id, decimal Amount, decimal AnnualRate, int TermMonths, decimal MonthlyPayment);

    public Quote Create(decimal amount, decimal annualRate, int termMonths)
    {
        var quote = new Quote(Guid.NewGuid().ToString(), amount, annualRate, termMonths,
            Payment.MonthlyPaymentFor(amount, annualRate, termMonths));
        lock (_lock)
        {
            _quotes[quote.Id] = quote;
        }
        return quote;
    }

    public Quote? Get(string id)
    {
        lock (_lock)
        {
            return _quotes.TryGetValue(id, out var quote) ? quote : null;
        }
    }
```
```python
# From samples/python/loancalculator/store.py
@dataclass(frozen=True)
class Quote:
    id: str
    amount: Decimal
    annual_rate: Decimal
    term_months: int
    monthly_payment: Decimal

    def create(self, amount, annual_rate, term_months) -> Quote:
        quote = Quote(str(uuid.uuid4()), amount, annual_rate, term_months,
                      monthly_payment(amount, annual_rate, term_months))
        with self._lock:
            self._quotes[quote.id] = quote
        return quote

    def get(self, quote_id) -> Quote | None:
        with self._lock:
            return self._quotes.get(quote_id)
```
```javascript
// From samples/javascript/loancalculator/store.js
  create(amount, annualRate, termMonths) {
    const quote = {
      id: randomUUID(),
      amount,
      annualRate,
      termMonths,
      monthlyPayment: monthlyPayment(amount, annualRate, termMonths),
    };
    this.#quotes.set(quote.id, quote);
    return quote;
  }

  get(quoteId) {
    return this.#quotes.get(quoteId) ?? null;
  }
```
~~~

---
