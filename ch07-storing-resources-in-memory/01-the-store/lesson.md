# The Store

~~~paths
@all
Every request so far has been answered and then forgotten. A quote can't work that way, because the customer has to find it again. This lesson builds the place where quotes live: a store, which is a collection kept in the server's memory. Each quote is stored under its Id. There's no database behind it, so when the server stops, the store goes with it.

This lesson also adds the helpers that every quote route will share. You'll see each one explained below. The list route at the end is the first to use them, and the later lessons use the rest.

The complete files for this lesson are in the Complete files lesson after this one. Copy them from there, since the snippets above are only the parts that change.

The quote routes follow the rules of the specification. A `RequestId` in a body is optional. When a request sends one, it must be text that isn't blank, and every answer repeats it. A `GET` has no body, so it takes `RequestId` from the query string, with the same rule.

@csharp
### The store

The store is a static class. "Static" means there's one copy of it for the whole program, and you call its methods without creating an object first. Its data sits in one dictionary.

```csharp
public sealed record Quote(string Id, decimal Amount, decimal AnnualRate, int TermMonths, decimal MonthlyPayment, string Status);
```

* A `record` is a small class that holds values. Its fields can't change after it's made. To change a quote, the store makes a new copy with the new values.

```csharp
public static class QuoteStore
{
    private static readonly ConcurrentDictionary<string, Quote> quotes = new();

    public static IReadOnlyList<Quote> All() => quotes.Values.ToList();
```

* `quotes` maps each Id to its quote.
* A `ConcurrentDictionary` is a dictionary that's safe to use when several requests run at the same time.
* `All()` returns the quotes as a list. The `=>` arrow means the method's body is one expression.

```csharp
    public static Quote Add(decimal amount, decimal annualRate, int termMonths, decimal payment)
    {
        var quote = new Quote(Guid.NewGuid().ToString(), amount, annualRate, termMonths, payment, "Open");
        quotes[quote.Id] = quote;
        return quote;
    }
```

* `Guid.NewGuid()` makes a new unique Id.
* Every new quote starts with the status `Open`.
* `quotes[quote.Id] = quote` stores the quote under its Id.

### The controller helpers

The controller is the class that answers the requests. Its first helper reads the body and the optional `RequestId`:

```csharp
    private async Task<(JsonElement? Body, string? RequestId, IActionResult? Error)> ReadRequest()
    {
        if (!Requests.IsJson(Request))
        {
            return (null, null, RejectUnsupportedType());
        }
        var errors = new List<string>();
        var body = await Requests.ReadBodyAsync(Request, errors);
        if (body is null)
        {
            return (null, null, Rejected(400, null, errors));
        }
        string? requestId = Requests.ReadOptionalRequestId(body.Value, errors);
        if (errors.Count > 0)
        {
            return (null, null, Rejected(400, null, errors));
        }
        return (body, requestId, null);
    }
```

`ReadRequest` reads the body, and it does this in order:

* It checks the `Content-Type` header. If the request isn't JSON, it answers `415`.
* It reads the body into a `JsonElement`. If the body isn't valid JSON, or isn't an object, it answers `400`.
* It reads the `RequestId` if the body has one. If that value isn't text that's blank-free, it answers `400`. A body without a `RequestId` is fine.
* If everything is fine, it returns the body and the RequestId, with no error answer. The caller checks the third item in the tuple: when it's `null`, the request was good.

The next helper checks the loan terms. It's used by the create route in a later lesson:

```csharp
    private static List<string> CheckTerms(JsonElement body, bool allRequired)
    {
        var errors = new List<string>();
        foreach (string name in new[] { "Amount", "AnnualRate", "TermMonths" })
        {
            if (!body.TryGetProperty(name, out var value))
            {
                if (allRequired)
                {
                    errors.Add($"{name} is required.");
                }
                continue;
            }
            if (value.ValueKind != JsonValueKind.Number)
            {
                errors.Add($"{name} must be a number.");
            }
            else if (name == "TermMonths" && !value.TryGetInt32(out _))
            {
                errors.Add("TermMonths must be a whole number.");
            }
        }
        return errors;
    }
```

`CheckTerms` looks at each of the three terms:

* If a term is missing, it adds "is required." only when `allRequired` is `true`.
* If a term is present but isn't a number, it adds "must be a number."
* `TryGetInt32` checks that `TermMonths` is a whole number.

The list route is the first to use the helpers:

