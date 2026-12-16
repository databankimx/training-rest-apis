# Page Size Limits

~~~paths
@all
A caller can ask for any page size it likes, and a page size of 500,000 would send the whole store in one answer, which defeats the point of paging. So the server sets two rules. A missing page size uses a default of 10. A page size above the maximum of 100 is refused.

Refusing is better than quietly cutting the number down. A caller that asks for 500 and gets 100 can't tell whether it has everything it needs. A `400 Bad Request` with a message tells it the rule, so it can ask for a valid number.

The same rule applies to a page that isn't a whole number, or a page or page size of zero. Those are shape problems in the query string, so they answer `400 Bad Request` with an Errors list.

The complete files for this step are in the Complete files lesson after this one.

@csharp
The check reads one number and returns either the value or its errors:

```csharp
private static (int Value, List<string> Errors) ParsePositive(string? text, string name, int fallback, int maximum = int.MaxValue)
```

* A missing value returns the fallback, with no errors.
* A value that isn't a whole number, or is below 1, returns an error.
* A value above the maximum returns an error that names the maximum.

The route checks both numbers, then answers `400` if either one failed:

```csharp
if (errors.Count > 0)
{
    return Rejected(400, null, errors);
}
```

@python
The check reads one number and returns either the value or its errors:

```python
def parse_positive(text, name, default, maximum=None):
    if text is None or text == "":
        return default, []
    if not text.isdigit() or int(text) < 1:
        return None, [f"{name} must be a whole number of 1 or more."]
    value = int(text)
    if maximum is not None and value > maximum:
        return None, [f"{name} must be {maximum} or less."]
    return value, []
```

* A missing value returns the default, with no errors.
* A value that isn't a whole number, or is below 1, returns an error.
* A value above the maximum returns an error that names the maximum.

The route answers `400` if either number failed:

```python
if errors:
    return rejected(400, None, errors)
```

@javascript
The check reads one number and returns either the value or its errors:

```javascript
function parsePositive(text, name, fallback, maximum) {
  if (text === undefined || text === "") return { value: fallback, errors: [] };
  if (typeof text !== "string" || !/^\d+$/.test(text) || Number(text) < 1) {
    return { value: null, errors: [`${name} must be a whole number of 1 or more.`] };
  }
  if (maximum !== undefined && Number(text) > maximum) {
    return { value: null, errors: [`${name} must be ${maximum} or less.`] };
  }
  return { value: Number(text), errors: [] };
}
```

* A missing value returns the fallback, with no errors.
* A value that isn't a whole number, or is below 1, returns an error.
* A value above the maximum returns an error that names the maximum.

The route answers `400` if either number failed:

```javascript
if (errors.length > 0) return rejected(res, 400, null, errors);
```

Send `GET /loan-quotes?pageSize=500`. You should see `400 Bad Request`, with the message `pageSize must be 100 or less.`
~~~
