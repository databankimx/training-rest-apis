# Create, Read, and Update

Create and read are the two operations you've already seen. Update is the third, and it's the one that needs the most care.

`update` takes an `Id` and the new terms. It works out the payment for the new terms and replaces the stored quote. The `Id` stays the same, because the quote is still the same quote with different terms. When the `Id` isn't in the store, `update` returns nothing, and the endpoint answers `404 Not Found`.

The store doesn't check the terms. The endpoint checks them first, in the order from Chapter 6, and it returns `400 Bad Request` before the store is called. The store trusts what it's given, so the checks have to happen before the call. If they don't, a bad term can reach the payment formula, and the formula has no sensible answer for a term of 0.

## Try it

The example creates a quote, reads its payment, updates it to a larger loan over a longer term, and prints the new term and payment. The new payment is 526.46, and the `Id` doesn't change.

~~~examples readonly
```csharp
using LoanCalculator;

var store = new QuoteStore();
var quote = store.Create(10000m, 0.06m, 12);
Console.WriteLine(store.Get(quote.Id)!.MonthlyPayment);
var updated = store.Update(quote.Id, 12000m, 0.05m, 24)!;
Console.WriteLine($"{updated.TermMonths} {updated.MonthlyPayment}");
```
```python
from decimal import Decimal
from loancalculator.store import QuoteStore

store = QuoteStore()
quote = store.create(Decimal("10000"), Decimal("0.06"), 12)
print(store.get(quote.id).monthly_payment)
updated = store.update(quote.id, Decimal("12000"), Decimal("0.05"), 24)
print(updated.term_months, updated.monthly_payment)
```
```javascript
import { QuoteStore } from './loancalculator/store.js';

const store = new QuoteStore();
const quote = store.create(10000, 0.06, 12);
console.log(store.get(quote.id).monthlyPayment.toFixed(2));
const updated = store.update(quote.id, 12000, 0.05, 24);
console.log(updated.termMonths, updated.monthlyPayment.toFixed(2));
```
~~~

## The library code behind these calls

The examples above call the library. Here is the code that runs inside those calls, in each language.

~~~examples readonly
```csharp
// From samples/csharp/LoanCalculator/QuoteStore.cs
    public Quote? Update(string id, decimal amount, decimal annualRate, int termMonths)
    {
        lock (_lock)
        {
            if (!_quotes.ContainsKey(id))
            {
                return null;
            }
            var quote = new Quote(id, amount, annualRate, termMonths,
                Payment.MonthlyPaymentFor(amount, annualRate, termMonths));
            _quotes[id] = quote;
            return quote;
        }
    }
```
```python
# From samples/python/loancalculator/store.py
    def update(self, quote_id, amount, annual_rate, term_months) -> Quote | None:
        with self._lock:
            if quote_id not in self._quotes:
                return None
            quote = Quote(quote_id, amount, annual_rate, term_months,
                          monthly_payment(amount, annual_rate, term_months))
            self._quotes[quote_id] = quote
            return quote
```
```javascript
// From samples/javascript/loancalculator/store.js
  update(quoteId, amount, annualRate, termMonths) {
    if (!this.#quotes.has(quoteId)) return null;
    const quote = {
      id: quoteId,
      amount,
      annualRate,
      termMonths,
      monthlyPayment: monthlyPayment(amount, annualRate, termMonths),
    };
    this.#quotes.set(quoteId, quote);
    return quote;
  }
```
~~~

---