```csharp
    // A GET has no body, so RequestId comes from the query string. It's optional, with the same rule.
    [HttpGet("loan-quotes")]
    public IActionResult ListQuotes()
    {
        string? requestId = null;
        if (Request.Query.TryGetValue("RequestId", out var values))
        {
            requestId = values.ToString();
            if (string.IsNullOrWhiteSpace(requestId))
            {
                return Rejected(400, null, new List<string> { "RequestId must be text that isn't blank." });
            }
        }
        // The answer leaves RequestId out when the request didn't send one.
        var answer = new Dictionary<string, object?>();
        if (requestId is not null)
        {
            answer["RequestId"] = requestId;
        }
        answer["Success"] = true;
        answer["Errors"] = new List<string>();
        answer["Quotes"] = QuoteStore.All();
        return StatusCode(200, answer);
    }
```

* `[HttpGet("loan-quotes")]` tells ASP.NET Core that this method answers a GET to `/loan-quotes`.
* `Request.Query` holds the values from the query string. `TryGetValue` finds `RequestId` when the caller sent one.
* The answer is built as a dictionary, so `RequestId` can be left out entirely when the request didn't send one. A `null` value would still appear in the JSON.

@python
### The store

The store is a module named `store.py`. A module is a file that other files can import, and its variables last as long as the server runs.

```python
import uuid

_quotes: dict[str, dict] = {}
```

* `_quotes` is a dictionary. Its keys are quote Ids, and its values are the quotes. The leading underscore is a convention that says "only this module uses this name."
* `import uuid` brings in the module that makes unique Ids.

```python
def all_quotes() -> list[dict]:
    return list(_quotes.values())
```

`list(...)` makes a new list from the dictionary's values. The caller gets a copy it can look at, but it can't change the store by changing that list.

```python
def add(amount, annual_rate, term_months, payment: float) -> dict:
    quote_id = str(uuid.uuid4())
    quote = {
        "Id": quote_id,
        "Amount": amount,
        "AnnualRate": annual_rate,
        "TermMonths": term_months,
        "MonthlyPayment": payment,
        "Status": "Open",
    }
    _quotes[quote_id] = quote
    return quote
```

* `uuid.uuid4()` makes a new unique Id, which is written as text with `str(...)`.
* The quote is a dictionary with the keys the API uses. Every new quote starts with `"Status": "Open"`.
* `_quotes[quote_id] = quote` stores the quote, and `return quote` gives it back to the caller.

### The app helpers

These helpers live in `app.py`, next to the other routes.

```python
def envelope(request_id, **data) -> dict:
    """The response base comes first, then the answer's own data. RequestId appears only when the request sent one."""
    answer = {} if request_id is None else {"RequestId": request_id}
    answer.update({"Success": True, "Errors": [], **data})
    return answer
```

* `envelope` builds the response. `RequestId` comes first, and only when there is one. `Success` and `Errors` follow it.
* `**data` collects any extra named values, such as `Quotes=...`, into a dictionary. Putting `**data` at the end adds those values to the answer.

```python
def read_request_id(body: dict, errors: list) -> str | None:
    """RequestId is optional in a body. When the body has one, it must be text that isn't blank."""
    if "RequestId" not in body:
        return None
    value = body["RequestId"]
    if isinstance(value, str) and value.strip():
        return value
    errors.append("RequestId must be text that isn't blank.")
    return None
```

* `"RequestId" not in body` is `True` when the caller left the field out. The function returns `None`, which is not an error.
* A value that's present must be a string that isn't blank. JSON `null` is present, and it fails the check.

```python
def read_query_request_id(request: Request, errors: list) -> str | None:
    """A GET has no body, so RequestId comes from the query string. It's optional, with the same rule."""
    if "RequestId" not in request.query_params:
        return None
    value = request.query_params["RequestId"]
    if value.strip():
        return value
    errors.append("RequestId must be text that isn't blank.")
    return None
```

* `request.query_params` holds the values after the `?` in the address.
* The same rule applies as for a body: no `RequestId` is fine, and a blank one is an error.

```python
def check_terms(body: dict, required: bool) -> list:
    """Checks each term that's present is a number. When required is True, a missing term also adds its message."""
    errors = []
    for name in ("Amount", "AnnualRate", "TermMonths"):
        if name not in body:
            if required:
                errors.append(f"{name} is required.")
            continue
        value = body[name]
        if isinstance(value, bool) or not isinstance(value, (int, float)):
            errors.append(f"{name} must be a number.")
        elif name == "TermMonths" and not isinstance(value, int):
            errors.append("TermMonths must be a whole number.")
    return errors
```

