# Combining Filters

~~~paths
@all
Filters rarely come alone. A caller might want the open quotes, sorted from largest to smallest, one screen at a time. Each filter, sort, and page size is a query value, and the server applies them together.

A quote has to match every filter the caller sends. `Status=Accepted&TermMonths=12` keeps the accepted quotes whose term is 12 months, and nothing else.

The server works in a fixed order. It keeps the quotes that match the filters, then sorts them, then cuts out one page. So `TotalCount` counts the matching quotes, not the whole store, and every page holds only matches. A page is never short because a non-matching quote was cut from it.

`Next` keeps the filters, the same way it keeps the sort. A caller follows `Next` and gets the next page of the same filtered, sorted list, without sending the filters again. A cursor keeps them too, because the cursor only picks where the list continues.

The complete files for this lesson are in the Complete files lesson after this one.

@all
## Try it

Start the server from the runner for this lesson. If a server was already running from an earlier lesson, stop it first, so the server that answers is running this lesson's code.

Ask for the accepted quotes, two at a time. The total counts the matches, not the whole store, so the answer is `5`:

```pwsh
(curl.exe -s "http://localhost:5000/loan-quotes?Status=Accepted&pageSize=2" | ConvertFrom-Json).TotalCount
```

The `Next` address keeps the filter. It's `/loan-quotes?Status=Accepted&page=2&pageSize=2`:

```pwsh
(curl.exe -s "http://localhost:5000/loan-quotes?Status=Accepted&pageSize=2" | ConvertFrom-Json).Next
```

Now combine the filter with a sort. This asks for the open quotes, largest amount first, and shows the first one. Its amount is `250000`:

```pwsh
(curl.exe -s "http://localhost:5000/loan-quotes?Status=Open&sort=-Amount&pageSize=3" | ConvertFrom-Json).Quotes | Select-Object -First 1 Amount
```

## Check it automatically

The check file has twenty-two tests. Six are new.

* The seventeenth checks that `Next` keeps the filter.
* The eighteenth checks that following `Next` with a filter visits only matching quotes, each one once.
* The nineteenth checks that a page holds only matching quotes.
* The twentieth checks that a filter, a sort, and paging work together, and that `Next` keeps all of them.
* The twenty-first checks that a cursor keeps the filter.
* The twenty-second checks that every filter has to match.

The other sixteen are the checks from Range Filters. The checks add quotes when they need them, so they don't depend on how many quotes the server starts with.

@csharp
Run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 22`.

@python
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `22 passed`.

@javascript
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 22`.

~~~

---
