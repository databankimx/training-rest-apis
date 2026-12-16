# Accept a Quote

~~~paths
@all
Accepting a quote creates something new: an acceptance. An acceptance has its own address under the quote, at `/loan-quotes/{id}/acceptance`. A POST there creates it, and the answer is `201 Created`, with a `Location` header that points at the acceptance.

The server sets the time. The caller sends only its RequestId, and the server stamps the moment the quote was accepted. Once a quote is accepted, its Status becomes `Accepted`. A second accept answers `409 Conflict`, and so does any PATCH or PUT, because of the check from the change lesson.

> **Common mistake: letting the caller choose the time.** The accepted time is a fact the server records, not something the caller reports. A caller that sends its own time can record any time it likes.

The check that stops a second accept reads the quote's acceptance, and then writes one. That's two steps. The next lesson explains why two requests that arrive together can get past that check, and the homework asks you to close the gap.

The complete files for this step are in the Complete files lesson after this one. Copy them from there, since the snippets above are only the parts that change.

@csharp
The store gets two methods: one records an acceptance, and one reads it back.

```csharp
    public static void Accept(string quoteId, string acceptedAt)
    {
        if (quotes.TryGetValue(quoteId, out var quote))
        {
            quotes[quoteId] = quote with { Status = "Accepted" };
        }
        acceptances[quoteId] = acceptedAt;
    }
```

* The quote's `Status` changes to `Accepted` by copying it with `with`, as in the earlier steps.
* The acceptance time goes into the `acceptances` dictionary under the quote's Id.

```csharp
    public static string? AcceptedAt(string quoteId) => acceptances.TryGetValue(quoteId, out var stamp) ? stamp : null;
```

`AcceptedAt` returns the stored time, or `null` when the quote hasn't been accepted.

The accept route:

```csharp
    [HttpPost("loan-quotes/{id}/acceptance")]
    public async Task<IActionResult> AcceptQuote(string id)
    {
        var (_, requestId, error) = await ReadRequest();
        if (error is not null)
        {
            return error;
        }
        if (QuoteStore.Find(id) is null)
        {
            return Rejected(404, requestId, new List<string> { "No quote has that Id." });
        }
        if (QuoteStore.AcceptedAt(id) is not null)
        {
            return Rejected(409, requestId, new List<string> { "The quote has already been accepted." });
        }
```

* The route reads the request, and it only needs the RequestId, so the body's terms are ignored.
* `is null` and `is not null` are the C# way to check for `null`.
* A second accept finds a stored time, and it answers `409`.

```csharp
        string stamp = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        QuoteStore.Accept(id, stamp);
        Response.Headers.Location = $"/loan-quotes/{id}/acceptance";
        return StatusCode(201, new { RequestId = requestId, Success = true, Errors = new List<string>(), QuoteId = id, AcceptedAt = stamp });
    }
```

* `DateTime.UtcNow` is the server's clock in UTC. The format string writes it like `2026-12-15T18:46:10Z`, and `InvariantCulture` keeps the format the same on every computer.
* `Accept` stores the quote's new status and its time.
* The `Location` header points at the acceptance, and the answer is `201 Created`.

Finally, the read route:

```csharp
    [HttpGet("loan-quotes/{id}/acceptance")]
    public IActionResult GetAcceptance(string id)
    {
        string? stamp = QuoteStore.AcceptedAt(id);
        if (stamp is null)
        {
            return Rejected(404, null, new List<string> { "No quote has been accepted with that Id." });
        }
        return StatusCode(200, new { RequestId = (string?)null, Success = true, Errors = new List<string>(), QuoteId = id, AcceptedAt = stamp });
    }
```

* A quote that hasn't been accepted has no acceptance to read, so the answer is `404`.

@python
The store gets two functions. `accept` records the acceptance, and `accepted_at` reads it back.

```python
def accept(quote_id: str, accepted_at: str) -> None:
    _quotes[quote_id] = {**_quotes[quote_id], "Status": "Accepted"}
    _acceptances[quote_id] = accepted_at
```

* The quote's `Status` becomes `"Accepted"` by copying the dictionary with `{**...}`.
* The time goes into `_acceptances`, under the quote's Id.

```python
def accepted_at(quote_id: str) -> str | None:
    return _acceptances.get(quote_id)
```

`accepted_at` returns the stored time, or `None` when the quote hasn't been accepted.

The accept route:

```python
@app.post("/loan-quotes/{quote_id}/acceptance")
async def accept_quote(quote_id: str, request: Request):
    body, error = await read_body(request)
    if error is not None:
        return error
    request_id = body["RequestId"]
    if store.find(quote_id) is None:
        return rejected(404, request_id, ["No quote has that Id."])
    if store.accepted_at(quote_id) is not None:
        return rejected(409, request_id, ["The quote has already been accepted."])
```

* The route reads the body for its RequestId only. The terms in the body are ignored.
* A second accept finds a stored time, and it answers `409`.

```python
    stamp = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    store.accept(quote_id, stamp)
    return JSONResponse(envelope(request_id, QuoteId=quote_id, AcceptedAt=stamp), status_code=201,
                        headers={"Location": f"/loan-quotes/{quote_id}/acceptance"})
```

* `datetime.now(timezone.utc)` is the server's clock in UTC. `strftime` writes it in the format `2026-12-15T18:46:10Z`.
* `store.accept` saves the acceptance, and the answer is `201 Created` with the `Location` header.

Finally, the read route:

```python
@app.get("/loan-quotes/{quote_id}/acceptance")
def get_acceptance(quote_id: str):
    stamp = store.accepted_at(quote_id)
    if stamp is None:
        return rejected(404, None, ["No quote has been accepted with that Id."])
    return JSONResponse(envelope(None, QuoteId=quote_id, AcceptedAt=stamp))
```

@javascript
The store gets two functions. `acceptQuote` records the acceptance, and `acceptedAt` reads it back.

```javascript
export function acceptQuote(quoteId, stamp) {
  quotes.set(quoteId, { ...quotes.get(quoteId), Status: "Accepted" });
  acceptances.set(quoteId, stamp);
}
```

* The quote's `Status` becomes `"Accepted"` by copying the object with `{ ...quotes.get(quoteId), ... }`.
* The time goes into `acceptances`, under the quote's Id.

```javascript
export function acceptedAt(quoteId) {
  return acceptances.get(quoteId) ?? null;
}
```

`acceptedAt` returns the stored time, or `null` when there isn't one.

The accept route:

```javascript
app.post("/loan-quotes/:quoteId/acceptance", (req, res) => {
  const body = readBody(req, res);
  if (body === null) return;
  const requestId = body.RequestId;
  const quoteId = req.params.quoteId;
  if (findQuote(quoteId) === null) return rejected(res, 404, requestId, ["No quote has that Id."]);
  if (acceptedAt(quoteId) !== null) return rejected(res, 409, requestId, ["The quote has already been accepted."]);
```

* `readBody` makes sure the body has a RequestId. The terms in the body are ignored.
* A second accept finds a stored time, and it answers `409`.

```javascript
  const stamp = new Date().toISOString().replace(/\.\d{3}Z$/, "Z");
  acceptQuote(quoteId, stamp);
  res
    .status(201)
    .set("Location", `/loan-quotes/${quoteId}/acceptance`)
    .json(answer(requestId, { QuoteId: quoteId, AcceptedAt: stamp }));
});
```

* `new Date().toISOString()` gives the time in the format `2026-12-15T18:46:10.123Z`. The `replace` removes the milliseconds, so the stamp matches the format of `/ping`.
* `res.status(201)` sets the status, and `.set("Location", ...)` sets the header.

Finally, the read route:

```javascript
app.get("/loan-quotes/:quoteId/acceptance", (req, res) => {
  const stamp = acceptedAt(req.params.quoteId);
  if (stamp === null) return rejected(res, 404, null, ["No quote has been accepted with that Id."]);
  res.json(answer(null, { QuoteId: req.params.quoteId, AcceptedAt: stamp }));
});
```

@all
## Try it

Accept the quote `7c9e6679-7425-40de-944b-e07fc1f90ae7`, the one the store starts with. Restart the server first if the quote has already been accepted:

```pwsh
curl.exe -i -X POST http://localhost:5000/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7/acceptance -H "Content-Type: application/json" -d '{"RequestId":"123ABC"}'
```

```text
HTTP/1.1 201 Created
location: /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7/acceptance
content-type: application/json

{"RequestId":"123ABC","Success":true,"Errors":[],"QuoteId":"7c9e6679-7425-40de-944b-e07fc1f90ae7","AcceptedAt":"2026-12-15T18:46:10Z"}
```