* The loop checks each of the three terms, in order.
* `name not in body` is `True` when the caller left the term out. It adds "is required." only when `required` is `True`, and `continue` moves on to the next term.
* `isinstance(value, bool)` is there because Python treats `True` as a number. Without that check, `true` in the JSON would pass.
* The last `elif` checks that `TermMonths` is a whole number.

```python
async def read_body(request: Request):
    """Reads a JSON object. Returns (body, None), or (None, the error answer)."""
    if not is_json(request):
        return None, unsupported_type()
    try:
        body = json.loads(await request.body())
    except ValueError:
        return None, rejected(400, None, ["The body must be valid JSON."])
    if not isinstance(body, dict):
        return None, rejected(400, None, ["The body must be a JSON object."])
    return body, None
```

`read_body` works in the same order as the C# `ReadRequest`:

* It checks the `Content-Type` header with `is_json`, and answers `415` when the header is wrong.
* It parses the body with `json.loads`. Bad JSON raises `ValueError`, which the `except` catches, and the answer is `400`.
* It checks the body is a dictionary (a JSON object).
* It returns a pair: the body and `None` on success, or `None` and the error answer on failure. The route checks the second item and returns the error when it's there.

The next lesson's create route is the first to call `read_body`, together with `read_request_id`. The list route uses the two query-string helpers:

```python
@app.get("/loan-quotes")
def list_quotes(request: Request):
    errors = []
    request_id = read_query_request_id(request, errors)
    if errors:
        return rejected(400, None, errors)
    return JSONResponse(envelope(request_id, Quotes=store.all_quotes()))
```

* `@app.get("/loan-quotes")` is a decorator. It connects this function to a GET request for `/loan-quotes`.
* `read_query_request_id` returns `None` when the caller didn't send a `RequestId`, so `envelope` leaves it out of the answer.

@javascript
### The store

The store is a module named `store.js`. It keeps its quotes in a `Map`. A `Map` is a dictionary whose keys can be any value, and here the keys are Ids.

```javascript
import { randomUUID } from "node:crypto";

const quotes = new Map();
```

* `randomUUID` comes from Node's built-in `crypto` module, and it makes a new unique Id.
* `quotes` maps each Id to its quote.

```javascript
export function allQuotes() {
  return [...quotes.values()];
}
```

`export` makes a function available to other files. `[...quotes.values()]` spreads the values into a new array, so the caller gets a copy.

```javascript
export function addQuote(amount, annualRate, termMonths, payment) {
  const quote = {
    Id: randomUUID(),
    Amount: amount,
    AnnualRate: annualRate,
    TermMonths: termMonths,
    MonthlyPayment: payment,
    Status: "Open",
  };
  quotes.set(quote.Id, quote);
  return quote;
}
```

* The quote is a plain object with the keys the API uses. Every new quote starts with `Status: "Open"`.
* `quotes.set(quote.Id, quote)` stores the quote under its Id.

### The server helpers

These helpers live in `server.js`, above the routes.

```javascript
function answer(requestId, data) {
  const base = requestId === null ? {} : { RequestId: requestId };
  return { ...base, Success: true, Errors: [], ...data };
}
```

`answer` builds the response. The `RequestId` comes first, and only when there is one. The `...data` spread copies the quote's fields after the response base.

```javascript
function readRequestId(body, errors) {
  if (!("RequestId" in body)) return null;
  const value = body.RequestId;
  if (typeof value === "string" && value.trim() !== "") return value;
  errors.push("RequestId must be text that isn't blank.");
  return null;
}
```

* `"RequestId" in body` is `false` when the caller left the field out. The function returns `null`, which is not an error.
* A value that's present must be a string that isn't blank. JSON `null` is present, and it fails the check.

```javascript
function readQueryRequestId(req, errors) {
  if (!("RequestId" in req.query)) return null;
  const value = req.query.RequestId;
  if (typeof value === "string" && value.trim() !== "") return value;
  errors.push("RequestId must be text that isn't blank.");
  return null;
}
```

* `req.query` holds the values after the `?` in the address. Express fills it in for you.
* The same rule applies as for a body: no `RequestId` is fine, and a blank one is an error.

```javascript
function checkTerms(body, required) {
  const errors = [];
  for (const name of ["Amount", "AnnualRate", "TermMonths"]) {
    if (!(name in body)) {
      if (required) errors.push(`${name} is required.`);
      continue;
    }
    const value = body[name];
    if (typeof value !== "number") errors.push(`${name} must be a number.`);
    else if (name === "TermMonths" && !Number.isInteger(value)) errors.push("TermMonths must be a whole number.");
  }
  return errors;
}
```

