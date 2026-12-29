# Documenting the Core Routes and Shared Errors

~~~paths
@all
The description now covers the routes that aren't about quotes: the home page, the ping, the two Test routes, and the payment calculation. These routes share two kinds of answer. A bad request answers with an error list, and a body that isn't JSON answers with 415. The description describes each shape once, and every route that can give it points at that one description.

This lesson also keeps the core routes at their own addresses. They aren't versioned, because they don't change between versions.

@python
A shared error shape is one dictionary, used by every route that can give it:

```python
ERROR_SCHEMA = {
    "type": "object",
    "required": ["Success", "Errors"],
    "properties": {
        "RequestId": {"type": ["string", "null"]},
        "Success": {"type": "boolean"},
        "Errors": {"type": "array", "items": {"type": "string"}},
    },
}
BAD_REQUEST = {"description": "The request isn't valid. Errors says what to fix.", "content": {"application/json": {"schema": ERROR_SCHEMA}}}
UNSUPPORTED_TYPE = {"description": "The Content-Type isn't application/json.", "content": {"application/json": {"schema": ERROR_SCHEMA}}}
```

The calculation route uses both:

```python
"/calculate-payment": {
    "post": {
        "requestBody": PAYMENT_REQUEST,
        "responses": {
            200: {"description": "The monthly payment for the terms.", "content": {"application/json": {"example": PAYMENT_EXAMPLE}}},
            400: BAD_REQUEST,
            415: UNSUPPORTED_TYPE,
        },
    },
},
```

* If the error shape ever changes, it changes in one place, and every route that uses it follows.
* The home page and the ping answer plain text, so their description says `text/plain`.

@javascript
The same shapes live under `components` in `openapi.yaml`, and each route points at them with `$ref`:

```yaml
components:
  responses:
    BadRequest:
      description: The request isn't valid. Errors says what to fix.
      content:
        application/json:
          schema:
            $ref: "#/components/schemas/Answer"
```

```yaml
"400":
  $ref: "#/components/responses/BadRequest"
```

* `$ref` means "use the shape at this address". The tools that read the description follow it.
* The `Answer` schema is listed once under `components/schemas`, and the responses refer to it.

@csharp
The core routes are documented the same way. The `DocInclusionPredicate` keeps them, and attributes on each action name their codes:

```csharp
[HttpPost("calculate-payment")]
[ProducesResponseType(200)]
[ProducesResponseType(400)]
[ProducesResponseType(415)]
public async Task<IActionResult> CalculatePayment()
```

* The root route has an empty path in ASP.NET Core. The predicate matches it with an empty string, and the description shows it as `/`.
* The `ExamplesFilter` adds the examples for the test and payment routes, as it does for the quote routes in the lesson titled Documenting the Quote Routes.

~~~

~~~paths
@all
## Try it

Start the server from the runner for this lesson. Send a body that isn't JSON to the Test route. The answer is `HTTP/1.1 415 Unsupported Media Type`:

```pwsh
curl.exe -i -X POST http://localhost:5000/test -H "Content-Type: text/plain" -d "hello"
```

Send a JSON body that has no `RequestId`. The answer is `HTTP/1.1 400 Bad Request`:

```pwsh
curl.exe -i -X POST http://localhost:5000/test -H "Content-Type: application/json" -d "{}"
```

## Check it automatically

The check file has eighty-eight tests. Four are new. They check that the core routes are in the description, that a request without a `RequestId` answers 400, that a plain text body answers 415, and that the calculation example gives the payment the description shows.

@python
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `88 passed`.

@javascript
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 88`.

@csharp
With the server running, run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that says `Passed!` with `Passed: 88`.

~~~
