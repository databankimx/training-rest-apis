# An Additive Change

~~~paths
@all
Not every change breaks callers. Adding a field to an answer is safe for a caller that ignores fields it doesn't know, and most well-written clients do. A safe change like that doesn't need a new version, so the server adds the field to every answer.

The new field is `TotalPaid`. It is the monthly payment times the number of months, rounded to cents. A caller can use it right away, and no existing field changes or goes away. The field is part of the quote, so `fields` can name it too.

A change that looks safe still needs checks. The new field has to be present and correct, and the old fields have to be unchanged. The checks at the end of this lesson test both.

@csharp
The quote's values are built in one place, so the new field appears on every answer and in `fields`:

```csharp
["TotalPaid"] = Math.Round(quote.MonthlyPayment * quote.TermMonths, 2),
```

* Every answer copies its fields from `QuoteValues`, so one new line adds the field everywhere.
* `Math.Round` keeps two decimal places, the same as the payment.

@python
The view adds the new field to a copy of the quote:

```python
shown["TotalPaid"] = round(float(quote["MonthlyPayment"]) * quote["TermMonths"], 2)
```

* The copy keeps the stored quote as it is, so only the answer changes.
* `round` keeps two decimal places, the same as the payment.

@javascript
The view adds the new field to a copy of the quote:

```javascript
return { ...quote, TotalPaid: Number((quote.MonthlyPayment * quote.TermMonths).toFixed(2)) };
```

* The spread copies the stored quote, so only the answer changes.
* `toFixed(2)` keeps two decimal places, the same as the payment.

~~~

~~~paths
@all
## Try it

Start the server from the runner for this lesson. Read the seed quote. Its payment is `860.66`, so its `TotalPaid` is `10327.92`, which is the payment times twelve months:

```pwsh
curl.exe -s http://localhost:5000/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7
```

Read the same quote through the version two door. The answer has the same `TotalPaid`, because every version adds it:

```pwsh
curl.exe -s http://localhost:5000/v2/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7
```

## Check it automatically

The check file has sixty-four tests. Three are new.

* The sixty-second checks that every quote has a `TotalPaid`.
* The sixty-third checks that `TotalPaid` is the payment times the number of months.
* The sixty-fourth checks that `fields` can name `TotalPaid`, and that it leaves out fields that weren't asked for.

The other sixty-one are the checks from A Version in a Header and the chapters before it. The checks add quotes when they need them, so they don't depend on how many quotes the server starts with.

One of those earlier checks lists the fields of a quote when no `fields` is asked for. It now expects seven names instead of six, because every answer gained `TotalPaid`. That is the kind of update an additive change needs: the new field is part of the answer, so the check that lists the answer's fields must know about it.

@csharp
Run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 64`.

@python
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `64 passed`.

@javascript
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 64`.

~~~
