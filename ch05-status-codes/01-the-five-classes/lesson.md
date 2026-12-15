# The Five Classes

A status code is three digits. The first digit names the class, and the class tells the caller what kind of answer it got:

| Class | Meaning | Examples |
|---|---|---|
| `1xx` | Information. The request is still in progress | `100 Continue` |
| `2xx` | Success. The request worked | `200 OK`, `201 Created`, `204 No Content` |
| `3xx` | Redirection. The caller must look somewhere else | `301 Moved Permanently`, `304 Not Modified` |
| `4xx` | Client error. The request was wrong, and sending it again unchanged won't help | `400 Bad Request`, `404 Not Found`, `422 Unprocessable Content` |
| `5xx` | Server error. The request may have been fine, and the server failed | `500 Internal Server Error` |

Two of those classes need the most care in an API you design. The `4xx` class says the caller did something to fix, and the `5xx` class says the server did. A caller who gets a `4xx` should stop and fix the request. A caller who gets a `5xx` may retry, because the request could be fine. Chapter 12 covers when and how to retry.

The `1xx` and `3xx` classes matter to you less in this tutorial. `304 Not Modified` comes back when Chapter 11's caching lets a caller reuse what it already has.

## Setting the code in your code

A handler sets the status code on the answer it builds. Every framework has a way to do it, and the reference server you built in Chapter 1 already uses one: its `rejected` helper takes a status code and an error list, and it sends both.

The snippets below show the same five answers from this chapter in each language: a `201` with a `Location` header, a `204` with no body, a `404`, a `422`, and a `200` with the quote. In each one, `quote` stands for the record the create step built, and the bodies are left out of the design. Chapter 7 fills them in.

### How the call sets the code

Each framework has a call that takes the code as an argument. Learn the arguments first, and the sample below will read easily.

* **C#.** `StatusCode(int statusCode, object? value)` is a method on `ControllerBase`, the base class of every controller. The first argument is the number, such as `201`. The second is the body, which the framework turns into JSON. Leave the body out, and the call is `StatusCode(204)`, which sends the code with no body. A `Location` header is set on `Response.Headers` before the call returns.
* **Python.** `JSONResponse(content, status_code=..., headers=...)`. `content` is the body, `status_code` is the number, and `headers` is a dictionary of extra headers, such as `Location`.
* **JavaScript.** `res.status(code)` sets the number. `.set(name, value)` sets a header, and `.json(body)` sends the body and ends the answer. The calls chain in that order, so the code is set before the body is sent.

### What happens when you don't set one

The default matters. If an action returns the data and never names a code, most frameworks answer `200 OK`. A developer who only returns objects gets `200` for every success, including a create that should answer `201`. The code has to be set on purpose.

> **Common mistake.** Returning the quote from a create action without setting a code works, and the caller gets a body. It also tells the caller the wrong thing: `200 OK` says the request returned a result, while `201 Created` says a new record exists at the `Location` address.

### The sample

~~~examples readonly
Each framework sets the status code in one place, a helper that every action calls. The action passes the number in, and the helper sends it.

```csharp
public abstract class ApiControllerBase : ControllerBase
{
    // The status code is set here. The caller passes it in, and StatusCode sends it.
    protected IActionResult Rejected(int status, string? requestId, List<string> errors) =>
        StatusCode(status, new ResponseBase { RequestId = requestId, Success = false, Errors = errors });
}

public sealed class QuotesController : ApiControllerBase
{
    [HttpPost("loan-quotes")]
    public IActionResult CreateQuote()
    {
        // Sets the Location header, then sets the status to 201 Created.
        Response.Headers.Location = $"/loan-quotes/{quote.Id}";
        return StatusCode(201, quote);
    }

    [HttpGet("loan-quotes/{id}")]
    public IActionResult GetQuote(string id)
    {
        if (quote is null)
        {
            // 404 Not Found, through the helper.
            return Rejected(404, null, new List<string> { "No quote has that Id." });
        }
        return StatusCode(200, quote);
    }

    [HttpDelete("loan-quotes/{id}")]
    public IActionResult DeleteQuote(string id)
    {
        // 204 No Content: success with no body.
        return StatusCode(204);
    }

    [HttpPost("loan-quotes/check-amount")]
    public IActionResult RejectNegativeAmount()
    {
        // 422 Unprocessable Content, through the helper.
        return Rejected(422, null, new List<string> { "Amount must be greater than 0." });
    }
}
```

```python
def rejected(status: int, request_id: str | None, errors: list) -> JSONResponse:
    # The status code is set here. The caller passes it in, and JSONResponse sends it.
    body = {}
    if request_id is not None:
        body["RequestId"] = request_id
    body["Success"] = False
    body["Errors"] = errors
    return JSONResponse(body, status_code=status)

@app.post("/loan-quotes")
def create_quote():
    # Sets the Location header, then sets the status to 201 Created.
    return JSONResponse(quote, status_code=201, headers={"Location": f"/loan-quotes/{quote['Id']}"})

@app.get("/loan-quotes/{quote_id}")
def get_quote(quote_id: str):
    if quote is None:
        # 404 Not Found, through the helper.
        return rejected(404, None, ["No quote has that Id."])
    return JSONResponse(quote, status_code=200)

@app.delete("/loan-quotes/{quote_id}")
def delete_quote(quote_id: str):
    # 204 No Content: success with no body.
    return Response(status_code=204)

@app.post("/loan-quotes/check-amount")
def reject_negative_amount():
    # 422 Unprocessable Content, through the helper.
    return rejected(422, None, ["Amount must be greater than 0."])
```

```javascript
// The status code is set here. The caller passes it in, and res.status sends it.
function rejected(res, status, requestId, errors) {
  const body = {};
  if (requestId !== null) body.RequestId = requestId;
  body.Success = false;
  body.Errors = errors;
  res.status(status).json(body);
}

app.post("/loan-quotes", (req, res) => {
  // Sets the Location header, then sets the status to 201 Created.
  res.status(201).set("Location", `/loan-quotes/${quote.Id}`).json(quote);
});

app.get("/loan-quotes/:quoteId", (req, res) => {
  if (quote === undefined) {
    // 404 Not Found, through the helper.
    rejected(res, 404, null, ["No quote has that Id."]);
    return;
  }
  res.status(200).json(quote);
});

app.delete("/loan-quotes/:quoteId", (req, res) => {
  // 204 No Content: success with no body.
  res.status(204).end();
});

app.post("/loan-quotes/check-amount", (req, res) => {
  // 422 Unprocessable Content, through the helper.
  rejected(res, 422, null, ["Amount must be greater than 0."]);
});
```
~~~

The status code is set in the helper, not in the action. Each action passes the number to the helper, and the helper passes it to the framework. The reference server you built in Chapter 1 has the same helper, and the Chapter 2 server uses it for every error answer.

Two things are the same in all three. The status code is set before the body, and the body is the only part that varies by the answer. A `204` sends no body at all, and a `Location` header goes with a `201`.

> **Aside: the class is the contract.** A caller that understands only the five classes can still handle most of your API correctly. Callers that check the exact code are more specific, and they're the ones who need the exact codes listed in the rest of this chapter.

---
