# If-Match on Accept

~~~paths
@all
Caching helps reads. Writes need something else. Suppose a client reads a quote and sees it `Open`. While it's thinking, another client accepts the quote. If the first client accepts too, the server has no way to tell that the quote changed underneath it. A plain `409 Conflict` says the quote is already accepted, but it doesn't say the client was looking at an old version.

`If-Match` closes that gap. The client sends the ETag it last saw. If the quote's ETag is different now, the server answers `412 Precondition Failed` and accepts nothing. Without an `If-Match` header, the accept works as it did before.

The server checks in this order: the quote must exist (404), its ETag must match if one was sent (412), and it must not already be accepted (409). The order matters. A client with an old ETag gets the 412 it needs to read the quote again, not a 409 that hides the change.

The complete files for this step are in the Complete files lesson after this one.

@csharp
The accept route checks the header before it checks for an earlier accept:

```csharp
Quote? quote = QuoteStore.Find(id);
if (quote is null)
{
    return Rejected(404, requestId, new List<string> { "No quote has that Id." });
}
string ifMatch = Request.Headers["If-Match"].ToString();
if (ifMatch != "" && ifMatch != QuoteEtag(quote))
{
    return Rejected(412, requestId, new List<string> { "The quote has changed since you last read it." });
}
```

* An empty `ifMatch` means the client didn't send the header, so the check is skipped.
* `Rejected` from Chapter 6 sends the error shape with status 412.

@python
The accept route looks the quote up once, then checks the header:

```python
quote = store.find(quote_id)
if quote is None:
    return rejected(404, request_id, ["No quote has that Id."])
tag = request.headers.get("if-match")
if tag is not None and tag != quote_etag(quote):
    return rejected(412, request_id, ["The quote has changed since you last read it."])
```

* `request.headers.get("if-match")` returns `None` when the header is missing, and the check is skipped.
* The same quote object gives both the 404 check and the ETag.

@javascript
The accept route makes the same checks:

```javascript
const quote = findQuote(quoteId);
if (quote === null) return rejected(res, 404, requestId, ["No quote has that Id."]);
const tag = req.get("If-Match");
if (tag !== undefined && tag !== quoteEtag(quote)) return rejected(res, 412, requestId, ["The quote has changed since you last read it."]);
```

* `req.get` returns `undefined` when the header is missing, which is the test for "no header".

Send an accept for the seed quote with `If-Match: "2a1eaf35788b6d36"`. The first Send answers `201 Created`. Send it again with the same header, and you get `412 Precondition Failed`, not `409 Conflict`, because the accept changed the quote's ETag. To start again from the seed data, stop the server and start the lesson again.
~~~
