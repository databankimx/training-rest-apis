# Request and Response Examples

~~~paths
@all
A description with only shapes tells a caller what fields exist. An example shows a working request and a real answer, so a caller can copy one and see it work. This lesson adds examples to the read route's answer, and to the create route's request and answer.

An example is a copy of real data. The check in the next lesson compares it against the server, so an example that drifts from the real answer fails.

@python
Each example is a Python value, kept in the same table as the rest of the description:

```python
QUOTE_EXAMPLE = {"Success": True, "Errors": [], "Id": "7c9e6679-7425-40de-944b-e07fc1f90ae7", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12, "MonthlyPayment": 860.66, "TotalPaid": 10327.92, "Status": "Open"}
CREATE_EXAMPLE = {"RequestId": "lesson-1", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}
```

The read answer and the create answer both show `QUOTE_EXAMPLE`, and the create route's request shows `CREATE_EXAMPLE`:

```python
"/loan-quotes": {
    "post": {
        "requestBody": {"required": True, "content": {"application/json": {"schema": {"type": "object"}, "example": CREATE_EXAMPLE}}},
        "responses": {
            201: {"description": "The quote was created. The Location header holds its address.", "content": {"application/json": {"schema": QUOTE_SCHEMA, "example": QUOTE_EXAMPLE}}},
        },
    },
},
```

* The example has no `RequestId`. A read answer includes one only when the request sent one, so the example shows the common case.
* The create request example includes a `RequestId`, so a caller sees where it goes.

@javascript
The examples are written into `openapi.yaml` directly:

```yaml
requestBody:
  required: true
  content:
    application/json:
      schema:
        type: object
      example:
        RequestId: lesson-1
        Amount: 10000
        AnnualRate: 0.06
        TermMonths: 12
```

* `example` sits beside `schema` in the media type, so a tool can show it as a starting point.
* The 400 answer has an example too. It shows the message a caller gets when a term has the wrong type.

@csharp
In C#, an operation filter adds each example after Swashbuckle has written the route. The filter is in `ExamplesFilter.cs`, and `Program.cs` registers it:

```csharp
options.OperationFilter<ExamplesFilter>();
```

Each example is a JSON string. The filter reads it with `JsonNode.Parse`, so the example shows the fields the server really sends:

```csharp
private const string QuoteExample = """{"Success":true,"Errors":[],"Id":"7c9e6679-7425-40de-944b-e07fc1f90ae7","Amount":10000,"AnnualRate":0.06,"TermMonths":12,"MonthlyPayment":860.66,"TotalPaid":10327.92,"Status":"Open"}""";
```

* The filter matches the route and its method, then sets the example on that route's answer or request body.
* The create route reads its body by hand, so the filter adds the request body itself. Without it, the page would show no body to send.

~~~

~~~paths
@all
## Try it

Start the server from the runner for this lesson. Send the create example from the description. The answer is `HTTP/1.1 201 Created`, with a `Location` header:

```pwsh
curl.exe -i -X POST http://localhost:5000/loan-quotes -H "Content-Type: application/json" -d "{\"RequestId\":\"lesson-1\",\"Amount\":10000,\"AnnualRate\":0.06,\"TermMonths\":12}"
```

## Check it automatically

The check file has eighty-two tests. Four are new. They check that the read answer has an example, that the create request has one, that the read example's fields appear in a real answer, and that the create example gets 201.

@python
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `82 passed`.

@javascript
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 82`.

@csharp
With the server running, run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that says `Passed!` with `Passed: 82`.

~~~
