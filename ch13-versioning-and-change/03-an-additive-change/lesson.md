# An Additive Change

~~~paths
@all
An additive change adds something new and removes nothing. A new field is the usual example. A caller that reads only the fields it knows never notices the new one, so the change breaks nobody.

Renaming a field, removing one, or changing what a field means is not additive. Those break callers, and the next two steps show how to make them safely.

This step adds `TotalPaid` to the answers for a quote: the monthly payment times the number of months. The field is new, so every version gets it. The change is safe because the earlier fields keep their names and their values.

The complete files for this step are in the Complete files lesson after this one.

@csharp
The `Answer` method adds the field to every quote answer:

```csharp
TotalPaid = Math.Round(quote.MonthlyPayment * quote.TermMonths, 2),
```

* `Math.Round` rounds the value to two decimal places, so money is shown in cents.

@python
A helper adds the field to a copy of the quote, so the stored quote doesn't change:

```python
def with_total(quote: dict) -> dict:
    return {**quote, "TotalPaid": round(quote["MonthlyPayment"] * quote["TermMonths"], 2)}
```

* `{**quote, ...}` copies every field, then adds `TotalPaid`.
* Each answer that returns a quote passes it through `with_total`.

@javascript
The same helper, in JavaScript:

```javascript
function withTotal(quote) {
  return { ...quote, TotalPaid: Math.round(quote.MonthlyPayment * quote.TermMonths * 100) / 100 };
}
```

* The spread (`...quote`) copies the fields, the same way the Python dictionary does.

Send `GET /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7`. The answer still has `Id` and `MonthlyPayment`, the same as before, and it now has `TotalPaid` with the value `10327.92`. A client that never reads `TotalPaid` works exactly as it did.
~~~
