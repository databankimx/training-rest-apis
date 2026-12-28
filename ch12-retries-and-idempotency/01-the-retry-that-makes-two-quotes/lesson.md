# The Retry That Makes Two Quotes

Nothing in the code changes in this lesson. You're going to see the problem before you fix it.

A client sends a create, and the answer is lost on the way back. The client can't tell whether the quote was made, so it sends the same request again. This lesson sends that second request yourself, so you can see what the server does with it.

~~~paths
@all
## Try it

Start the server from the runner for this lesson. Restart it if it has run checks from an earlier lesson, so the count starts at 25.

Send the create below, then send it again. The body is the same both times, and there is no `Idempotency-Key` header, which is what a client does after a timeout it can't explain:

```pwsh
curl.exe -i -X POST http://localhost:5000/loan-quotes -H "Content-Type: application/json" -d '{"Amount":10000,"AnnualRate":0.06,"TermMonths":12}'
curl.exe -i -X POST http://localhost:5000/loan-quotes -H "Content-Type: application/json" -d '{"Amount":10000,"AnnualRate":0.06,"TermMonths":12}'
```

Each send answers `HTTP/1.1 201 Created`, and each answer has a different `Id`. Count the quotes now. Two sends added two quotes, so `TotalCount` went from `25` to `27`:

```pwsh
curl.exe -s "http://localhost:5000/loan-quotes?pageSize=1"
```

The client that sent both requests can't tell from either answer whether the first one was lost. It only knows it got two successes.

## Check it automatically

The check file has forty-three tests, the same number as at the end of Caching and Conditional Requests. Nothing in this lesson adds a test, so every check should still pass.

@csharp
Run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 43`.

@python
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `43 passed`.

@javascript
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 43`.

~~~
