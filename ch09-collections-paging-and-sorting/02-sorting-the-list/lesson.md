# Sorting the List

~~~paths
@all
Id order is a sensible default, but a caller often wants the list another way: the biggest amounts first, or the shortest terms. The `sort` parameter asks for that. It names a field, and a minus sign in front reverses the order.

Only five fields can be sorted: `Id`, `Amount`, `AnnualRate`, `TermMonths`, and `MonthlyPayment`. Any other name answers `400 Bad Request`, because the caller asked for something the server doesn't know how to do.

Quotes can share a value. Several quotes have a term of 12 months, and without a rule their order would depend on the server. Ties are broken by Id, so the same request always gives the same answer. That matters once paging starts.

The complete files for this step are in the Complete files lesson after this one.

@csharp
The helper sorts by Id first, then by the field. The minus sign picks the direction:

```csharp
var byId = quotes.OrderBy(quote => quote.Id, StringComparer.Ordinal);
Func<Quote, IComparable> key = field switch
{
    "Amount" => quote => quote.Amount,
    ...
};
return (descending ? byId.OrderByDescending(key) : byId.OrderBy(key)).ToList();
```

* The Id sort comes first, so quotes with the same value keep their Id order.
* `OrderBy` and `OrderByDescending` are stable, so that tie order survives the second sort.
* A field that isn't in `Sortable` makes the helper return `null`, and the route answers `400`.

@python
The helper sorts by Id first, then by the field:

```python
by_id = sorted(quotes, key=lambda quote: quote["Id"])
return sorted(by_id, key=lambda quote: quote[field], reverse=descending)
```

* `reverse=True` keeps equal items in the order they already had, so the Id order survives.
* The minus sign is the only thing that sets `descending`.

@javascript
The helper sorts by Id first, then by the field:

```javascript
const byId = [...quotes].sort((a, b) => compareValues(a.Id, b.Id));
return byId.sort((a, b) => direction * compareValues(a[field], b[field]));
```

* JavaScript's sort is stable, so quotes with the same value keep their Id order.
* `direction` is `-1` for a minus sign, which flips the comparison.

Send `GET /loan-quotes?sort=Amount`. The first quote is `00000000-0000-4000-8000-000000000001`, the smallest amount. Send `GET /loan-quotes?sort=-Amount`, and the first quote is `00000000-0000-4000-8000-000000000024`. Send `GET /loan-quotes?sort=Status`, and you get `400 Bad Request`.
~~~
