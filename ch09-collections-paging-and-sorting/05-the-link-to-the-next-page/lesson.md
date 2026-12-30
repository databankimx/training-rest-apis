# The Link to the Next Page

~~~paths
@all
A caller paging through the list needs two answers: which page to ask for next, and when to stop. So far the caller works both out from `TotalCount`, the page number, and the page size. Every caller repeats that arithmetic, and every caller can get it wrong.

The list now answers with a `Next` field. It holds the address of the next page, relative to the server, such as `/loan-quotes?page=2&pageSize=10`. The caller sends a request to that address and doesn't build the query string itself.

The address keeps the sort and the page size. If the caller sorted by `Amount`, `Next` includes `sort=Amount`, so the next page continues the same order. The caller doesn't have to remember to repeat the sort.

On the last page, `Next` is `null`. A caller stops when it sees `null`, and it doesn't need to compare page numbers with `TotalCount` to know that it has reached the end.

The complete files for this lesson are in the Complete files lesson after this one.

@all
## Try it

Start the server from the runner for this lesson. If a server was already running from an earlier lesson, stop it first, so the server that answers is running this lesson's code. The server starts with the 25 quotes from the seed file. Ask for the first page of ten, and read its `Next` field:

```pwsh
(curl.exe -s "http://localhost:5000/loan-quotes?pageSize=10" | ConvertFrom-Json).Next
```

The answer is `/loan-quotes?page=2&pageSize=10`. Save that address and send a request to it. The page that comes back is page 2:

```pwsh
$next = (curl.exe -s "http://localhost:5000/loan-quotes?pageSize=10" | ConvertFrom-Json).Next
curl.exe -s "http://localhost:5000$next" | ConvertFrom-Json | Select-Object Page
```

The answer is `2`. Now sort by the largest amount first, and read the address:

```pwsh
(curl.exe -s "http://localhost:5000/loan-quotes?sort=-Amount&pageSize=10" | ConvertFrom-Json).Next
```

The answer is `/loan-quotes?sort=-Amount&page=2&pageSize=10`, so the sort carries into the next page. Last, ask for page 3, which holds the last five quotes, and check whether `Next` is `null`:

```pwsh
(curl.exe -s "http://localhost:5000/loan-quotes?page=3&pageSize=10" | ConvertFrom-Json).Next -eq $null
```

The answer is `True`.

## Check it automatically

The check file has seventeen tests. Four are new.

* The fourteenth checks that a page with more after it has a `Next` address of the next page.
* The fifteenth checks that following `Next` reaches page 2.
* The sixteenth checks that `Next` keeps the sort.
* The seventeenth checks that the last page has a `Next` of `null`.

The other thirteen are the checks from Page Size Limits. The checks add quotes when they need more of them, so they don't depend on how many quotes the server starts with.

@csharp
Run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 17`.

@python
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `17 passed`.

@javascript
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 17`.

~~~

---
