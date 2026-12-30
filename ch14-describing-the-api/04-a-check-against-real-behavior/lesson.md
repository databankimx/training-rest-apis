# A Check Against Real Behavior

~~~paths
@all
A description can be wrong in a quiet way. It can list a code the server never sends, or show an example field the server doesn't return. A caller who trusts the description finds the mismatch only when their code breaks. This lesson adds checks that compare the description with the real server, so a wrong description fails the check before a caller finds it.

The check doesn't read the code of the server. It sends real requests and compares what comes back with what the description promises.

@python
The read route's documented codes are compared with the codes the server really sends. The check asks for a quote that exists, and one that doesn't, then compares the two answers with the description:

```python
def test_documented_read_one_codes_match_the_real_answers():
    _, document = call("GET", "/openapi.json")
    documented = set(document["paths"]["/loan-quotes/{quote_id}"]["get"]["responses"])
    seen = {str(call("GET", f"/loan-quotes/{SEED_QUOTE}")[0]), str(call("GET", "/loan-quotes/00000000-0000-4000-8000-0000000000ff")[0])}
    assert seen == {"200", "404"}
    assert seen <= documented
```

* The check fails if the server sends a code the description doesn't list, or if the description lists a code that the test doesn't see.
* The create route's check does the same with a request that is missing its terms, which the server answers with 400.

@javascript
The JavaScript check reads the same description and compares it with the same two requests:

```javascript
test("documented read-one codes match the real answers", async () => {
  const { answer: document } = await call("GET", "/openapi.json");
  const documented = Object.keys(document.paths["/loan-quotes/{quoteId}"].get.responses);
  const seen = new Set([
    String((await call("GET", `/loan-quotes/${SEED_QUOTE}`)).status),
    String((await call("GET", "/loan-quotes/00000000-0000-4000-8000-0000000000ff")).status),
  ]);
  assert.deepEqual([...seen].sort((a, b) => a.localeCompare(b)), ["200", "404"]);
  for (const code of seen) assert.ok(documented.includes(code));
});
```

* The check uses `Set` to collect the codes it sees, so a code that appears twice counts once.
* Both checks keep the description honest without reading the server's code.

@csharp
In C#, Swashbuckle reads the codes from `[ProducesResponseType]` attributes on each action, so the description takes its codes from the same place the server does:

```csharp
[HttpGet("loan-quotes/{id}")]
[ProducesResponseType(200)]
[ProducesResponseType(404)]
public IActionResult GetQuote(string id)
```

* The checks compare the documented codes with the answers the server really gives. A code the server never sends fails the check.

~~~

~~~paths
@all
## Try it

Start the server from the runner for this lesson. Ask for a quote that doesn't exist. The answer is `HTTP/1.1 404 Not Found`, which the description says:

```pwsh
curl.exe -i http://localhost:5000/loan-quotes/00000000-0000-4000-8000-0000000000ff
```

## Check it automatically

The check file has eighty-four tests. Two are new. They compare the read route's documented codes, and the create route's documented codes, with real answers.

@python
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `84 passed`.

@javascript
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 84`.

@csharp
With the server running, run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that says `Passed!` with `Passed: 84`.

~~~
