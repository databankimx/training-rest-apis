# DELETE Removes

`DELETE` removes a quote. It's idempotent in the way that matters: after it runs, the server holds no quote at that address, however many times it runs.

The first call removes the quote and answers `204 No Content`, which means the request worked and there's no body to send back:

```text
DELETE /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7
```

```text
204 No Content
```

Reading the address afterward answers `404 Not Found`, because the record is gone:

```text
GET /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7
```

```text
404 Not Found
```

Now send the same `DELETE` again. The answer is `404 Not Found`, because there's no quote left to remove. The server's state hasn't changed since the first call, though. There's still no quote at that address.

| Call | Answer | Quote at that address afterward |
|---|---|---|
| First `DELETE` | `204 No Content` | None |
| Second `DELETE` | `404 Not Found` | None |

That's the difference between the answer and the state. The answer changed, and the state didn't. `DELETE` is idempotent, because the state after two calls matches the state after one.

> **Aside: what a 404 on retry means.** A client that retries a `DELETE` and gets a `404` can usually treat it as "already gone". If the client does that, it has to know the quote was removed by someone else, or by its own earlier call. A `404` from a retry doesn't tell the client which one happened.

> **Common mistake.** Some APIs answer a second `DELETE` with `200 OK` and a message that says the quote was deleted. That's a lie about the request, because nothing was deleted this time. The honest answer is `404`, or the delete was already done.

The route declaration for `DELETE` uses the same URL as the other methods for one quote:

~~~examples readonly
The delete route is the same URL as the read, change, and replace routes, with the DELETE method.

```csharp
[HttpDelete("loan-quotes/{id}")]
public IActionResult DeleteQuote(string id)
{
    throw new NotImplementedException("A later lesson fills this in.");
}
```

```python
@app.delete("/loan-quotes/{quote_id}")
def delete_quote(quote_id: str):
    raise NotImplementedError("A later lesson fills this in.")
```

```javascript
app.delete("/loan-quotes/:quoteId", (req, res) => {
  throw new Error("A later lesson fills this in.");
});
```
~~~

---
