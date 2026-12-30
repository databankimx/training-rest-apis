# Filtering by a Field

~~~paths
@all
The list shows the accepted quotes among the rest, but it still returns all of them. A caller that wants only the accepted quotes should be able to ask for them and get only those back.

A filter is a query value that keeps only the quotes that match. This lesson adds two. `Status` keeps the quotes whose status is `Open` or `Accepted`. `TermMonths` keeps the quotes whose term is exactly the number given. A caller can send both, and a quote has to match both to appear.

The server checks every query name against the names the list takes. A name it doesn't know, such as `Color`, answers `400 Bad Request` and names the problem. A typo can't quietly return every quote, because the server refuses it.

A value the server can't use also answers `400 Bad Request`. `Status` must be `Open` or `Accepted`, with the capital letter, and `TermMonths` must be a whole number.

Filters run before sorting and paging. So `TotalCount` counts only the quotes that match, and each page holds only matching quotes. The next lesson, Range Filters, covers filters that keep a span of amounts. The lesson after that, Combining Filters, shows how filters work together with sorting and paging.

The complete files for this lesson are in the Complete files lesson after this one.

@all
## Try it

Start the server from the runner for this lesson. If a server was already running from an earlier lesson, stop it first, so the server that answers is running this lesson's code.

Count the accepted quotes. The answer is `5`:

```pwsh
(curl.exe -s "http://localhost:5000/loan-quotes?Status=Accepted&pageSize=100" | ConvertFrom-Json).Quotes.Count
```

Count the open quotes. The answer is `20`:

```pwsh
(curl.exe -s "http://localhost:5000/loan-quotes?Status=Open&pageSize=100" | ConvertFrom-Json).Quotes.Count
```

Filter by term. The seed file has 2 quotes with a 12-month term, so the answer is `2`:

```pwsh
(curl.exe -s "http://localhost:5000/loan-quotes?TermMonths=12&pageSize=100" | ConvertFrom-Json).Quotes.Count
```

Send a name the list doesn't take:

```pwsh
curl.exe -i "http://localhost:5000/loan-quotes?Color=red"
```

The first line is `HTTP/1.1 400 Bad Request`, and the `Errors` list says `Color is not a query name the list takes.`

## Check it automatically

The check file has ten tests. Six are new.

* The fifth checks that `Status=Accepted` keeps only accepted quotes.
* The sixth checks that `Status=Open` keeps only open quotes.
* The seventh checks that `TermMonths` keeps the quotes with that term.
* The eighth checks that an unknown query name answers `400 Bad Request`.
* The ninth checks that an unknown status answers `400 Bad Request`.
* The tenth checks that a term that isn't a number answers `400 Bad Request`.

The other four are the checks from The List with Accepted Quotes. The checks add quotes when they need them, so they don't depend on how many quotes the server starts with.

@csharp
Run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 10`.

@python
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `10 passed`.

@javascript
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 10`.

~~~

---
