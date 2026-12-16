# Read a Quote

~~~paths
@all
A quote is a resource, so it has its own address: `/loan-quotes/{id}`. The Id is the one the create answer gave you. A GET reads the quote and changes nothing, so a caller can ask as often as it likes.

When the Id isn't in the store, the answer is `404 Not Found`, in the same error shape as every other answer. A GET has no body, so its answer has a RequestId of `null`.

The complete files for this step are in the Complete files lesson after this one. Copy them from there, since the snippets above are only the parts that change.

@csharp
The store needs a way to find one quote by its Id. `Find` returns the quote, or `null` when there isn't one.

```csharp
    public static Quote? Find(string quoteId) => quotes.TryGetValue(quoteId, out var quote) ? quote : null;
```

* `TryGetValue` returns `true` when the key exists, and it gives the value back through `out var quote`.
* The `?` in `Quote?` means the result can be `null`.

The route:

```csharp
    [HttpGet("loan-quotes/{id}")]
    public IActionResult GetQuote(string id)
    {
        Quote? quote = QuoteStore.Find(id);
        if (quote is null)
        {
            return Rejected(404, null, new List<string> { "No quote has that Id." });
        }
        return StatusCode(200, Answer(null, quote));
    }
```

* `{id}` in the route is passed to the method as `id`, because the names match.
* `quote is null` is the same check as `quote == null`, and it's the usual way to check for `null` in C#.
* A missing quote returns `404`. A found quote returns `200` with the quote.

@python
The store needs a `find` function, which returns the quote or `None`.

```python
def find(quote_id: str) -> dict | None:
    return _quotes.get(quote_id)
```

* `dict.get` returns `None` when the key isn't there, instead of raising an error.

The route:

```python
@app.get("/loan-quotes/{quote_id}")
def get_quote(quote_id: str):
    quote = store.find(quote_id)
    if quote is None:
        return rejected(404, None, ["No quote has that Id."])
    return JSONResponse(envelope(None, **quote))
```

* `{quote_id}` in the decorator has the same name as the function's argument, so FastAPI passes the value from the address.
* `**quote` spreads the quote's keys into keyword arguments for `envelope`, which puts them in the answer.

@javascript
The store needs a `findQuote` function, which returns the quote or `null`.

```javascript
export function findQuote(quoteId) {
  return quotes.get(quoteId) ?? null;
}
```

* `Map.get` returns `undefined` for a missing key. The `??` operator turns that into `null`.

The route:

```javascript
app.get("/loan-quotes/:quoteId", (req, res) => {
  const quote = findQuote(req.params.quoteId);
  if (quote === null) return rejected(res, 404, null, ["No quote has that Id."]);
  res.json(answer(null, quote));
});
```

* `:quoteId` in the route is available as `req.params.quoteId`.
* `res.json` sends the answer with a `200 OK` status by default.

@all
## Try it

The store starts with one quote, with the Id `7c9e6679-7425-40de-944b-e07fc1f90ae7`. Read it by that Id:

```pwsh
curl.exe -i http://localhost:5000/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7
```

```text
HTTP/1.1 200 OK

{"RequestId":null,"Success":true,"Errors":[],"Id":"7c9e6679-7425-40de-944b-e07fc1f90ae7","Amount":10000,"AnnualRate":0.06,"TermMonths":12,"MonthlyPayment":860.66,"Status":"Open"}
```

Now an Id that was never created:

```pwsh
curl.exe -i http://localhost:5000/loan-quotes/does-not-exist
```

```text
HTTP/1.1 404 Not Found

{"Success":false,"Errors":["No quote has that Id."]}
```

## Check it automatically

The check creates a quote, reads it back by its Id, and then asks for an Id that doesn't exist. It passes when the read answers `200 OK` with the same Id, and the unknown Id answers `404 Not Found`.

@csharp
Add this method inside the `QuoteTests` class in `ReferenceServer.Tests\QuoteTests.cs`, after the last test:

```csharp
    [Test]
    public async Task Read_answers_the_quote_and_an_unknown_id_gets_404()
    {
        string id = await CreateQuote();
        var (status, _, body) = await Send(HttpMethod.Get, $"/loan-quotes/{id}");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(body.GetProperty("Id").GetString(), Is.EqualTo(id));
        var (missing, _, _) = await Send(HttpMethod.Get, "/loan-quotes/does-not-exist");
        Assert.That(missing, Is.EqualTo(404));
    }
```

* `CreateQuote()` is the helper from the first step. It returns the new quote's Id.
* `$"..."` is an interpolated string, which puts the Id into the path.

From the solution folder, in a second PowerShell 7 window, run:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 3`.

@python
Add this function to the end of `tests\test.py`:

```python
def test_read_answers_the_quote_and_an_unknown_id_gets_404():
    quote_id = create_quote()
    status, _, answer = call("GET", f"/loan-quotes/{quote_id}")
    assert status == 200
    assert answer["Id"] == quote_id
    status, _, _ = call("GET", "/loan-quotes/does-not-exist")
    assert status == 404
```

* `create_quote()` is the helper from the first step. It makes a quote and returns its Id, so this test has something to read.
* `f"/loan-quotes/{quote_id}"` puts the Id into the path.

Run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `3 passed`.

@javascript
Add this test to the end of `tests/test.js`:

```javascript
test("read answers the quote and an unknown id gets 404", async () => {
  const quoteId = await createQuote();
  const { status, answer } = await call("GET", `/loan-quotes/${quoteId}`);
  assert.equal(status, 200);
  assert.equal(answer.Id, quoteId);
  const missing = await call("GET", "/loan-quotes/does-not-exist");
  assert.equal(missing.status, 404);
});
```

* `createQuote()` is the helper from the first step, and it returns the new quote's Id.
* The `` ` `` backticks make a template string, which puts the Id into the path.

Run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 3`.

~~~

---
