# Partial Responses

~~~paths
@all
A quote has six fields, and the list sends all six for every quote. A screen that only shows amounts still receives the rates, the term, the payment, and the status. For a page of quotes, that's data nobody reads.

`fields` names the fields a caller wants on each quote in the list. `fields=Amount,Status` answers each quote with its `Amount` and `Status`, and nothing else. The names are separated by commas, and each one is spelled exactly as the quote spells it.

`Id` is always included. A quote without its Id can't be fetched, changed, or accepted, so the server adds `Id` even when the caller leaves it out. Asking for `fields=Status` still gives each quote its `Id`.

A name the server doesn't know answers `400 Bad Request`, and the message names it, the same way an unknown query name does. A `fields` value with no names at all answers `400 Bad Request` too.

`fields` shapes the list only. The single-quote route still answers with every field. Sorting, filtering, and paging work the same whatever `fields` asks for, and `Next` keeps `fields`, as it keeps every other query value.

The complete files for this lesson are in the Complete files lesson after this one.

@all
## Try it

Start the server from the runner for this lesson. If a server was already running from an earlier lesson, stop it first, so the server that answers is running this lesson's code.

Ask for the accepted quotes with only their amounts. The first quote shows two names, `Id` and `Amount`:

```pwsh
(curl.exe -s "http://localhost:5000/loan-quotes?Status=Accepted&fields=Amount" | ConvertFrom-Json).Quotes[0].PSObject.Properties.Name
```

Now ask for the same quotes without `fields`. The first quote shows all six of its fields:

```pwsh
(curl.exe -s "http://localhost:5000/loan-quotes?Status=Accepted&pageSize=1" | ConvertFrom-Json).Quotes[0].PSObject.Properties.Name
```

A name the server doesn't know is refused. The first line is `HTTP/1.1 400 Bad Request`, and the `Errors` list says `Nickname is not a field a quote has.`:

```pwsh
curl.exe -i "http://localhost:5000/loan-quotes?fields=Nickname"
```

Last, `Next` keeps the `fields` value. It reads `/loan-quotes?fields=Amount&page=2&pageSize=2`:

```pwsh
(curl.exe -s "http://localhost:5000/loan-quotes?fields=Amount&pageSize=2" | ConvertFrom-Json).Next
```

## Check it automatically

The check file has twenty-eight tests. Six are new.

* The twenty-third checks that `fields` keeps only the named fields, plus `Id`.
* The twenty-fourth checks that `Id` appears even when the caller doesn't ask for it.
* The twenty-fifth checks that a list without `fields` shows all six fields.
* The twenty-sixth checks that `Next` keeps `fields`.
* The twenty-seventh checks that an unknown field name answers `400 Bad Request`.
* The twenty-eighth checks that an empty `fields` value answers `400 Bad Request`.

The other twenty-two are the checks from Combining Filters. The checks add quotes when they need them, so they don't depend on how many quotes the server starts with.

@csharp
Run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 28`.

@python
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `28 passed`.

@javascript
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 28`.

~~~

---
