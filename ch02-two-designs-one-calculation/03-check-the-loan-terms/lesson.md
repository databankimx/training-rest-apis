# Check the Loan Terms

~~~paths
@all
Reading the terms isn't enough. A caller can send a negative amount, a rate above 100 percent, or a term that isn't a whole number of months, and the server has to say so. This step runs the checks in a fixed order and collects every problem into one list, the same way the body checks do.

The order is:

1. The body and `RequestId` checks from Chapter 1.
2. Each term must be present.
3. Each term must be a number, and `TermMonths` must be a whole number.
4. The library's limits check the values: an amount above 0 and at most 10,000,000, an annual rate from 0 to 1, and a term from 1 to 600 months.

A shape problem, from steps 2 and 3, answers `400 Bad Request`. A value that breaks a rule, from step 4, answers `422 Unprocessable Entity`. Both answers carry the same `Errors` list.

The complete files for this step are in the Complete files lesson after this one. Copy them from there, since the snippets above are only the parts that change.

@csharp
The method runs the checks in order, and stops after each group that finds a problem. The first group checks that each term is present and a number:

```csharp
        errors.AddRange(CheckTermsPresent(body.Value));
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
```

* `CheckTermsPresent` returns a list of messages. `AddRange` adds them to `errors`, which is the same list the earlier checks use.
* If any message is there, `Rejected(400, ...)` answers `400 Bad Request` with all of them.

The second group checks the limits, with the library's `Validation.ValidateTerms`:

```csharp
        LoanRequest loan = body.Value.Deserialize<LoanRequest>()!;
        errors.AddRange(Validation.ValidateTerms(loan.Amount, loan.AnnualRate, loan.TermMonths));
        if (errors.Count > 0)
        {
            return Rejected(422, requestId, errors);
        }
```

* The library's limit check runs only when every term is present and a number, so it never sees a missing value.
* A limit problem answers `422 Unprocessable Entity`.

The `CheckTermsPresent` method does the first group's work. It runs once for each term name:

```csharp
    private static List<string> CheckTermsPresent(JsonElement body)
    {
        var errors = new List<string>();
        foreach (string name in new[] { "Amount", "AnnualRate", "TermMonths" })
        {
            if (!body.TryGetProperty(name, out var value))
            {
                errors.Add($"{name} is required.");
            }
            else if (value.ValueKind != JsonValueKind.Number)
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

* `TryGetProperty` returns `false` when the term is missing, and then the message says it's required.
* `ValueKind` checks that the value is a JSON number. A term that holds text fails this test.
* `TryGetInt32` checks that `TermMonths` is a whole number. A value like `12.5` fails it.

Restart the server with `dotnet run` from `ReferenceServer`.

@python
The new function `check_terms_present` does the first group's work. It runs the checks for each term name, and returns a list of messages:

```python
def check_terms_present(body: dict) -> list:
    """Checks that each loan term is present and a number. A missing term, or one of the wrong type, adds its message."""
    errors = []
    for name in ("Amount", "AnnualRate", "TermMonths"):
        if name not in body:
            errors.append(f"{name} is required.")
        elif isinstance(body[name], bool) or not isinstance(body[name], (int, float)):
            errors.append(f"{name} must be a number.")
        elif name == "TermMonths" and not isinstance(body[name], int):
            errors.append("TermMonths must be a whole number.")
    return errors
```

* `name not in body` finds a missing term, and the message says it's required.
* `isinstance(body[name], bool)` rejects `true` and `false`, which Python would otherwise count as numbers. The second part checks for any other non-number.
* `TermMonths` also has to be a whole number, which `isinstance(..., int)` checks.

The route calls the checks in order. A problem in the first group answers `400`:

```python
    errors = check_terms_present(body)
    if errors:
        return rejected(400, request_id, errors)
```

* `if errors:` is true when the list holds any message, and then the route answers `400 Bad Request`.

The second group checks the limits with the library's `validate_terms`:

```python
    errors = validate_terms(body["Amount"], body["AnnualRate"], body["TermMonths"])
    if errors:
        return rejected(422, request_id, errors)
```

* The limit check runs only after the first group passes, so every term is present and a number by then.
* A limit problem answers `422 Unprocessable Entity`.

Restart the server with `python -m ch01_reference_server.app`.

@javascript
The new function `checkTermsPresent` does the first group's work. It runs the checks for each term name, and returns a list of messages:

```javascript
// Checks that each loan term is present and a number. A missing term, or one of the wrong type, adds its message.
function checkTermsPresent(body) {
  const errors = [];
  for (const name of ["Amount", "AnnualRate", "TermMonths"]) {
    const value = body[name];
    if (!(name in body)) errors.push(`${name} is required.`);
    else if (typeof value !== "number") errors.push(`${name} must be a number.`);
    else if (name === "TermMonths" && !Number.isInteger(value)) errors.push("TermMonths must be a whole number.");
  }
  return errors;
}
```

* `name in body` finds a missing term, and the message says it's required.
* `typeof value !== "number"` catches text and other non-number values.
* `Number.isInteger` checks that `TermMonths` is a whole number.

The route calls the checks in order. A problem in the first group answers `400`:

```javascript
  let errors = checkTermsPresent(body);
  if (errors.length > 0) return rejected(res, 400, requestId, errors);
```

* `errors.length > 0` is true when the list holds any message, and then the route answers `400 Bad Request`.

The second group checks the limits with the library's `validateTerms`:

```javascript
  errors = validateTerms(body.Amount, body.AnnualRate, body.TermMonths);
  if (errors.length > 0) return rejected(res, 422, requestId, errors);
