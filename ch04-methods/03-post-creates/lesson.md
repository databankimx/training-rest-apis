# POST Creates

`POST` creates something new, and the server picks its address. Here's the same create request sent twice, with the same terms each time:

```text
POST /loan-quotes
{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":12}
```

The body can carry a `RequestId`. When it does, the answer repeats it, so the caller can match each answer to the request it came from. The field is optional, so a body without one still creates the quote.

The first answer:

```text
201 Created
Location: /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7
```

The second answer:

```text
201 Created
Location: /loan-quotes/b3d1f0a2-58e4-4c1b-9a3e-2f6d8c71e905
```

The two answers have different `Location` headers, so the server now holds two quotes with identical terms:

| Id | Amount | AnnualRate | TermMonths | MonthlyPayment |
|---|---|---|---|---|
| `7c9e6679-7425-40de-944b-e07fc1f90ae7` | 10000 | 0.06 | 12 | 860.66 |
| `b3d1f0a2-58e4-4c1b-9a3e-2f6d8c71e905` | 10000 | 0.06 | 12 | 860.66 |

That's why `POST` isn't idempotent. Every call creates one more record, so the state after two calls is different from the state after one.

A caller who sent the request twice by accident now has two quotes, and only one of them is the one they meant. A later part of this tutorial covers how an API protects a caller who retries.

The route declaration for the create is the one from Nouns, Not Actions, with the same URL and method:

~~~examples readonly
The create route declares the collection's URL with the POST method.

```csharp
[HttpPost("loan-quotes")]
public IActionResult CreateQuote()
{
    throw new NotImplementedException("A later lesson fills this in.");
}
```

```python
@app.post("/loan-quotes")
def create_quote():
    raise NotImplementedError("A later lesson fills this in.")
```

```javascript
app.post("/loan-quotes", (req, res) => {
  throw new Error("A later lesson fills this in.");
});
```
~~~

> **Aside: POST is the default, not the safe choice.** Many developers reach for `POST` for anything that has a body, because it's the method that accepts one. That's fine for creating a quote. It's the wrong choice for a read that needs a body, and the PUT and PATCH lesson covers changes.

---
