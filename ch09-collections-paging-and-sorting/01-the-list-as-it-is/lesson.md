# The List as It Is

~~~paths
@all
A list that returns every item works when there are only a few. The answer grows with the store, and the caller gets all of it whether it needs it or not.

The store now holds 25 quotes: the quote from Chapter 7, and 24 generated ones. Send `GET /loan-quotes` and look at the answer. All 25 come back in one response.

The list is in Id order. The store doesn't keep an order of its own, so the list sorts the quotes before it answers. Keep that in mind: pages depend on the order staying the same.

The complete files for this step are in the Complete files lesson after this one.

@csharp
The store sorts the quotes by Id every time the list is asked for:

```csharp
public static IReadOnlyList<Quote> All() => quotes.Values.OrderBy(quote => quote.Id, StringComparer.Ordinal).ToList();
```

* `OrderBy` puts the quotes in order of their Id text.
* `StringComparer.Ordinal` compares the characters as they are, so the order is the same on every computer.

The list route hands that whole list back:

```csharp
return StatusCode(200, new { RequestId = (string?)null, Success = true, Errors = new List<string>(), Quotes = QuoteStore.All() });
```

@python
The store sorts the quotes by Id:

```python
def all_quotes() -> list[dict]:
    return sorted(_quotes.values(), key=lambda quote: quote["Id"])
```

* `sorted` returns a new list in Id order. The dictionary itself is not reordered.
* The sort key is the Id text, so every request sees the same order.

The list route answers with all of them:

```python
return JSONResponse(envelope(None, Quotes=store.all_quotes()))
```

@javascript
The store sorts the quotes by Id:

```javascript
return [...quotes.values()].sort((a, b) => (a.Id < b.Id ? -1 : a.Id > b.Id ? 1 : 0));
```

* The spread copies the quotes out of the map, so the map itself isn't reordered.
* The comparison puts the smaller Id first.

The list route answers with all of them:

```javascript
res.json(answer(null, { Quotes: allQuotes() }));
```

Send `GET /loan-quotes`. You should see 25 quotes. The first Id is `00000000-0000-4000-8000-000000000001`, and the last is the Chapter 7 quote, `7c9e6679-7425-40de-944b-e07fc1f90ae7`.
~~~
