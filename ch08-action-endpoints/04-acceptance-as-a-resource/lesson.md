# Acceptance as a Resource

~~~paths
@all
Accepting a quote is something the customer does, and the server has to remember that it happened. That makes it a resource. The address is `POST /loan-quotes/{id}/acceptance`. It names the thing the server keeps, which is the acceptance of that quote, and the method says what to do with it: create it.

The address could have used a verb instead, as in `POST /loan-quotes/{id}/accept`. That would look like an action, and the rule from the lesson When an Action Fits says an action keeps nothing. Accepting a quote changes the quote's status and keeps that change, so the noun is the honest name. The address then reads the same way as every other resource in the chapter.

The result follows from the design. A successful accept answers `200 OK` with the quote, now with the status `Accepted`. A second accept finds the acceptance already there, and it answers `409 Conflict`. The caller can see the state of the acceptance from the quote itself, so there's no separate status endpoint to call.

The complete files for this lesson are in the Complete files lesson after this one.

@all
## Try it

Create a quote, and copy the `Id` from the answer:

```pwsh
curl.exe -i -X POST http://localhost:5000/loan-quotes -H "Content-Type: application/json" -d '{"Amount":10000,"AnnualRate":0.06,"TermMonths":12}'
```

Accept it, with the `Id` you copied in place of `{id}`:

```pwsh
curl.exe -i -X POST http://localhost:5000/loan-quotes/{id}/acceptance
```

The first line is `HTTP/1.1 200 OK`, and the body shows the status `Accepted`.

Accept it again:

```pwsh
curl.exe -i -X POST http://localhost:5000/loan-quotes/{id}/acceptance
```

The first line is `HTTP/1.1 409 Conflict`, and the `Errors` list says `This quote has already been accepted.`

## Check it automatically

The check file has three tests. Each one creates its own quote, so the checks don't depend on the seed quote.

* The first checks that an accept answers `200 OK` with the status `Accepted`.
* The second checks that a second accept answers `409 Conflict`.
* The third checks that the list of quotes shows the accepted quote with the status `Accepted`.

@csharp
Run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 3`.

@python
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `3 passed`.

@javascript
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 3`.

~~~

---
