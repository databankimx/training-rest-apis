# ETags on the List

~~~paths
@all
A list has the same problem as a single quote. A client that reads the first page every minute gets the whole page every time, even when nothing has changed.

The list gets its own ETag. It's a fingerprint of the whole answer, not of one quote, so any change to the list changes it: a new quote, a different filter result, or a changed status on a quote shown on the page. The rule is the same as before. A matching `If-None-Match` gets a `304`, and anything else gets the answer.

The list's ETag is taken from the answer text, and each server writes that text its own way. The list ETags therefore differ between the three servers. That's fine, because a client only compares an ETag with the server that gave it.

The complete files for this step are in the Complete files lesson after this one.

@csharp
Both list branches return through one helper:

```csharp
private IActionResult CachedAnswer(object payload)
{
    string body = JsonSerializer.Serialize(payload);
    string tag = "\"" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(body)))[..16].ToLowerInvariant() + "\"";
    Response.Headers["Cache-Control"] = "max-age=60";
    Response.Headers["ETag"] = tag;
    if (Request.Headers["If-None-Match"].ToString() == tag)
    {
        return StatusCode(304);
    }
    return StatusCode(200, payload);
}
```

* The helper serializes the answer, hashes the text, and sets the ETag.
* A cursor page and an offset page both return through it, so both get an ETag.

@python
The helper takes the answer as a dictionary and returns the response:

```python
def cached_answer(request: Request, payload: dict, extra_headers: dict | None = None) -> Response:
    body = json.dumps(payload).encode("utf-8")
    tag = '"' + hashlib.sha256(body).hexdigest()[:16] + '"'
    headers = {"Cache-Control": "max-age=60", "ETag": tag, **(extra_headers or {})}
    if request.headers.get("if-none-match") == tag:
        return Response(status_code=304, headers=headers)
    return Response(content=body, media_type="application/json", headers=headers)
```

* `extra_headers` carries the `Link` header for a page that has a next page.
* The list route returns `cached_answer(...)` in both of its branches.

@javascript
The helper does the same job for Express:

```javascript
function cachedAnswer(req, res, payload) {
  const tag = `"${createHash("sha256").update(JSON.stringify(payload)).digest("hex").slice(0, 16)}"`;
  res.set({ "Cache-Control": "max-age=60", ETag: tag });
  if (req.get("If-None-Match") === tag) return res.status(304).end();
  return res.json(payload);
}
```

* The `Link` header is set on the response before the helper runs, so a 304 keeps it too.

Send `GET /loan-quotes?pageSize=5`. The dialog shows `cache-control` and `etag` under the status line. Use the step's automatic check to see the 304 path, which sends the list's own ETag back and gets nothing new.
~~~
