# Delete a Quote

~~~paths
@all
A caller removes a quote with `DELETE /loan-quotes/{id}`. The server takes the quote out of the store and answers `204 No Content`. A `204` has no body, so there's nothing to repeat the `RequestId` in. The route puts it in a response header named `RequestId` instead, and only when the caller sent one.

A quote that doesn't exist answers `404 Not Found`, and that answer does have a body, so the `RequestId` goes in the body the same way it does on the other error answers.

Deleting an accepted quote is allowed. An accepted quote is a promise that the caller has already acted on, and this tutorial lets the caller withdraw the quote from the store anyway, so the route doesn't check the status.

The complete files for this lesson are in the Complete files lesson after this one.

@csharp
### Removing the quote

`QuoteStore.Remove` takes the quote out of the dictionary, and it returns `true` when there was a quote to take out.

```csharp
    public static bool Remove(string id) => quotes.TryRemove(id, out _);
```

The route is a method in `QuotesController`. It reads the `RequestId` from the query string, as the read route does, and then it removes the quote.

```csharp
        // DELETE /loan-quotes/{id} removes a quote. A successful delete has no body, so RequestId comes back in a header.
    [HttpDelete("loan-quotes/{id}")]
    public IActionResult DeleteQuote(string id)
    {
        // A DELETE has no body, so the RequestId comes from the query string. It's optional.
        string? requestId = null;
        if (Request.Query.TryGetValue("RequestId", out var values))
        {
            requestId = values.ToString();
            // If the caller sent a RequestId, it must be text that isn't blank.
            if (string.IsNullOrWhiteSpace(requestId))
            {
                return Rejected(400, null, new List<string> { "RequestId must be text that isn't blank." });
            }
        }
        // Remove the quote. Remove returns false when the store didn't hold it.
        if (!QuoteStore.Remove(id))
        {
            return Rejected(404, requestId, new List<string> { $"No quote has the Id {id}." });
        }
        // A 204 has no body, so the RequestId goes in a header, and only when the request sent one.
        if (requestId is not null)
        {
            Response.Headers["RequestId"] = requestId;
        }
        // Answer 204 No Content.
        return NoContent();
    }
```

* `Response.Headers["RequestId"]` sets the header. The `204` has no body, so the header is the only place the caller can see the `RequestId`.
* `NoContent()` sends the `204` with an empty body.

@python
### Removing the quote

`store.remove` takes the quote out of the dictionary and returns `True` when there was a quote to take out.

```python
def remove(quote_id: str) -> bool:
    return _quotes.pop(quote_id, None) is not None
```

The route is a function in `app.py`. It reads the `RequestId` from the query string, as the read route does, and then it removes the quote.

```python
@app.delete("/loan-quotes/{quote_id}")
def delete_quote(quote_id: str, request: Request):
    # A DELETE has no body, so the RequestId comes from the query string. It's optional.
    errors = []
    request_id = read_query_request_id(request, errors)
    if errors:
        return rejected(400, None, errors)
    # Remove the quote. remove returns False when the store didn't hold it.
    if not store.remove(quote_id):
        return rejected(404, request_id, [f"No quote has the Id {quote_id}."])
    # A 204 has no body, so the RequestId goes in a header, and only when the request sent one.
    headers = {} if request_id is None else {"RequestId": request_id}
    # Answer 204 No Content.
    return Response(status_code=204, headers=headers)
```

* The `headers` dictionary holds the `RequestId` only when the caller sent one. The `Response` class sends the `204` with an empty body.
* The import of `Response` comes from `fastapi`, next to the import of `JSONResponse`.

@javascript
### Removing the quote

`removeQuote` deletes the quote from the `Map`. The `delete` method returns `true` when the key was there.

```javascript
export function removeQuote(id) {
  return quotes.delete(id);
}
```

The route is a `delete` handler in `server.js`. It reads the `RequestId` from the query string, as the read route does, and then it removes the quote.

