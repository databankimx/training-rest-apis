# The Schedule

The schedule is a read of a quote's terms, not a stored thing. The store keeps a quote's amount, rate, and term, and `schedule` builds the rows from those terms with the rules from Chapter 0. Nothing about the schedule is saved, so there's no second copy to fall out of step with the quote.

The first row's payment is 860.66, and the last row's payment is 860.70. Every row in between is 860.66. The final payment absorbs the rounding differences from the earlier rows, so the balance ends at exactly 0.00. The endpoint for this returns `404 Not Found` when the quote doesn't exist, because a schedule belongs to a quote, and it can't exist without one.

## Try it

The example creates a quote, builds its schedule, and prints the first payment, the last payment, and the balance after the last payment. The output is `860.66 860.70 0.00`.

~~~examples readonly
```csharp
using LoanCalculator;

var store = new QuoteStore();
var quote = store.Create(10000m, 0.06m, 12);
var rows = store.Schedule(quote.Id)!;
Console.WriteLine($"{rows[0].Payment} {rows[^1].Payment} {rows[^1].RemainingBalance}");
```
```python
from decimal import Decimal
from loancalculator.store import QuoteStore

store = QuoteStore()
quote = store.create(Decimal("10000"), Decimal("0.06"), 12)
rows = store.schedule(quote.id)
print(rows[0]["Payment"], rows[-1]["Payment"], rows[-1]["RemainingBalance"])
```
```javascript
import { QuoteStore } from './loancalculator/store.js';

const store = new QuoteStore();
const quote = store.create(10000, 0.06, 12);
const rows = store.schedule(quote.id);
console.log(rows[0].Payment.toFixed(2), rows[11].Payment.toFixed(2), rows[11].RemainingBalance.toFixed(2));
```
~~~

## The library code behind these calls

The examples above call the library. Here is the code that runs inside those calls, in each language.

~~~examples readonly
```csharp
// From samples/csharp/LoanCalculator/QuoteStore.cs
    public IReadOnlyList<PaymentRow>? Schedule(string id)
    {
        var quote = Get(id);
        if (quote is null)
        {
            return null;
        }
        return Payment.ScheduleFor(quote.Amount, quote.AnnualRate, quote.TermMonths);
    }
```
```python
# From samples/python/loancalculator/store.py
    def schedule(self, quote_id) -> list[dict] | None:
        quote = self.get(quote_id)
        if quote is None:
            return None
        return payment_schedule(quote.amount, quote.annual_rate, quote.term_months)
```
```javascript
// From samples/javascript/loancalculator/store.js
  schedule(quoteId) {
    const quote = this.get(quoteId);
    if (quote === null) return null;
    return paymentSchedule(quote.amount, quote.annualRate, quote.termMonths);
  }
```
~~~

---