* `name in body` is `false` when the caller left the term out. It adds "is required." only when `required` is `true`.
* `typeof value !== "number"` catches text, `true`, and `null`.
* `Number.isInteger` checks that `TermMonths` is a whole number.

```javascript
function readBody(req, res) {
  if (!isJson(req)) {
    rejected(res, 415, null, ["The Content-Type must be application/json."]);
    return null;
  }
  let body;
  try {
    body = JSON.parse(req.body ?? "");
  } catch {
    rejected(res, 400, null, ["The body must be valid JSON."]);
    return null;
  }
  if (body === null || typeof body !== "object" || Array.isArray(body)) {
    rejected(res, 400, null, ["The body must be a JSON object."]);
    return null;
  }
  return body;
}
```

`readBody` works in the same order as the C# and Python versions:

* It checks the `Content-Type` with `isJson`, and sends `415` when the header is wrong.
* `JSON.parse` turns the text into an object. Bad JSON throws an error, which the `catch` turns into a `400`.
* It checks that the body is an object, not `null` or an array.
* The helper sends the error answer itself and returns `null`. A route stops when it gets `null` back.

The next lesson's create route is the first to call `readBody`, together with `readRequestId`. The list route uses the query-string helper:

```javascript
app.get("/loan-quotes", (req, res) => {
  const errors = [];
  const requestId = readQueryRequestId(req, errors);
  if (errors.length > 0) return rejected(res, 400, null, errors);
  res.json(answer(requestId, { Quotes: allQuotes() }));
});
```

* `app.get` connects this function to a GET for `/loan-quotes`.
* `res.json` sends the answer as JSON, with a `200 OK` status by default.

@all
## Try it

The store isn't empty when the server starts. It holds one quote already, with the Id `7c9e6679-7425-40de-944b-e07fc1f90ae7`. The later lessons in this chapter use that quote, so this is the first place you'll see its Id. Ask for the list:

```pwsh
curl.exe -i http://localhost:5000/loan-quotes
```

The answer is `200 OK`, with the starting quote in the list:

```json
{"Success":true,"Errors":[],"Quotes":[{"Id":"7c9e6679-7425-40de-944b-e07fc1f90ae7","Amount":10000,"AnnualRate":0.06,"TermMonths":12,"MonthlyPayment":860.66,"Status":"Open"}]}
```

The answer has no `RequestId`, because the request didn't send one. Now add one to the query string:

```pwsh
curl.exe -i "http://localhost:5000/loan-quotes?RequestId=123ABC"
```

This time the answer repeats it, as its first field, and the list is the same. The quotes are in a `Quotes` array, so a caller reads the list from there.

## Check it automatically

The check lists the quotes. It passes when the answer is `200 OK` with a `Quotes` list, and when a `RequestId` in the query string comes back in the answer.

The check file has two parts. A helper sends requests and turns each answer into three values: the status, the headers, and the body. Every test uses it, so it's worth reading first.

@csharp
The helper is `Send`. It's a method of the `QuoteTests` class, which uses a shared `HttpClient` for every request:

```csharp
    private static readonly HttpClient Client = new() { BaseAddress = new Uri("http://localhost:5000") };
```

```csharp
    private static async Task<(int Status, string? Location, JsonElement Body)> Send(HttpMethod method, string path, string? json = null)
    {
        var request = new HttpRequestMessage(method, path);
        if (json is not null)
        {
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }
        var response = await Client.SendAsync(request);
        string text = await response.Content.ReadAsStringAsync();
        JsonElement body = text.Length == 0 ? default : JsonDocument.Parse(text).RootElement.Clone();
        return ((int)response.StatusCode, response.Headers.Location?.ToString(), body);
    }
```

* `Send` returns a tuple: the status, the `Location` header, and the body as a `JsonElement`.
* An empty body, such as a `204`, becomes a default `JsonElement`, and the test doesn't read it.

Later tests need a quote that already exists, so the class also has a `CreateQuote` helper. It sends a standard quote, checks that the server created it, and returns its Id:

```csharp
    private static async Task<string> CreateQuote()
    {
        var (status, _, body) = await Send(HttpMethod.Post, "/loan-quotes", """{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":12}""");
        Assert.That(status, Is.EqualTo(201));
        return body.GetProperty("Id").GetString()!;
    }
```

The tests are async methods with the `[Test]` attribute, which NUnit uses to find them:

