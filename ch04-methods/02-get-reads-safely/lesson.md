# GET Reads Safely

`GET` reads. It's safe, so calling it changes nothing. Here's the quote from Nouns, Not Actions, read twice, and the stored record after both reads:

```text
GET /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7
```

```text
200 OK
```

```json
{
  "Id": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "Amount": 10000,
  "AnnualRate": 0.06,
  "TermMonths": 12,
  "MonthlyPayment": 860.66
}
```

The record after the first read and after the second read is the same. Both reads give the same answer, and neither one changes the store.

The list works the same way. `GET /loan-quotes` returns the quotes the server holds, and it leaves all of them where they are.

The route declarations look like this in each language. The URL and the method are the design. The body is left out, because a `GET` has none. The envelope fields, such as `Success` and `Errors`, are left out of the quote examples, as in the earlier lessons.

~~~examples readonly
Each framework declares the read route with the URL and the method together.

```csharp
[HttpGet("loan-quotes/{id}")]
public IActionResult GetQuote(string id)
{
    throw new NotImplementedException("A later lesson fills this in.");
}
```

```python
@app.get("/loan-quotes/{quote_id}")
def get_quote(quote_id: str):
    raise NotImplementedError("A later lesson fills this in.")
```

```javascript
app.get("/loan-quotes/:quoteId", (req, res) => {
  throw new Error("A later lesson fills this in.");
});
```
~~~

## A GET that changes the store

Here's a tempting shortcut. A caller wants the payment recalculated, so the API adds a flag to the read:

```text
GET /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7?recalculate=true
```

The answer may look right, but the call now writes to the store. Caches and crawlers are allowed to repeat a `GET`, or to skip one, and the server can't tell which. Each repeat could change the record in a way no one asked for. If the server needs to recalculate, the change belongs in a method that's allowed to write, and the PUT and PATCH lesson covers those.

> **Common mistake.** A `GET` with a side effect works until a cache or a crawler calls it. The bug shows up later, far from the code that caused it.

---
