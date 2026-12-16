# Offset Paging

~~~paths
@all
Offset paging asks for a page by number. The caller says which page it wants, and how many quotes go on a page. The server skips the quotes before that page and returns the ones on it.

For a page size of 10, page 1 holds items 1 to 10, page 2 holds items 11 to 20, and page 3 holds items 21 to 30. The arithmetic that finds the start is `(page - 1) * pageSize`.

The answer tells the caller where it is: the page it got, the page size, and the total number of quotes. The caller can then ask for the next page without counting.

The complete files for this step are in the Complete files lesson after this one.

@csharp
The route reads the two numbers from the query string, and a missing one gets a fallback:

```csharp
public IActionResult ListQuotes([FromQuery] string? page, [FromQuery] string? pageSize)
```

* `[FromQuery]` reads `page` and `pageSize` from the address after the question mark.
* `ToInt` uses the fallback when a number is missing or isn't a whole number. Step 3 replaces this with real checks.

The skip and take are the offset arithmetic:

```csharp
var items = quotes.Skip((pageNumber - 1) * size).Take(size).ToList();
```

@python
The route reads the two numbers from the query string:

```python
page = to_int(request.query_params.get("page"), 1)
page_size = to_int(request.query_params.get("pageSize"), DEFAULT_PAGE_SIZE)
```

* `to_int` uses the default when a value is missing or isn't a whole number.
* `request.query_params` holds everything after the question mark.

The slice is the offset arithmetic:

```python
start = (page - 1) * page_size
return JSONResponse(envelope(None, Quotes=quotes[start:start + page_size], Page=page, PageSize=page_size, TotalCount=len(quotes)))
```

@javascript
The route reads the two numbers from the query string:

```javascript
const page = toInt(req.query.page, 1);
const pageSize = toInt(req.query.pageSize, DEFAULT_PAGE_SIZE);
```

* `toInt` uses the default when a value is missing or isn't a whole number.
* `req.query` holds everything after the question mark.

The slice is the offset arithmetic:

```javascript
const start = (page - 1) * pageSize;
res.json(answer(null, { Quotes: quotes.slice(start, start + pageSize), Page: page, PageSize: pageSize, TotalCount: quotes.length }));
```

Send `GET /loan-quotes?page=2&pageSize=10`. You should see quotes 11 to 20. The answer says `"Page": 2` and `"TotalCount": 25`.
~~~
