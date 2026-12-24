# Read a Quote

~~~paths
@all
A caller reads a quote with `GET /loan-quotes/{id}`. The Id goes in the path, and the server looks it up in the store. When the quote is there, the answer is `200 OK` with the quote. When it isn't, the answer is `404 Not Found`, with a message that names the Id.

Two things in this route are worth noticing:

* A `GET` has no body, so an optional `RequestId` comes from the query string, the same way it does on the list route.
* The `404` answer is still an error answer, so it repeats the `RequestId` when the caller sent one, and it leaves the field out otherwise.

The store looks up the quote with a single key, so the route doesn't loop over the other quotes. The complete files for this lesson are in the Complete files lesson after this one.

@csharp
### The lookup and the route

`QuoteStore.Find` returns the quote with the Id, or `null` when there isn't one. It's a nullable return, so the compiler makes the caller check for `null` before it uses the result.

```csharp
    public static Quote? Find(string id) => quotes.TryGetValue(id, out var quote) ? quote : null;
```

The route is a method in `QuotesController`. It reads the `RequestId` from the query string, looks up the quote, and answers with the quote or with a `404`.

```csharp
        // GET /loan-quotes/{id} answers with one quote, or 404 when the store doesn't hold it.
    [HttpGet("loan-quotes/{id}")]
    public IActionResult GetQuote(string id)
    {
        // A GET has no body, so the RequestId comes from the query string. It's optional.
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
        // Look up the quote by its Id. A null result means the store doesn't hold it.
        Quote? quote = QuoteStore.Find(id);
        if (quote is null)
        {
            return Rejected(404, requestId, new List<string> { $"No quote has the Id {id}." });
        }
        // Answer 200 OK with the quote.
        return StatusCode(200, Answer(requestId, quote));
    }
```

* The `id` in the route's path is passed to the method as a parameter, so the method can use it directly.
* The `null` check comes right after the lookup, so the route never answers with a quote that doesn't exist.
* `Answer` is the same helper the create route uses, so the answer has the same shape.

@python
### The lookup and the route

`store.find` returns the quote as a dictionary, or `None` when there isn't one.

```python
def find(quote_id: str) -> dict | None:
    return _quotes.get(quote_id)
```

The route is a function in `app.py`. FastAPI reads the Id from the path and passes it to the function as `quote_id`.

```python
@app.get("/loan-quotes/{quote_id}")
def get_quote(quote_id: str, request: Request):
    # A GET has no body, so the RequestId comes from the query string. It's optional.
    errors = []
    request_id = read_query_request_id(request, errors)
    if errors:
        return rejected(400, None, errors)
    # Look up the quote by its Id. None means the store doesn't hold it.
    quote = store.find(quote_id)
    if quote is None:
        return rejected(404, request_id, [f"No quote has the Id {quote_id}."])
    # Answer 200 OK with the quote.
    return JSONResponse(envelope(request_id, **quote))
```

* `read_query_request_id` reads the optional `RequestId` from the query string, with the same rules as the list route.
* `if quote is None` checks for a missing quote before the route builds an answer.
* `rejected(404, ...)` gives the `404` the same error shape as the other errors, with the `RequestId` included when the caller sent one.

@javascript
### The lookup and the route

`findQuote` returns the quote from the `Map`, or `undefined` when there isn't one.

```javascript
export function findQuote(id) {
  return quotes.get(id);
}
```

The route is a `get` handler in `server.js`. Express reads the Id from the path and puts it in `req.params.id`.

```javascript
app.get("/loan-quotes/:id", (req, res) => {
  // A GET has no body, so the RequestId comes from the query string. It's optional.
  const errors = [];
  const requestId = readQueryRequestId(req, errors);
  if (errors.length > 0) return rejected(res, 400, null, errors);
  // Look up the quote by its Id. An undefined result means the store doesn't hold it.
  const quote = findQuote(req.params.id);
  if (!quote) return rejected(res, 404, requestId, [`No quote has the Id ${req.params.id}.`]);
  // Answer 200 OK with the quote.
  res.json(answer(requestId, quote));
});
```

* `readQueryRequestId` reads the optional `RequestId` from the query string, with the same rules as the list route.
* `if (!quote)` catches the `undefined` that the `Map` returns for an Id it doesn't hold.
* `rejected` builds the `404` answer, with the `RequestId` included when the caller sent one.

@all
## Try it

Read the quote that's in the store when the server starts:

```pwsh
curl.exe -i http://localhost:5000/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7
```

The first line is `HTTP/1.1 200 OK`. The body shows the quote with the status `Open`, and it has no `RequestId` field.

Next, ask for an Id that isn't in the store:

```pwsh
curl.exe -i http://localhost:5000/loan-quotes/00000000-0000-0000-0000-000000000000?RequestId=123ABC
```

The first line is `HTTP/1.1 404 Not Found`. The body repeats `RequestId`, and the `Errors` list says `No quote has the Id 00000000-0000-0000-0000-000000000000.`

## Check it automatically

The check file gets four new tests. They read the quote that's in the store when the server starts, and they ask for an Id the store doesn't hold.

* The first checks that the quote answers `200 OK`, with its Id, its status `Open`, and no `RequestId` field.
* The second checks that a `RequestId` in the query string comes back in the answer.
* The third checks that an unknown Id answers `404`, with the message in the `Errors` list and no `RequestId` field.
* The fourth checks that the `404` also repeats a `RequestId` when one is sent.

@csharp
Add these tests to the `QuoteTests` class in `ReferenceServer.Tests\QuoteTests.cs`, after the create tests. They use the `Send` helper from the lesson The Store:

```csharp
    [Test]
    public async Task Read_answers_the_quote_with_its_id()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(body.GetProperty("Id").GetString(), Is.EqualTo("7c9e6679-7425-40de-944b-e07fc1f90ae7"));
        Assert.That(body.GetProperty("Status").GetString(), Is.EqualTo("Open"));
        Assert.That(body.TryGetProperty("RequestId", out _), Is.False);
    }
```

The other three tests follow the same pattern. Run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 9`.

@python
Add these tests to `tests\test.py`, after the create tests. They use the `call` helper from the lesson The Store:

```python
READ_SEED_ID = "7c9e6679-7425-40de-944b-e07fc1f90ae7"


def test_read_answers_the_quote_with_its_id():
    status, _, answer = call("GET", f"/loan-quotes/{READ_SEED_ID}")
    assert status == 200
    assert answer["Id"] == READ_SEED_ID
    assert answer["Status"] == "Open"
    assert "RequestId" not in answer
```

The other three tests follow the same pattern. With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `9 passed`.

@javascript
Add these tests to `tests/test.js`, after the create tests. They use the `call` helper from the lesson The Store:

```javascript
const READ_SEED_ID = "7c9e6679-7425-40de-944b-e07fc1f90ae7";

test("read answers the quote with its id", async () => {
  const { status, answer } = await call("GET", `/loan-quotes/${READ_SEED_ID}`);
  assert.equal(status, 200);
  assert.equal(answer.Id, READ_SEED_ID);
  assert.equal(answer.Status, "Open");
  assert.equal("RequestId" in answer, false);
});
```

The other three tests follow the same pattern. With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 9`.

~~~

---
