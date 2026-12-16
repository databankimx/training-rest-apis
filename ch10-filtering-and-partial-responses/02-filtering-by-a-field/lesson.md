# Filtering by a Field

~~~paths
@all
A filter is a query value that keeps only the quotes matching it. `Status=Accepted` keeps the accepted quotes, and `TermMonths=12` keeps the quotes with a 12-month term. A filter that matches nothing answers `200 OK` with an empty `Quotes` list. An empty result is a valid answer, not a mistake.

Only the names the server knows are allowed. Any other query name answers `400 Bad Request`, with a message for each one. Without that check, a typo like `Color=red` would be ignored, and the caller would get back every quote and never know why.

The check runs against a list of names, so the names that are allowed are in one place.

> **Common mistake: a page link that drops the filter.** This step's `Next` link is built from the page and page size only. Page 2 of a filtered list would come back unfiltered. Step 4 fixes that, and it's worth remembering when you read this code.

The complete files for this step are in the Complete files lesson after this one.

@csharp
The allowed names are listed once:

```csharp
private static readonly string[] AllowedQuery = { "page", "pageSize", "sort", "after", "Status", "TermMonths" };
```

The route checks each query name against that list:

```csharp
var unknown = Request.Query.Keys.Where(name => !AllowedQuery.Contains(name)).ToList();
```

Each filter keeps the matching quotes:

```csharp
var status = Param("Status");
if (status is not null)
{
    result = result.Where(quote => quote.Status == status).ToList();
}
```

@python
The allowed names are listed once:

```python
ALLOWED_QUERY = {"page", "pageSize", "sort", "after", "Status", "TermMonths"}
```

The route checks each query name against that list:

```python
unknown = [name for name in query.keys() if name not in ALLOWED_QUERY]
```

Each filter keeps the matching quotes:

```python
status = query.get("Status")
if status is not None:
    quotes = [quote for quote in quotes if quote["Status"] == status]
```

@javascript
The allowed names are listed once:

```javascript
const ALLOWED_QUERY = ["page", "pageSize", "sort", "after", "Status", "TermMonths"];
```

The route checks each query name against that list:

```javascript
const unknown = Object.keys(req.query).filter((name) => !ALLOWED_QUERY.includes(name));
```

Each filter keeps the matching quotes:

```javascript
if (query.Status !== undefined) result = result.filter((quote) => quote.Status === query.Status);
```

Send `GET /loan-quotes?Status=Accepted`. You should see quotes 5, 10, 15 and 20. Then send `GET /loan-quotes?Color=red`, and you get `400 Bad Request` with the message `Unknown query parameter: Color.`
~~~
