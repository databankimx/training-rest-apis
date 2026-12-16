# Acceptance as a Resource

~~~paths
@all
Accepting a quote is different from calculating one. It changes the quote, and the customer's agreement has to be kept. So acceptance stays a resource: it has its own address under the quote, `/loan-quotes/{id}/acceptance`, and a POST there creates it.

Chapter 7 built this, and the code is unchanged. This step looks at why it fits the resource design, and what the answer should look like.

The answer is `201 Created`, with a Location header that points at the acceptance. The server sets the time, and the caller sends only its RequestId.

> **Common mistake: making acceptance an action.** `POST /accept-quote` with the Id in the body would work, but it hides the record. A sub-resource keeps the acceptance findable at its own address, and a later `GET` can read it back.

The complete files for this step are in the Complete files lesson after this one. The snippet below is the accept route.

@csharp
The route is in `QuotesController`:

```csharp
    [HttpPost("loan-quotes/{id}/acceptance")]
    public async Task<IActionResult> AcceptQuote(string id)
```

* The address sits under the quote's Id, so the acceptance belongs to that quote.
* The caller's body carries only the RequestId.

@python
The route is in `app.py`:

```python
@app.post("/loan-quotes/{quote_id}/acceptance")
async def accept_quote(quote_id: str, request: Request):
```

* The address sits under the quote's Id.
* The caller's body carries only the RequestId.

@javascript
The route is in `server.js`:

```javascript
app.post("/loan-quotes/:quoteId/acceptance", (req, res) => {
```

* The address sits under the quote's Id.
* The caller's body carries only the RequestId.

Restart the server first, so the seeded quote is back. Then send `POST /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7/acceptance` with `{"RequestId":""}`. You should get `201 Created`. Send it again, and you should get `409 Conflict`.
~~~
