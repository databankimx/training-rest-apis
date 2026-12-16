# Range Filters

~~~paths
@all
Equality isn't enough for amounts and payments. A caller wants quotes between two numbers. `minAmount` and `maxAmount` keep the quotes whose amount falls in the range, and the same pattern works for `minMonthlyPayment` and `maxMonthlyPayment`. Either bound can be left out.

The two bounds are checked together. A minimum above the maximum answers `400 Bad Request`, because no quote could ever match. A value that isn't a number also answers `400`, with a message that names the parameter.

Both bounds are inclusive. A quote with an amount of exactly 60000 matches `minAmount=60000`.

The complete files for this step are in the Complete files lesson after this one.

@csharp
Each range is parsed, and the two bounds are compared:

```csharp
decimal? low = ParseNumber(lowText, lowName, errors);
decimal? high = ParseNumber(highText, highName, errors);
if (low is not null && high is not null && low > high)
{
    errors.Add($"{lowName} can't be more than {highName}.");
}
```

* `ParseNumber` returns `null` when the value is missing, and adds an error when it isn't a number.
* The `Func<Quote, decimal>` argument lets one function filter by amount or by payment.

@python
Each range is parsed, and the two bounds are compared:

```python
low_value = parse_number(low, low_name, errors) if low is not None else None
high_value = parse_number(high, high_name, errors) if high is not None else None
if low_value is not None and high_value is not None and low_value > high_value:
    errors.append(f"{low_name} can't be more than {high_name}.")
```

* `parse_number` adds an error when the value isn't a number.
* The same function filters by amount or by payment, because the field is passed in.

@javascript
Each range is parsed, and the two bounds are compared:

```javascript
const low = query[lowName] === undefined ? null : parseNumber(query[lowName], lowName, errors);
const high = query[highName] === undefined ? null : parseNumber(query[highName], highName, errors);
if (low !== null && high !== null && low > high) errors.push(`${lowName} can't be more than ${highName}.`);
```

* `parseNumber` adds an error when the value isn't a number.
* The same function filters by amount or by payment, because the field is passed in.

Send `GET /loan-quotes?minAmount=20000&maxAmount=30000`. You should see quotes 7 to 11. Then send `GET /loan-quotes?minAmount=60000&maxAmount=5000`, and you get `400 Bad Request`.
~~~