```

* The limit check runs only after the first group passes, so every term is present and a number by then.
* A limit problem answers `422 Unprocessable Entity`.

Restart the server with `node server.js`.

@all
## Try it

The checks now fall into two groups. A term that's missing, or isn't a whole number or a number at all, is a shape problem, so the answer is `400`. A value that breaks a rule is a rule problem, so the answer is `422`, the same split you saw in Chapter 5.

Start the server with the command from your language's tab above, and wait for its listening message.

Send a negative amount:

```pwsh
curl.exe -i -X POST http://localhost:5000/calculate-payment -H "Content-Type: application/json" -d '{"RequestId":"123ABC","Amount":-5,"AnnualRate":0.06,"TermMonths":12}'
```

The answer is `422 Unprocessable Entity`. The amount is a number, but it breaks a rule, so the `Errors` list says what is wrong:

```json
{"RequestId":"123ABC","Success":false,"Errors":["Amount must be greater than 0."]}
```

Leave out the annual rate:

```pwsh
curl.exe -i -X POST http://localhost:5000/calculate-payment -H "Content-Type: application/json" -d '{"RequestId":"123ABC","Amount":10000,"TermMonths":12}'
```

The answer is `400 Bad Request`, because a missing term is a shape problem, and the list says `AnnualRate is required.`

Send a term that isn't a whole number of months:

```pwsh
curl.exe -i -X POST http://localhost:5000/calculate-payment -H "Content-Type: application/json" -d '{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":12.5}'
```

The answer is `400 Bad Request`, and the list names `TermMonths must be a whole number.`

## Check it automatically

The check sends one request with a negative amount and one with a missing term. It passes when the negative amount answers `422 Unprocessable Entity`, the missing term answers `400 Bad Request`, and both name the problem in `Errors`. Keep the server running in one terminal, and run the check from a second terminal.

@csharp
Replace the contents of `ReferenceServer.Tests\CalculatorTests.cs` with these two tests. Each one sends a request and checks the status and the message:

```csharp
    public async Task A_negative_amount_answers_422_with_the_problem()
    {
        var content = new StringContent("""{"RequestId":"123ABC","Amount":-5,"AnnualRate":0.06,"TermMonths":12}""", Encoding.UTF8, "application/json");
        var response = await Client.PostAsync("/calculate-payment", content);
        Assert.That((int)response.StatusCode, Is.EqualTo(422));
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var errors = document.RootElement.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()).ToList();
        Assert.That(errors, Does.Contain("Amount must be greater than 0."));
    }
```

* The negative amount breaks a rule, so the test expects `422`.
* `Does.Contain` checks that the message is in the `Errors` list.

```csharp
    public async Task A_missing_term_answers_400_with_the_problem()
    {
        var content = new StringContent("""{"RequestId":"123ABC","Amount":10000,"TermMonths":12}""", Encoding.UTF8, "application/json");
        var response = await Client.PostAsync("/calculate-payment", content);
        Assert.That((int)response.StatusCode, Is.EqualTo(400));
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var errors = document.RootElement.GetProperty("Errors").EnumerateArray().Select(e => e.GetString()).ToList();
        Assert.That(errors, Does.Contain("AnnualRate is required."));
    }
```

* The missing rate is a shape problem, so the test expects `400`.

Start the server with `dotnet run` in the `ReferenceServer` folder, and keep it running. From the solution folder, in a second PowerShell 7 window, run:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 2`.

@python
Replace the contents of `tests\test.py` with these checks, or create the file in your project's `tests` folder. The `post` helper sends the request and returns the status and the answer, even when the status is an error:

```python
def post(body: dict):
    data = json.dumps(body).encode("utf-8")
    request = urllib.request.Request(f"{BASE}/calculate-payment", data=data, headers={"Content-Type": "application/json"}, method="POST")
    try:
        with urllib.request.urlopen(request, timeout=5) as response:
            return response.status, json.loads(response.read().decode("utf-8"))
    except urllib.error.HTTPError as error:
        return error.code, json.loads(error.read().decode("utf-8"))
```

* `urllib.error.HTTPError` is how `urllib` reports a `4xx` answer. The helper catches it, so the test can read the status and the body the same way it does for a success.

Then the two tests:

```python
def test_a_negative_amount_answers_422_with_the_problem():
    status, answer = post({"RequestId": "123ABC", "Amount": -5, "AnnualRate": 0.06, "TermMonths": 12})
    assert status == 422
    assert "Amount must be greater than 0." in answer["Errors"]
```

```python
def test_a_missing_term_answers_400_with_the_problem():
    status, answer = post({"RequestId": "123ABC", "Amount": 10000, "TermMonths": 12})
    assert status == 400
    assert "AnnualRate is required." in answer["Errors"]
```

With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `2 passed`.

@javascript
Replace the contents of `tests\test.js` with these checks, or create the file in your project's `tests` folder. The `post` helper sends the request and returns the status and the answer:

```javascript
async function post(body) {
  const response = await fetch(`${BASE}/calculate-payment`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body),
  });
  return { status: response.status, answer: await response.json() };
}
```

* `fetch` reads the status even when it's an error, so unlike Python, this helper doesn't need a special case.

Then the two tests:

```javascript
test("a negative amount answers 422 with the problem", async () => {
  const { status, answer } = await post({ RequestId: "123ABC", Amount: -5, AnnualRate: 0.06, TermMonths: 12 });
  assert.equal(status, 422);
  assert.ok(answer.Errors.includes("Amount must be greater than 0."));
});
```

```javascript
test("a missing term answers 400 with the problem", async () => {
  const { status, answer } = await post({ RequestId: "123ABC", Amount: 10000, TermMonths: 12 });
  assert.equal(status, 400);
  assert.ok(answer.Errors.includes("AnnualRate is required."));
});
```

With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 2`.

~~~

