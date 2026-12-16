# A Breaking Change Behind a New Version

~~~paths
@all
Version 2 renames `MonthlyPayment` to `Payment`. Renaming a field breaks any caller that reads the old name. So the rename goes into a new version, and version 1 keeps the old name for the callers that still use it.

The server picks the version for each request. A path version wins. Otherwise the header decides, and a request with no header gets version 1. The helper below does that choice in one place, so every route uses the same rule.

Two details keep the caches honest. The ETag doesn't change between versions, but the bodies do, so the read answer sends `Vary: Api-Version`. That tells a cache the answer depends on the header. A retried create with a key also takes the version into its fingerprint, so a key used with a different version is refused as a different request.

The complete files for this step are in the Complete files lesson after this one.

@csharp
The answer is built for the version asked for:

```csharp
if (version == "2")
{
    return new
    {
        RequestId = requestId,
        Success = true,
        Errors = new List<string>(),
        quote.Id,
        quote.Amount,
        quote.AnnualRate,
        quote.TermMonths,
        Payment = quote.MonthlyPayment,
        quote.Status,
        TotalPaid = totalPaid,
    };
}
```

* The version 2 answer uses the new name. Version 1 keeps `MonthlyPayment`.

@python
The rename happens in one function, on a copy:

```python
def for_version(quote: dict, version: str) -> dict:
    if version != "2" or "MonthlyPayment" not in quote:
        return quote
    renamed = dict(quote)
    renamed["Payment"] = renamed.pop("MonthlyPayment")
    return renamed
```

* `renamed.pop` removes the old name and returns its value, which is stored under the new name.
* Each route with a quote in its answer passes the quote through `for_version`.

@javascript
The same rename in JavaScript, using destructuring:

```javascript
function forVersion(quote, version) {
  if (version !== "2" || !("MonthlyPayment" in quote)) return quote;
  const { MonthlyPayment, ...rest } = quote;
  return { ...rest, Payment: MonthlyPayment };
}
```

* `...rest` copies the other fields, so only the one name changes.

Send `GET /v2/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7`. The answer has `Payment` with the value `860.66`, and no `MonthlyPayment`. Then send `GET /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7`. That answer still has `MonthlyPayment`.
~~~
