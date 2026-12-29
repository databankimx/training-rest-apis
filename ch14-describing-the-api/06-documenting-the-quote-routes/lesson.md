# Documenting the Quote Routes

~~~paths
@all
The quote routes are the largest part of the API. Each one can be called under two versions, and each one has headers and answers that a caller needs to know. This lesson describes all of them: the list, create, read, replace, change, delete, accept, and the read of an acceptance.

Each quote route is described twice, once at `/v1` and once at `/v2`. Version 1 names the payment `MonthlyPayment`. Version 2 names it `PaymentAmount`. The unversioned addresses answer as version 1, but the description doesn't list them, so a caller always sees the address they should use.

The description also covers the headers a caller sends and receives. An `If-None-Match` header can return 304 Not Modified. An `Idempotency-Key` header can return 422 when a key is reused for a different request. A `Retry-After` header comes with the 429 answer when a client creates quotes too fast.

@python
Each quote route is written once in `DOCS`, and `documented_only` writes it under both versions:

```python
if path.startswith(QUOTE_ROUTE_PREFIX):
    described.setdefault(f"/v1{path}", {})[method] = deepcopy(combined)
    described.setdefault(f"/v2{path}", {})[method] = for_version_two(combined)
```

`for_version_two` renames the payment in every example for version 2:

```python
def for_version_two(value):
    if isinstance(value, dict):
        return {("PaymentAmount" if key == "MonthlyPayment" else key): for_version_two(item) for key, item in value.items()}
    if isinstance(value, list):
        return [for_version_two(item) for item in value]
    return value
```

* The examples stay in one place, and the version 2 copy is made from them.
* Headers are described as parameters or as response headers. The read answer lists `ETag`, `Cache-Control`, and `Vary`.
* Query values the routes read, such as `page` on the list and `RequestId` on the read and delete, are described as parameters with `in: query`. The same rule covers the list's filters and paging.

@javascript
The JavaScript description writes each version out by hand, so each path lists its own answer. The version 1 read route and the version 2 read route differ only in the examples:

```yaml
/v2/loan-quotes/{quoteId}:
  get:
    summary: Read one loan quote (version 2)
    parameters:
      - $ref: "#/components/parameters/QuoteIdPath"
      - $ref: "#/components/parameters/IfNoneMatch"
    responses:
      "200":
        description: The quote, with the payment named PaymentAmount.
        headers:
          ETag:
            description: A fingerprint of the quote. Send it back in If-None-Match or If-Match.
            schema:
              type: string
      "304":
        $ref: "#/components/responses/NotModified"
```

* The headers appear under the response they belong to, so a tool shows them where a caller looks.
* The parameters point at `components/parameters`, so each header is written once.

@csharp
The quote routes are documented under `/v1` and `/v2`. The version middleware removes the version before routing, so the controller has no version in its routes. To make the description list both versions, each action carries extra route attributes:

```csharp
[HttpGet("loan-quotes/{id}")]
[HttpGet("v1/loan-quotes/{id}")]
[HttpGet("v2/loan-quotes/{id}")]
[ProducesResponseType(200)]
[ProducesResponseType(304)]
[ProducesResponseType(404)]
public IActionResult GetQuote(string id)
```

* The `v1` and `v2` routes never match a real request, because the middleware removes the prefix before routing. They exist so Swashbuckle writes them into the description.
* The predicate keeps the versioned routes and drops the unversioned ones.
* `HeadersFilter.cs` documents the headers each route reads and sends, such as `ETag` on a read answer and `Idempotency-Key` on a create.

~~~

~~~paths
@all
## Try it

Start the server from the runner for this lesson. Read the seed quote under version 2. The answer has `PaymentAmount`:

```pwsh
curl.exe -s http://localhost:5000/v2/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7
```

Send the ETag from a read back in `If-None-Match`. The answer is `HTTP/1.1 304 Not Modified` with no body. Copy the ETag from the first answer's headers:

```pwsh
curl.exe -i http://localhost:5000/v1/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7
curl.exe -i http://localhost:5000/v1/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7 -H 'If-None-Match: "paste-the-etag-here"'
```

## Check it automatically

The check file has ninety-nine tests. Eleven are new. They check that both versions are described, that the unversioned addresses aren't, that each version's example uses its own payment name, that the read answer documents its headers, and that the 304, 409, 412, 422, 429, and 204 answers are real.

@python
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `99 passed`.

@javascript
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 99`.

@csharp
With the server running, run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that says `Passed!` with `Passed: 99`.

~~~
