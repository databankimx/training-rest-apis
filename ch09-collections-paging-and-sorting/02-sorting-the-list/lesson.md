# Sorting the List

~~~paths
@all
The list from the last lesson comes back in the order the quotes were stored. That order means nothing to a caller. A caller who wants the largest loans first has to read every quote and sort them itself.

This lesson adds a `sort` query parameter. `sort=Amount` orders the list from smallest to largest, and `sort=-Amount` orders it from largest to smallest. The fields you can sort by are `Id`, `Amount`, `AnnualRate`, `TermMonths`, and `MonthlyPayment`. When there's no `sort`, the list is ordered by `Id`.

Ties need a rule. Two quotes with the same amount could swap places from one request to the next, and a caller who pages through the list would see some quotes twice or miss them. The server breaks every tie by `Id`, so the order is the same every time. The next lesson, Offset Paging, depends on that. A page only means something when the order holds from one request to the next.

The server checks the sort name. A name it doesn't know gets a `400 Bad Request`, and the message lists the names it accepts.

The complete files for this lesson are in the Complete files lesson after this one.

@all
## Try it

Sort the list with the largest amount first, and show the first three. These quotes come from `seed-quotes.json`:

```pwsh
(curl.exe -s "http://localhost:5000/loan-quotes?sort=-Amount" | ConvertFrom-Json).Quotes | Select-Object -First 3 Amount
```

The three rows are `300000`, `250000`, and `225000`, in that order.

Next, send a sort name the server doesn't know:

```pwsh
curl.exe -i "http://localhost:5000/loan-quotes?sort=Nope"
```

The first line is `HTTP/1.1 400 Bad Request`, and the `Errors` list says `sort must be Id, Amount, AnnualRate, TermMonths, or MonthlyPayment, with an optional leading -.`

## Check it automatically

The check file keeps the three tests from the lesson The List as It Is, and it adds four.

* The first checks that `sort=Amount` puts the smallest amount first.
* The second checks that `sort=-Amount` puts the largest amount first.
* The third creates two quotes with the same amount and checks that they appear in `Id` order.
* The fourth checks that an unknown sort name answers `400 Bad Request`, with the message in the `Errors` list.

@csharp
Run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 7`.

@python
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `7 passed`.

@javascript
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 7`.

~~~

---
