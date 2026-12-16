# Combining Filters

~~~paths
@all
Filters combine with AND. `Status=Open&TermMonths=12&minAmount=20000` keeps only the quotes that match all three. Each filter only removes quotes, so adding one never brings a quote back.

The order of the work matters. The server filters first, then sorts, then pages. If it paged first, a page could hold quotes that the filter would have removed, and the page would come back short or empty while other matching quotes sat on the next page. `TotalCount` is the count after filtering, so the caller's page count matches the list it asked for.

This step also fixes the link from the last step. The `Next` link now keeps every other query value the caller sent, and it sets `page` last. Page 2 of a filtered list stays filtered.

The complete files for this step are in the Complete files lesson after this one.

@csharp
The next page's address is built from the query the caller sent:

```csharp
var parts = Request.Query.Where(pair => pair.Key != "page").Select(pair => $"{pair.Key}={Uri.EscapeDataString(pair.Value.ToString())}").ToList();
parts.Add($"page={page}");
return "/loan-quotes?" + string.Join("&", parts);
```

* Every query value except `page` is copied across, so the filters survive.
* `page` is added last, with the next page number.

@python
The next page's address is built from the query the caller sent:

```python
pairs = [(name, value) for name, value in query.multi_items() if name != "page"]
pairs.append(("page", str(page)))
return "/loan-quotes?" + urlencode(pairs)
```

* Every query value except `page` is copied across, so the filters survive.
* `page` is added last, with the next page number.

@javascript
The next page's address is built from the query the caller sent:

```javascript
for (const [name, value] of Object.entries(query)) {
  if (name !== "page") params.set(name, String(value));
}
params.set("page", String(page));
```

* Every query value except `page` is copied across, so the filters survive.
* `page` is set last, with the next page number.

Send `GET /loan-quotes?Status=Open&page=2&pageSize=10`. `TotalCount` is 21, and `Next` is `/loan-quotes?Status=Open&pageSize=10&page=3`. Then send that `Next` address, and you get the last open quote, with no `Next`.
~~~
