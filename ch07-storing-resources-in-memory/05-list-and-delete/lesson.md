# List and Delete

`list_all` returns every quote in the store. It's the simplest read there is, and it's also the most dangerous one. A store that grows for a year returns a year of quotes in one answer. Chapter 9 adds paging to fix that, and this step returns everything on purpose, so you can see the problem before the fix.

`delete` removes one quote and returns whether it found one. The first delete of an `Id` returns true. A second delete of the same `Id` returns false, because there's nothing left to remove. The endpoint turns that into `204 No Content` for the first call and `404 Not Found` for the second, as Chapter 4 showed. The quote is gone after either call, so the end state is the same, which is what makes `DELETE` idempotent.

## Try it

The example creates two quotes, lists them, deletes the first one, and checks that it's gone. The output is `2`, then `True 1`.

~~~examples readonly
```csharp
using LoanCalculator;

var store = new QuoteStore();
var first = store.Create(10000m, 0.06m, 12);
store.Create(12000m, 0.05m, 24);
Console.WriteLine(store.ListAll().Count);
store.Delete(first.Id);
Console.WriteLine($"{store.Get(first.Id) is null} {store.ListAll().Count}");
```
```python
from decimal import Decimal
from loancalculator.store import QuoteStore

store = QuoteStore()
first = store.create(Decimal("10000"), Decimal("0.06"), 12)
store.create(Decimal("12000"), Decimal("0.05"), 24)
print(len(store.list_all()))
store.delete(first.id)
print(store.get(first.id) is None, len(store.list_all()))
```
```javascript
import { QuoteStore } from './loancalculator/store.js';

const store = new QuoteStore();
const first = store.create(10000, 0.06, 12);
store.create(12000, 0.05, 24);
console.log(store.listAll().length);
store.delete(first.id);
console.log(store.get(first.id) === null, store.listAll().length);
```
~~~

## The library code behind these calls

The examples above call the library. Here is the code that runs inside those calls, in each language.

~~~examples readonly
```csharp
// From samples/csharp/LoanCalculator/QuoteStore.cs
    public IReadOnlyList<Quote> ListAll()
    {
        lock (_lock)
        {
            return _quotes.Values.ToList();
        }
    }

    public bool Delete(string id)
    {
        lock (_lock)
        {
            return _quotes.Remove(id);
        }
    }
```
```python
# From samples/python/loancalculator/store.py
    def list_all(self) -> list[Quote]:
        with self._lock:
            return list(self._quotes.values())

    def delete(self, quote_id) -> bool:
        with self._lock:
            return self._quotes.pop(quote_id, None) is not None
```
```javascript
// From samples/javascript/loancalculator/store.js
  listAll() {
    return [...this.#quotes.values()];
  }

  delete(quoteId) {
    return this.#quotes.delete(quoteId);
  }
```
~~~

---