```csharp
    [Test]
    public async Task List_answers_with_the_quotes_it_holds()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(body.GetProperty("Quotes").ValueKind, Is.EqualTo(JsonValueKind.Array));
        Assert.That(body.TryGetProperty("RequestId", out _), Is.False);
    }

    [Test]
    public async Task List_repeats_the_request_id_when_one_is_sent()
    {
        var (status, _, body) = await Send(HttpMethod.Get, "/loan-quotes?RequestId=123ABC");
        Assert.That(status, Is.EqualTo(200));
        Assert.That(body.GetProperty("RequestId").GetString(), Is.EqualTo("123ABC"));
    }
```

* `var (status, _, body)` unpacks the tuple, and `_` skips the Location value.
* `Assert.That` fails the test when its condition is false.

Create `ReferenceServer.Tests\QuoteTests.cs` in the test project from the lesson Create Your Project, with the `Client` field, the `Send` helper, the `CreateQuote` helper, and these tests inside the class. The class is `public class QuoteTests`, with the `[TestFixture]` attribute above it. From the solution folder, in a second PowerShell 7 window, run:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 2`.

@python
The helper is `call`. It sends one request and returns the status, the headers, and the parsed answer:

```python
def call(method, path, body=None):
    data = None if body is None else json.dumps(body).encode("utf-8")
    request = urllib.request.Request(f"{BASE}{path}", data=data, headers={"Content-Type": "application/json"}, method=method)
    try:
        with urllib.request.urlopen(request, timeout=5) as response:
            status, headers, text = response.status, response.headers, response.read().decode("utf-8")
    except urllib.error.HTTPError as error:
        status, headers, text = error.code, error.headers, error.read().decode("utf-8")
    return status, headers, (json.loads(text) if text else None)
```

* `urllib` is part of Python, so the check needs no extra package.
* When the status is an error, `urlopen` raises `HTTPError`. The `except` branch reads the status and body from the error instead.
* An empty body, such as the one a `204` sends, becomes `None`.

Later tests need a quote that already exists, so the file also has a `create_quote` helper. It sends a standard quote, checks that the server created it, and returns its Id:

```python
def create_quote():
    status, _, answer = call("POST", "/loan-quotes", {"RequestId": "123ABC", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12})
    assert status == 201
    return answer["Id"]
```

The tests are functions. Their names say what they check, and each `assert` must be true for the test to pass:

```python
def test_list_answers_with_the_quotes_it_holds():
    status, _, answer = call("GET", "/loan-quotes")
    assert status == 200
    assert answer["Success"] is True
    assert isinstance(answer["Quotes"], list)
    assert "RequestId" not in answer


def test_list_repeats_the_request_id_when_one_is_sent():
    status, _, answer = call("GET", "/loan-quotes?RequestId=123ABC")
    assert status == 200
    assert answer["RequestId"] == "123ABC"
```

* `_` means "I don't need this value."
* `assert` stops the test and marks it as failed when its condition is false.

Create `tests\test.py` in your project's `tests` folder. It needs the imports at the top, the `BASE` address, and the `call` and `create_quote` helpers above, and then the two tests. With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `2 passed`.

@javascript
The helper is `call`. It sends one request and returns the status, the location header, and the parsed answer:

```javascript
async function call(method, path, body) {
  const response = await fetch(`${BASE}${path}`, {
    method,
    headers: { "Content-Type": "application/json" },
    body: body === undefined ? undefined : JSON.stringify(body),
  });
  const text = await response.text();
  return { status: response.status, location: response.headers.get("Location"), answer: text ? JSON.parse(text) : null };
}
```

* `fetch` is built into Node, so the check needs no extra package.
* `JSON.stringify` turns the body object into text, and `JSON.parse` turns the answer back into an object.
* An empty answer, such as the one a `204` sends, becomes `null`.

Later tests need a quote that already exists, so the file also has a `createQuote` helper. It sends a standard quote, checks that the server created it, and returns its Id:

```javascript
async function createQuote() {
  const { status, answer } = await call("POST", "/loan-quotes", { RequestId: "123ABC", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 });
  assert.equal(status, 201);
  return answer.Id;
}
```

Each test is one call to `test`, with its name, and `assert` checks each fact:

```javascript
test("list answers with the quotes it holds", async () => {
  const { status, answer } = await call("GET", "/loan-quotes");
  assert.equal(status, 200);
  assert.equal(answer.Success, true);
  assert.ok(Array.isArray(answer.Quotes));
  assert.equal("RequestId" in answer, false);
});

test("list repeats the request id when one is sent", async () => {
  const { status, answer } = await call("GET", "/loan-quotes?RequestId=123ABC");
  assert.equal(status, 200);
  assert.equal(answer.RequestId, "123ABC");
});
```

Create `tests/test.js` in your project's `tests` folder, with the imports and the `call` helper above, and then the tests. With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 2`.

~~~

---
