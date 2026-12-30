# Accept a Quote

~~~paths
@all
Accepting is a separate action from changing a quote. A caller accepts an open quote with `POST /loan-quotes/{id}/acceptance`. The server sets the status to `Accepted` and answers `200 OK` with the quote. The Id and the terms stay the same.

Acceptance is a one-way step. A second accept answers `409 Conflict`, and so does a change to an accepted quote, which the lesson Change a Quote already checks for. Nothing in the API moves a quote back to `Open`.

The acceptance request doesn't need a body. A caller can still send one, and when it does, the body can carry a `RequestId`, which the answer repeats. A request with no body has no `RequestId`, and the answer leaves the field out.

The complete files for this lesson are in the Complete files lesson after this one.

@csharp
### Accepting the quote

`QuoteStore.Accept` makes a copy of the quote with the status changed to `Accepted`, then puts the copy in the dictionary. The `with` expression copies a `record` and changes one of its fields.

```csharp
    public static Quote Accept(string id)
    {
        var accepted = quotes[id] with { Status = "Accepted" };
        quotes[id] = accepted;
        return accepted;
    }
```

The route is a method in `QuotesController`. It reads the body only when the request has one, then it checks the quote's status before it accepts.

```csharp
        // POST /loan-quotes/{id}/acceptance accepts an open quote. The body is optional, and it can carry RequestId.
    [HttpPost("loan-quotes/{id}/acceptance")]
    public async Task<IActionResult> AcceptQuote(string id)
    {
        // Read the body only when the request has one. An empty request has no RequestId.
        string? requestId = null;
        if (Request.ContentLength is > 0)
        {
            var (_, rid, error) = await ReadRequest();
            if (error is not null)
            {
                return error;
            }
            requestId = rid;
        }
        // The quote must exist.
        Quote? quote = QuoteStore.Find(id);
        if (quote is null)
        {
            return Rejected(404, requestId, new List<string> { $"No quote has the Id {id}." });
        }
        // A quote can only be accepted once.
        if (quote.Status == "Accepted")
        {
            return Rejected(409, requestId, new List<string> { "This quote has already been accepted." });
        }
        // Accept the quote, and answer 200 OK with the accepted quote.
        return StatusCode(200, Answer(requestId, QuoteStore.Accept(id)));
    }
```

* `Request.ContentLength is > 0` skips the body reader when the caller sent no body, so the route doesn't answer `400` or `415` for an empty request.
* The `ReadRequest` helper from the lesson Create a Quote reads the body's `RequestId` when there is one.
* The `409` check comes before `Accept`, so a second accept never changes the quote.

@python
### Accepting the quote

`store.accept` builds a copy of the quote with the status changed to `Accepted`, then puts the copy in the dictionary.

```python
def accept(quote_id: str) -> dict:
    quote = {**_quotes[quote_id], "Status": "Accepted"}
    _quotes[quote_id] = quote
    return quote
```

The route is a function in `app.py`. It reads the body only when the request has one, then it checks the quote's status before it accepts.

```python
@app.post("/loan-quotes/{quote_id}/acceptance")
async def accept_quote(quote_id: str, request: Request):
    # The body is optional. Read it only when the request sent one.
    body = {}
    if (await request.body()).strip():
        body, error = await read_body(request)
        if error is not None:
            return error
    # Check the optional RequestId.
    errors = []
    request_id = read_request_id(body, errors)
    if errors:
        return rejected(400, None, errors)
    # The quote must exist.
    quote = store.find(quote_id)
    if quote is None:
        return rejected(404, request_id, [f"No quote has the Id {quote_id}."])
    # A quote can only be accepted once.
    if quote["Status"] == "Accepted":
        return rejected(409, request_id, ["This quote has already been accepted."])
    # Accept the quote, and answer 200 OK with the accepted quote.
    accepted = store.accept(quote_id)
    return JSONResponse(envelope(request_id, **accepted))
```

* `(await request.body()).strip()` is empty when the caller sent no body, and then the route skips `read_body`. That keeps the route from answering `400` or `415` for an empty request.
* `read_request_id` reads the `RequestId` from the body when there is one.
* The `409` check comes before `store.accept`, so a second accept never changes the quote.

@javascript
### Accepting the quote

`acceptQuote` builds a copy of the quote with the status changed to `Accepted`, then puts the copy in the `Map`.