Accept it again:

```pwsh
curl.exe -i -X POST http://localhost:5000/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7/acceptance -H "Content-Type: application/json" -d '{"RequestId":"123ABC"}'
```

```text
HTTP/1.1 409 Conflict

{"RequestId":"123ABC","Success":false,"Errors":["The quote has already been accepted."]}
```

Try to change the accepted quote:

```pwsh
curl.exe -i -X PATCH http://localhost:5000/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7 -H "Content-Type: application/json" -d '{"RequestId":"123ABC","AnnualRate":0.05}'
```

```text
HTTP/1.1 409 Conflict

{"RequestId":"123ABC","Success":false,"Errors":["The quote has been accepted, so its terms can't change."]}
```

Read the acceptance back:

```pwsh
curl.exe http://localhost:5000/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7/acceptance
```

```json
{"RequestId":null,"Success":true,"Errors":[],"QuoteId":"7c9e6679-7425-40de-944b-e07fc1f90ae7","AcceptedAt":"2026-12-15T18:46:10Z"}
```

## Check it automatically

The check accepts a quote. It passes when the first accept answers `201 Created` with a `Location` header, a second accept answers `409 Conflict`, a PATCH on the accepted quote answers `409 Conflict`, and a read shows the status `Accepted`.

@csharp
Add this method inside the `QuoteTests` class in `ReferenceServer.Tests\QuoteTests.cs`, after the last test:

```csharp
    [Test]
    public async Task Accepting_a_quote_blocks_a_second_accept_and_any_change()
    {
        string id = await CreateQuote();
        var (accepted, location, _) = await Send(HttpMethod.Post, $"/loan-quotes/{id}/acceptance", """{"RequestId":"123ABC"}""");
        Assert.That(accepted, Is.EqualTo(201));
        Assert.That(location, Is.EqualTo($"/loan-quotes/{id}/acceptance"));
        var (again, _, _) = await Send(HttpMethod.Post, $"/loan-quotes/{id}/acceptance", """{"RequestId":"123ABC"}""");
        Assert.That(again, Is.EqualTo(409));
        var (changed, _, _) = await Send(HttpMethod.Patch, $"/loan-quotes/{id}", """{"RequestId":"123ABC","AnnualRate":0.05}""");
        Assert.That(changed, Is.EqualTo(409));
        var (_, _, read) = await Send(HttpMethod.Get, $"/loan-quotes/{id}");
        Assert.That(read.GetProperty("Status").GetString(), Is.EqualTo("Accepted"));
    }
```

From the solution folder, in a second PowerShell 7 window, run:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 6`.

@python
Add this function to the end of `tests\test.py`:

```python
def test_accepting_a_quote_blocks_a_second_accept_and_any_change():
    quote_id = create_quote()
    status, headers, _ = call("POST", f"/loan-quotes/{quote_id}/acceptance", {"RequestId": "123ABC"})
    assert status == 201
    assert headers["Location"] == f"/loan-quotes/{quote_id}/acceptance"
    status, _, _ = call("POST", f"/loan-quotes/{quote_id}/acceptance", {"RequestId": "123ABC"})
    assert status == 409
    status, _, _ = call("PATCH", f"/loan-quotes/{quote_id}", {"RequestId": "123ABC", "AnnualRate": 0.05})
    assert status == 409
    status, _, answer = call("GET", f"/loan-quotes/{quote_id}")
    assert answer["Status"] == "Accepted"
```

Run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `6 passed`.

@javascript
Add this test to the end of `tests/test.js`:

```javascript
test("accepting a quote blocks a second accept and any change", async () => {
  const quoteId = await createQuote();
  const accepted = await call("POST", `/loan-quotes/${quoteId}/acceptance`, { RequestId: "123ABC" });
  assert.equal(accepted.status, 201);
  assert.equal(accepted.location, `/loan-quotes/${quoteId}/acceptance`);
  const again = await call("POST", `/loan-quotes/${quoteId}/acceptance`, { RequestId: "123ABC" });
  assert.equal(again.status, 409);
  const changed = await call("PATCH", `/loan-quotes/${quoteId}`, { RequestId: "123ABC", AnnualRate: 0.05 });
  assert.equal(changed.status, 409);
  const read = await call("GET", `/loan-quotes/${quoteId}`);
  assert.equal(read.answer.Status, "Accepted");
});
```

Run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 6`.

~~~

---
