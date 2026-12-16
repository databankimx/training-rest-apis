# Partial Responses

~~~paths
@all
A caller often needs two fields from each quote, not all six. `fields=Id,Amount` returns only those fields for each quote, which makes the answer smaller and says exactly what the caller asked for.

`Id` is always included, even when the caller leaves it out. Without it, a caller that asks for `fields=Amount` couldn't tell which quote each amount belongs to.

Field names are checked against a list. An unknown name answers `400 Bad Request`, with a message for each one, the same as an unknown query name.

Shaping happens last, after filtering, sorting and paging, so the rest of the answer, such as `TotalCount` and `Next`, is unchanged.

The complete files for this step are in the Complete files lesson after this one.

@csharp
Each quote becomes a dictionary with only the requested fields. `Id` goes first:

```csharp
var names = new List<string> { "Id" };
names.AddRange(requested.Where(name => name != "Id"));
return quotes.Select(quote => (object)names.ToDictionary(name => name, name => FieldValue(quote, name))).ToList();
```

* `Id` is always the first name, and a second `Id` in the request is ignored.
* `FieldValue` picks the value for each name, so the field list is in one place.

@python
Each quote becomes a dictionary with only the requested fields. `Id` goes first:

```python
names = ["Id"] + [name for name in requested if name != "Id"]
return [{name: quote[name] for name in names} for quote in quotes]
```

* `Id` is always the first name, and a second `Id` in the request is ignored.
* A dictionary holds only the named fields, so nothing else is sent.

@javascript
Each quote becomes an object with only the requested fields. `Id` goes first:

```javascript
const names = ["Id", ...requested.filter((name) => name !== "Id")];
return quotes.map((quote) => Object.fromEntries(names.map((name) => [name, quote[name]])));
```

* `Id` is always the first name, and a second `Id` in the request is ignored.
* `Object.fromEntries` builds an object from only the named fields.

Send `GET /loan-quotes?Status=Accepted&fields=Amount`. You should see four quotes, and each one has only `Id` and `Amount`. Then send `GET /loan-quotes?fields=Color`, and you get `400 Bad Request`.
~~~
