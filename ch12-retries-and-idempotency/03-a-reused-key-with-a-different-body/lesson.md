# A Reused Key with a Different Body

~~~paths
@all
A key ties one saved answer to one request. Suppose a client sends a create with the key `demo-2` and an amount of 10000, then reuses `demo-2` for a create with an amount of 20000. The second request is a different request, so replaying the first answer would be wrong. The client would believe it created the 20000 quote, when the server would really answer with the 10000 quote.

The server refuses that case with `422 Unprocessable Entity`. The request is well formed, but it can't be carried out, because the key already belongs to another request. Nothing is created and nothing is replayed.

The server decides whether two requests are the same by comparing the amount, the rate, and the term. It doesn't compare the raw text of the body, because the same numbers can be written in different ways, such as `10000` and `10000.00`.

The original request still works after the 422. A client that sends the first body again with the same key gets the first answer back.

@csharp
The create route builds a fingerprint from the validated values, then compares it with the one saved for the key:

```csharp
string fingerprint = $"{loan.Amount:F2}|{loan.AnnualRate:F4}|{loan.TermMonths}";

if (saved.Fingerprint != fingerprint)
{
    return Rejected(422, requestId, new List<string> { "This Idempotency-Key was already used for a different request." });
}
```

* The fingerprint is saved next to the answer when the quote is created.
* `F2` writes the amount with two decimal places, so `10000` and `10000.00` match.

@python
The create route builds the same kind of fingerprint:

```python
fingerprint = f"{float(body['Amount']):.2f}|{float(body['AnnualRate']):.4f}|{int(body['TermMonths'])}"

if saved["Fingerprint"] != fingerprint:
    return rejected(422, request_id, ["This Idempotency-Key was already used for a different request."])
```

* The fingerprint is saved next to the answer when the quote is created.
* `:.2f` writes the amount with two decimal places, so `10000` and `10000.00` match.

@javascript
The create route builds the same kind of fingerprint:

```javascript
const fingerprint = [Number(body.Amount).toFixed(2), Number(body.AnnualRate).toFixed(4), Number(body.TermMonths)].join("|");

if (saved && saved.fingerprint !== fingerprint) return rejected(res, 422, requestId, ["This Idempotency-Key was already used for a different request."]);
```

* The fingerprint is saved next to the answer when the quote is created.
* `toFixed(2)` writes the amount with two decimal places, so `10000` and `10000.00` match.

~~~

~~~paths
@all
## Try it

Start the server from the runner for this lesson. If the server has run checks from earlier lessons, restart it, so the count starts at 25.

Send a create with the key `demo-2`. The answer is `HTTP/1.1 201 Created`:

```pwsh
curl.exe -i -X POST http://localhost:5000/loan-quotes -H "Content-Type: application/json" -H "Idempotency-Key: demo-2" -d '{"Amount":10000,"AnnualRate":0.06,"TermMonths":12}'
```

Now reuse the key for a different amount. The answer is `HTTP/1.1 422 Unprocessable Entity`, and the body says the key was used for a different request:

```pwsh
curl.exe -i -X POST http://localhost:5000/loan-quotes -H "Content-Type: application/json" -H "Idempotency-Key: demo-2" -d '{"Amount":20000,"AnnualRate":0.06,"TermMonths":12}'
```

Count the quotes. The 422 created nothing, so `TotalCount` is `26`:

```pwsh
curl.exe -s "http://localhost:5000/loan-quotes?pageSize=1"
```

## Check it automatically

The check file has forty-nine tests. Three are new.

* The forty-seventh checks that a reused key with a different body answers `422`.
* The forty-eighth checks that the `422` creates no quote.
* The forty-ninth checks that the original request still replays after the `422`.

The other forty-six are the checks from An Idempotency Key on Create and the chapter before it. The checks add quotes when they need them, so they don't depend on how many quotes the server starts with.

@csharp
Run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 49`.

@python
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `49 passed`.

@javascript
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 49`.

~~~