```javascript
app.delete("/loan-quotes/:id", (req, res) => {
  // A DELETE has no body, so the RequestId comes from the query string. It's optional.
  const errors = [];
  const requestId = readQueryRequestId(req, errors);
  if (errors.length > 0) return rejected(res, 400, null, errors);
  // Remove the quote. removeQuote returns false when the store didn't hold it.
  if (!removeQuote(req.params.id)) return rejected(res, 404, requestId, [`No quote has the Id ${req.params.id}.`]);
  // A 204 has no body, so the RequestId goes in a header, and only when the request sent one.
  if (requestId !== null) res.set("RequestId", requestId);
  // Answer 204 No Content.
  res.status(204).end();
});
```

* `res.set("RequestId", ...)` sets the header only when the caller sent one.
* `res.status(204).end()` sends the `204` with no body.

@all
## Try it

Read the seed quote first, to see that it's in the store:

```pwsh
curl.exe -i http://localhost:5000/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7
```

The first line is `HTTP/1.1 200 OK`, and the body shows the quote with the status `Open`. If the answer is a `404`, the quote was already removed, so restart the server to bring the seed quote back.

Remove the seed quote:

```pwsh
curl.exe -i -X DELETE "http://localhost:5000/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7?RequestId=123ABC"
```

The first line is `HTTP/1.1 204 No Content`. A header named `RequestId` has the value `123ABC`, and the response has no body.

Read the quote again:

```pwsh
curl.exe -i http://localhost:5000/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7
```

The first line is `HTTP/1.1 404 Not Found`, and the `Errors` list says `No quote has the Id 7c9e6679-7425-40de-944b-e07fc1f90ae7.` The seed quote comes back the next time the server starts.

## Check it automatically

Before you run these checks, stop the server and start it again. The Try it section above changed the seed quote, and the read checks depend on the seed quote as the server started. Without the restart, the read checks fail.

The check file gets four new tests.

* The first checks that a delete answers `204` with no body, and that the quote can't be read afterward.
* The second checks that a `RequestId` in the query string comes back in a header.
* The third checks that a delete without a `RequestId` sends no such header.
* The fourth checks that a delete of an unknown Id answers `404`, with the `RequestId` in the body.

@csharp
Add these tests to the `QuoteTests` class in `ReferenceServer.Tests\QuoteTests.cs`, after the put tests. They use the `Send` and `CreateQuote` helpers from earlier lessons, plus the shared `Client`:

```csharp
    [Test]
    public async Task Delete_answers_204_and_the_quote_is_gone()
    {
        var id = await CreateQuote();
        var (status, _, _) = await Send(HttpMethod.Delete, $"/loan-quotes/{id}");
        Assert.That(status, Is.EqualTo(204));
        var (after, _, _) = await Send(HttpMethod.Get, $"/loan-quotes/{id}");
        Assert.That(after, Is.EqualTo(404));
    }
```

The other three tests follow the same pattern. Run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 17`.

@python
Add these tests to `tests\test.py`, after the put tests. They use the `call` and `create_quote` helpers from earlier lessons:

```python
def test_delete_answers_204_and_the_quote_is_gone():
    quote_id = create_quote()
    status, _, answer = call("DELETE", f"/loan-quotes/{quote_id}")
    assert status == 204
    assert answer is None
    status, _, _ = call("GET", f"/loan-quotes/{quote_id}")
    assert status == 404
```

The other three tests follow the same pattern. With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `17 passed`.

@javascript
Add these tests to `tests/test.js`, after the put tests. They use the `call` and `createQuote` helpers from earlier lessons:

```javascript
test("delete answers 204 and the quote is gone", async () => {
  const id = await createQuote();
  const { status, answer } = await call("DELETE", `/loan-quotes/${id}`);
  assert.equal(status, 204);
  assert.equal(answer, null);
  const after = await call("GET", `/loan-quotes/${id}`);
  assert.equal(after.status, 404);
});
```

The other three tests follow the same pattern. With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 17`.

~~~

---
