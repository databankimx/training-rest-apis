# Cursor Paging

~~~paths
@all
Offset paging has a weakness. Suppose a caller reads page 2, and then a new quote is added at the front of the list. Every quote moves down one place, so the first quote of the old page 2 is now the last quote of page 1, and the caller sees it twice. Or a quote is removed, and the caller misses one. The page number was a position, and positions move.

Cursor paging names the last item the caller saw, instead of a position. The caller says `after` and an Id, and the server answers with the quotes that come after that Id in the order. The Id doesn't move when the list changes, so the next page still starts in the right place.

The answer gives a `NextCursor`, which is the Id of the last quote on the page. The caller sends it back as `after` to get the next page. On the last page, `NextCursor` is `null`.

The caller sends `after` or `page`, never both. Sending both answers `400 Bad Request`, because the server can't tell which one the caller meant. An `after` value that isn't the Id of a quote on the list also answers `400`. The cursor names a quote, not a position, so it works with any `sort`: the same `after` Id picks up the next page in whatever order the caller asked for.

The complete files for this step are in the Complete files lesson after this one.

@csharp
The route checks for `after` first, because its presence decides which kind of paging the caller wants:

```csharp
if (after is not null)
{
    if (page is not null)
    {
        return Rejected(400, null, new List<string> { "Send either page or after, not both." });
    }
```

The start is the quote after the one named, and the next cursor is the last Id on the page:

```csharp
int index = quotes.Select(quote => quote.Id).ToList().IndexOf(after);
start = index + 1;
...
string? nextCursor = start + size < quotes.Count && found.Count > 0 ? found[^1].Id : null;
```

@python
The route checks for `after` first, because its presence decides which kind of paging the caller wants:

```python
if "after" in request.query_params:
    if "page" in request.query_params:
        return rejected(400, None, ["Send either page or after, not both."])
    after = request.query_params["after"]
```

The start is the quote after the one named, and the next cursor is the last Id on the page:

```python
ids = [quote["Id"] for quote in quotes]
start = ids.index(after) + 1
...
next_cursor = items[-1]["Id"] if start + page_size < len(quotes) and items else None
```

@javascript
The route checks for `after` first, because its presence decides which kind of paging the caller wants:

```javascript
if ("after" in req.query) {
  if ("page" in req.query) return rejected(res, 400, null, ["Send either page or after, not both."]);
  const after = req.query.after;
```

The start is the quote after the one named, and the next cursor is the last Id on the page:

```javascript
const index = quotes.findIndex((quote) => quote.Id === after);
start = index + 1;
...
const nextCursor = start + size.value < quotes.length && items.length > 0 ? items[items.length - 1].Id : null;
```

Send `GET /loan-quotes?after=00000000-0000-4000-8000-000000000010`. You should see quotes 11 to 20, and `NextCursor` is `00000000-0000-4000-8000-000000000020`. Then send `GET /loan-quotes?after=00000000-0000-4000-8000-000000000020`. It holds the last five quotes, and `NextCursor` is `null`.
~~~
