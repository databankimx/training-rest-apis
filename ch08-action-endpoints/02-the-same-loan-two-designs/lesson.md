# The Same Loan, Two Designs

~~~paths
@all
The last lesson showed the calculation as an action. This lesson sends the same loan through the quote resource you built in Chapter 7, so you can compare the two designs side by side. Both give the same payment. They differ in what they answer, what they promise the caller, and what the server keeps.

The table sets out the differences:

| | The calculation | The quote |
| --- | --- | --- |
| Address | `POST /calculate-payment` | `POST /loan-quotes` |
| Status | `200 OK` | `201 Created` |
| Location header | None | Points to the new quote |
| What the server keeps | Nothing | The quote, with an Id and the status `Open` |
| Payment | The same | The same |

The payment is the same because both routes call the same shared function. The differences come from the design. The action answers a question and forgets it. The resource answers the same question, but it also records the answer, so the caller can come back to it later.

The complete files for this lesson are in the Complete files lesson after this one.

@all
## Try it

Send the loan to the calculation:

```pwsh
curl.exe -i -X POST http://localhost:5000/calculate-payment -H "Content-Type: application/json" -d '{"Amount":10000,"AnnualRate":0.06,"TermMonths":12}'
```

The first line is `HTTP/1.1 200 OK`, and there's no `Location` header. The body has `"MonthlyPayment": 860.66`.

Send the same loan to the quote resource:

```pwsh
curl.exe -i -X POST http://localhost:5000/loan-quotes -H "Content-Type: application/json" -d '{"Amount":10000,"AnnualRate":0.06,"TermMonths":12}'
```

The first line is `HTTP/1.1 201 Created`, and the `Location` header gives the address of the new quote. The body has the same `"MonthlyPayment": 860.66`, a new `Id`, and the status `Open`.

Now list the quotes. The list has one more quote than it had before the quote request, and the calculation didn't add to it.

## Check it automatically

The check file has three tests.

* The first checks that both designs give the same payment for the same loan.
* The second checks that the calculation answers `200 OK` with no `Location` header, and that the quote answers `201 Created` with one.
* The third checks that the calculation leaves the list of quotes unchanged, and that the quote adds one quote to it.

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
