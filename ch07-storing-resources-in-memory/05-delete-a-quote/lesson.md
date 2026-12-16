# Delete a Quote

~~~paths
@all
Deleting a quote uses the same address with the DELETE method. A successful delete answers `204 No Content`, with no body, because there's nothing left to return. Deleting a quote that's already gone answers `404 Not Found`, which is accurate: the quote isn't there. Deleting also removes the quote's acceptance, if it has one, so no record is left behind that points at nothing.

> **Aside: Should a repeat delete be 404 or 204?** Some APIs answer 204 both times, so the caller never has to think about it. This course answers 404, so the caller can tell that the quote was already gone. Either choice works. Pick one, and keep it across the whole API.

The complete files for this step are in the Complete files lesson after this one. Copy them from there, since the snippets above are only the parts that change.

@csharp
The store's `Remove` method deletes the quote and its acceptance. It returns `true` only when a quote was there to delete.

```csharp
    public static bool Remove(string quoteId)
    {
        acceptances.TryRemove(quoteId, out _);
        return quotes.TryRemove(quoteId, out _);
    }
```

* `TryRemove` removes the key and returns `true` when it was there. `out _` discards the removed value, because the code doesn't need it.

The route:

```csharp
    [HttpDelete("loan-quotes/{id}")]
    public IActionResult DeleteQuote(string id)
    {
        if (!QuoteStore.Remove(id))
        {
            return Rejected(404, null, new List<string> { "No quote has that Id." });
        }
        return StatusCode(204);
    }
```

* `[HttpDelete]` answers a DELETE to the quote's address.
* When `Remove` returns `false`, the quote wasn't there, so the answer is `404`.
* `StatusCode(204)` sends the status with no body.

@python
The store's `remove` function deletes the quote and its acceptance.

```python
def remove(quote_id: str) -> bool:
    _acceptances.pop(quote_id, None)
    return _quotes.pop(quote_id, None) is not None
```

* `dict.pop(key, None)` removes the key and returns its value, or `None` when the key isn't there. It doesn't raise an error.
* `is not None` turns that into `True` or `False`: `True` only when a quote was removed.

The route needs `Response`, which is why the `fastapi` import changes. Add `Response` to the import at the top of `app.py`:

```python
from fastapi import FastAPI, Request, Response
```

```python
@app.delete("/loan-quotes/{quote_id}")
def delete_quote(quote_id: str):
    if not store.remove(quote_id):
        return rejected(404, None, ["No quote has that Id."])
    return Response(status_code=204)
```

* `@app.delete` connects the function to a DELETE request.
* `Response(status_code=204)` is an answer with no body.

@javascript
The store's `removeQuote` function deletes the quote and its acceptance.

```javascript
export function removeQuote(quoteId) {
  acceptances.delete(quoteId);
  return quotes.delete(quoteId);
}
```

* `Map.delete` removes the key and returns `true` when it was there, or `false` when it wasn't. The route uses that result.

The route:

```javascript
app.delete("/loan-quotes/:quoteId", (req, res) => {
  if (!removeQuote(req.params.quoteId)) return rejected(res, 404, null, ["No quote has that Id."]);
  res.status(204).end();
});
```

* `app.delete` connects the function to a DELETE request.
* When `removeQuote` returns `false`, the answer is `404`.
* `res.status(204).end()` sends the status with no body.

@all
## Try it

The store starts with the quote `7c9e6679-7425-40de-944b-e07fc1f90ae7`. Restart the server first if the quote is already gone. Then delete it by that Id:

```pwsh
curl.exe -i -X DELETE http://localhost:5000/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7
```

```text
HTTP/1.1 204 No Content
```

Read it back, and you get `404 Not Found`:

```pwsh
curl.exe -i http://localhost:5000/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7
```

```text
HTTP/1.1 404 Not Found

{"Success":false,"Errors":["No quote has that Id."]}
```

Delete it a second time, and the answer is the same:

```pwsh
curl.exe -i -X DELETE http://localhost:5000/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7
```

```text
HTTP/1.1 404 Not Found

{"Success":false,"Errors":["No quote has that Id."]}
```

## Check it automatically

The check deletes a quote. It passes when the delete answers `204 No Content`, a read of the same Id answers `404 Not Found`, and a second delete answers `404 Not Found`.

@csharp
Add this method inside the `QuoteTests` class in `ReferenceServer.Tests\QuoteTests.cs`, after the last test:

```csharp
    [Test]
    public async Task Delete_answers_204_and_a_second_delete_answers_404()
    {
        string id = await CreateQuote();
        var (first, _, _) = await Send(HttpMethod.Delete, $"/loan-quotes/{id}");
        Assert.That(first, Is.EqualTo(204));
        var (read, _, _) = await Send(HttpMethod.Get, $"/loan-quotes/{id}");
        Assert.That(read, Is.EqualTo(404));
        var (second, _, _) = await Send(HttpMethod.Delete, $"/loan-quotes/{id}");
        Assert.That(second, Is.EqualTo(404));
    }
```

* `_` in the tuple means "I don't need this value", here the Location and body.

From the solution folder, in a second PowerShell 7 window, run:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 5`.

@python
Add this function to the end of `tests\test.py`:

```python
def test_delete_answers_204_and_a_second_delete_answers_404():
    quote_id = create_quote()
    status, _, _ = call("DELETE", f"/loan-quotes/{quote_id}")
    assert status == 204
    status, _, _ = call("GET", f"/loan-quotes/{quote_id}")
    assert status == 404
    status, _, _ = call("DELETE", f"/loan-quotes/{quote_id}")
    assert status == 404
```

Run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `5 passed`.

@javascript
Add this test to the end of `tests/test.js`:

```javascript
test("delete answers 204, and a second delete answers 404", async () => {
  const quoteId = await createQuote();
  const first = await call("DELETE", `/loan-quotes/${quoteId}`);
  assert.equal(first.status, 204);
  const read = await call("GET", `/loan-quotes/${quoteId}`);
  assert.equal(read.status, 404);
  const second = await call("DELETE", `/loan-quotes/${quoteId}`);
  assert.equal(second.status, 404);
});
```

Run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 5`.

~~~

---
