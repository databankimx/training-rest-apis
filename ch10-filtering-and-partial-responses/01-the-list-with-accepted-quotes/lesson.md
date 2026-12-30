# The List with Accepted Quotes

~~~paths
@all
The list from the last chapter lets a caller sort and page through every quote in the store. It doesn't let the caller ask for only the quotes it cares about. A caller who wants the accepted quotes has to read every row and keep the ones whose `Status` is `Accepted`.

This chapter starts the store with some accepted quotes, so there's something to filter. The seed file in this chapter marks every fifth quote as accepted, which makes five of the 25. The quotes you create in these lessons stay open until you accept them.

The list already shows each quote's `Status`, so a caller can tell the accepted quotes apart. An accepted quote can't be accepted again. A second accept answers `409 Conflict`, as it did in the chapter on storing resources, and the quote keeps its status.

The complete files for this lesson are in the Complete files lesson after this one.

@all
## Try it

Start the server from the runner for this lesson. If a server was already running from an earlier lesson, stop it first, so the server that answers is running this lesson's code.

Count the accepted quotes in the list. The list holds 25 quotes, so one page of 100 holds all of them:

```pwsh
(curl.exe -s "http://localhost:5000/loan-quotes?pageSize=100" | ConvertFrom-Json).Quotes | Where-Object { $_.Status -eq "Accepted" } | Measure-Object | Select-Object -ExpandProperty Count
```

The answer is `5`. Next, accept one of the open quotes. This command finds the first open quote and accepts it:

```pwsh
$open = ((curl.exe -s "http://localhost:5000/loan-quotes?pageSize=100" | ConvertFrom-Json).Quotes | Where-Object { $_.Status -eq "Open" } | Select-Object -First 1).Id
curl.exe -i -X POST "http://localhost:5000/loan-quotes/$open/acceptance"
```

The first line is `HTTP/1.1 200 OK`, and the body shows the quote with `Status` set to `Accepted`. Send the same accept again:

```pwsh
curl.exe -i -X POST "http://localhost:5000/loan-quotes/$open/acceptance"
```

The first line is `HTTP/1.1 409 Conflict`.

## Check it automatically

The check file has four tests.

* The first checks that the list answers `200 OK` with a `Quotes` array.
* The second checks that the list holds at least five accepted quotes.
* The third checks that accepting a quote changes its `Status` to `Accepted` in the list.
* The fourth checks that a second accept of the same quote answers `409 Conflict`.

The checks add quotes when they need them, and they read the whole list through `Next`, so they don't depend on how many quotes the server starts with.

@csharp
Run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 4`.

@python
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `4 passed`.

@javascript
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 4`.

~~~

---