```javascript
export function acceptQuote(id) {
  const quote = { ...quotes.get(id), Status: "Accepted" };
  quotes.set(id, quote);
  return quote;
}
```

The route is a `post` handler in `server.js`. It reads the body only when the request has one, then it checks the quote's status before it accepts.

```javascript
app.post("/loan-quotes/:id/acceptance", (req, res) => {
  // The body is optional. Read it only when the request sent one.
  let body = {};
  if (typeof req.body === "string" && req.body.trim() !== "") {
    body = readBody(req, res);
    if (body === null) return;
  }
  // Check the optional RequestId.
  const errors = [];
  const requestId = readRequestId(body, errors);
  if (errors.length > 0) return rejected(res, 400, null, errors);
  // The quote must exist.
  const quote = findQuote(req.params.id);
  if (!quote) return rejected(res, 404, requestId, [`No quote has the Id ${req.params.id}.`]);
  // A quote can only be accepted once.
  if (quote.Status === "Accepted") return rejected(res, 409, requestId, ["This quote has already been accepted."]);
  // Accept the quote, and answer 200 OK with the accepted quote.
  res.json(answer(requestId, acceptQuote(req.params.id)));
});
```

* The `typeof req.body === "string"` check and the trimmed length skip `readBody` when the caller sent no body. That keeps the route from answering `415` for an empty request.
* `readRequestId` reads the `RequestId` from the body when there is one.
* The `409` check comes before `acceptQuote`, so a second accept never changes the quote.

@all
## Try it

Accept the seed quote. The request has no body:

```pwsh
curl.exe -i -X POST http://localhost:5000/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7/acceptance
```

The first line is `HTTP/1.1 200 OK`. The body shows the quote with the status `Accepted`, and it has no `RequestId` field.

Accept it again, this time with a `RequestId` in the body:

```pwsh
curl.exe -i -X POST http://localhost:5000/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7/acceptance -H "Content-Type: application/json" -d '{"RequestId":"123ABC"}'
```

The first line is `HTTP/1.1 409 Conflict`. The body repeats `RequestId` as `123ABC`, and the `Errors` list says `This quote has already been accepted.`

## Check it automatically

Before you run these checks, stop the server and start it again. The Try it section above changed the seed quote, and the read checks depend on the seed quote as the server started. Without the restart, the read checks fail.

The check file gets five new tests.

* The first checks that an accept answers `200 OK` with the status `Accepted`.
* The second checks that a second accept answers `409`.
* The third checks that a change to an accepted quote answers `409`. This is the check the lesson Change a Quote was waiting for.
* The fourth checks that a `RequestId` in the body comes back in the answer.
* The fifth checks that an accept of an unknown Id answers `404`.

@csharp
Add these tests to the `QuoteTests` class in `ReferenceServer.Tests\QuoteTests.cs`, after the delete tests. They use the `Send` and `CreateQuote` helpers from earlier lessons:

```csharp
    [Test]
    public async Task Accept_answers_200_with_the_accepted_quote()
    {
        var id = await CreateQuote();
        var (status, _, body) = await Send(HttpMethod.Post, $"/loan-quotes/{id}/acceptance");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(body.GetProperty("Id").GetString(), Is.EqualTo(id));
        Assert.That(body.GetProperty("Status").GetString(), Is.EqualTo("Accepted"));
    }
```

The other four tests follow the same pattern. Run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 22`.

@python
Add these tests to `tests\test.py`, after the delete tests. They use the `call` and `create_quote` helpers from earlier lessons:

```python
def test_accept_answers_200_with_the_accepted_quote():
    quote_id = create_quote()
    status, _, answer = call("POST", f"/loan-quotes/{quote_id}/acceptance")
    assert status == 200
    assert answer["Id"] == quote_id
    assert answer["Status"] == "Accepted"
```

The other four tests follow the same pattern. With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `22 passed`.

@javascript
Add these tests to `tests/test.js`, after the delete tests. They use the `call` and `createQuote` helpers from earlier lessons:

```javascript
test("accept answers 200 with the accepted quote", async () => {
  const id = await createQuote();
  const { status, answer } = await call("POST", `/loan-quotes/${id}/acceptance`);
  assert.equal(status, 200);
  assert.equal(answer.Id, id);
  assert.equal(answer.Status, "Accepted");
});
```

The other four tests follow the same pattern. With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 22`.

~~~

---
