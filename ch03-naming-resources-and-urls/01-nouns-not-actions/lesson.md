# Nouns, Not Actions

The two designs in Two Designs Side by Side show the difference right away, in their URLs:

| Design | URL | What the URL names |
|---|---|---|
| Action | `POST /calculate-payment` | A calculation to run |
| Resource | `POST /loan-quotes` | The collection of quotes |

The action URL names a verb. The resource URL names a thing. That's the core rule of resource design: a URL names a thing, and the HTTP method says what to do with it.

A loan quote is a thing the server keeps. A caller can point at it, read it, change it, and remove it. So it gets a noun, and the verb comes from the method. Here's the same set of jobs written both ways:

| What the caller wants | Action-style URL | Resource-style URL |
|---|---|---|
| Create a quote | `POST /createQuote` | `POST /loan-quotes` |
| Read a quote | `GET /getQuote?id=42` | `GET /loan-quotes/42` |
| Change a quote | `POST /updateQuote` | `PUT /loan-quotes/42` |
| Remove a quote | `POST /deleteQuote` | `DELETE /loan-quotes/42` |

> **Common mistake.** `GET /getQuote` says "get" twice: once in the path, and once in the method. A GET already means read, so the verb in the path adds a second spelling and nothing else. Once that habit starts, every endpoint gets its own verb, and every caller has to learn a new vocabulary. The methods get a closer look later in this tutorial. For now, take PUT and DELETE as given.

Creating a quote is a `POST` to the collection. The caller sends the terms:

```text
POST /loan-quotes
{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":12}
```

The body can carry a `RequestId`. When it does, the answer repeats it, so the caller can match each answer to the request it came from. The field is optional, so a body without one still creates the quote.

The answer is `201 Created`, with a `Location` header that gives the new quote's address, and a body that holds the quote:

```text
201 Created
Location: /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7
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

Reading the same quote back is a `GET` to the address the `Location` header gave:

```text
GET /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7
```

The answer is `200 OK`, with the same body as above. Status codes get a closer look later in this tutorial.

The quote examples in this lesson show the quote itself. The envelope fields, such as `Success` and `Errors`, are left out so the names stay in view. The list example in Collections and Identifiers shows the full envelope.

The route declarations look like this in each language. Only the URL and the method are part of the design here. A later lesson fills in the body.

~~~examples readonly
Each framework declares the route with the URL and the method together.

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
