# Not Modified Responses

~~~paths
@all
A client that has a copy can send the ETag it holds in an `If-None-Match` header. If the ETag still matches the quote, the server has nothing new to send. It answers `304 Not Modified` with no body, and the client keeps the copy it already has.

If the ETag doesn't match, the quote has changed, so the server sends the quote in full with `200 OK`.

A 304 is the answer the cache exists for. The client makes a short request, the server makes a quick check, and no quote crosses the wire.

The complete files for this step are in the Complete files lesson after this one.

@csharp
The quote route compares the caller's ETag with the current one:

```csharp
string tag = QuoteEtag(quote);
Response.Headers["Cache-Control"] = "max-age=60";
Response.Headers["ETag"] = tag;
if (Request.Headers["If-None-Match"].ToString() == tag)
{
    return StatusCode(304);
}
```

* `Request.Headers["If-None-Match"]` reads the header the client sent. When there's no header, the value is empty, the match fails, and the full quote is sent.
* `StatusCode(304)` has no body, so the client gets only the status and the headers.

@python
The quote route makes the same comparison, and takes the `Request` as a parameter so it can read the headers:

```python
tag = quote_etag(quote)
headers = {"Cache-Control": "max-age=60", "ETag": tag}
if request.headers.get("if-none-match") == tag:
    return Response(status_code=304, headers=headers)
return JSONResponse(envelope(None, **quote), headers=headers)
```

* `request.headers.get` returns `None` when the header is missing, so that never matches a tag.
* `Response(status_code=304)` has no content, so the client receives no body.

@javascript
The quote route makes the same comparison:

```javascript
const tag = quoteEtag(quote);
res.set({ "Cache-Control": "max-age=60", ETag: tag });
if (req.get("If-None-Match") === tag) return res.status(304).end();
res.json(answer(null, quote));
```

* `req.get` reads a request header, whatever its capital letters.
* `res.status(304).end()` sends the status with no body.

This lesson's request sends `If-None-Match` with the seed quote's ETag. The dialog shows the header under the request title, and the answer is `304 Not Modified` with no body.

The automatic check covers the other two cases. A different ETag gets the full quote, and so does an ETag from before the quote changed. Step 5 shows what changing the quote looks like in practice.
~~~
