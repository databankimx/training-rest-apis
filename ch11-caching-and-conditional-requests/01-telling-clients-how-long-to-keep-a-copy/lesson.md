# Telling Clients How Long to Keep a Copy

~~~paths
@all
The simplest cache rule is one line in the answer: `Cache-Control: max-age=60`. It tells the client it may use its copy for up to 60 seconds without asking the server again.

Sixty seconds is a choice, not a law. A quote's terms rarely change, so a short wait saves requests without letting a copy go stale for long. Each server sets the number in one place, so it's easy to find and change.

Nothing about the data changes in this step. The answers hold the same quotes as before. Only the headers are new.

The complete files for this step are in the Complete files lesson after this one.

@csharp
The quote route sets the header before it returns the quote:

```csharp
Response.Headers["Cache-Control"] = "max-age=60";
return StatusCode(200, Answer(null, quote));
```

* `Response.Headers` holds the headers the server sends with the answer.
* The list route sets the same header at the top of its method, so every list answer carries it.

@python
The quote route passes the header to the answer:

```python
return JSONResponse(envelope(None, **quote), headers={"Cache-Control": "max-age=60"})
```

* `headers` is a dictionary of response headers.
* The list route builds its headers the same way, and adds `Link` only when there's a next page:

```python
headers = {"Cache-Control": "max-age=60"}
if next_link:
    headers["Link"] = f'<{next_link}>; rel="next"'
```

@javascript
The quote route sets the header before it sends the quote:

```javascript
res.set("Cache-Control", "max-age=60");
res.json(answer(null, quote));
```

* `res.set` adds a header to the answer.
* The list route sets the header first, so every answer from that route carries it.

Send `GET /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7`. The dialog shows `cache-control: max-age=60` under the status line. The body is the same quote as before.
~~~
