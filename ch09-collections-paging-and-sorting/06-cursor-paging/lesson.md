# Cursor Paging

~~~paths
@all
Offset paging has a weakness. Suppose a caller reads page 1, and a new quote is created before it asks for page 2. Every quote shifts down one place, so the first quote on page 2 is one the caller has already read. Depending on when quotes are created or deleted, a caller can see some quotes twice and miss others.

Cursor paging avoids that. The caller sends `after` with the Id of the last quote it saw, and the server answers with the quotes that come after that Id. The position is tied to a quote, not to a count, so a quote created earlier in the list doesn't move the quotes the caller still needs.

The cursor works in Id order. It can't work with another sort, because the position would need the sort value as well as the Id. So `after` with a `sort` other than `Id` answers `400 Bad Request`. `after` also can't be combined with `page`, because the cursor takes the place of the page number. A caller moves through the list by following the `Next` address the server sends back.

A cursor answer keeps `TotalCount`, so the caller still knows how big the list is. `Page` is `null`, because a cursor has no page number to report.

Cursor paging has costs. A caller can't jump to page 5 without first reading pages 1 to 4, and the answer doesn't say which page it is. A caller that needs page numbers or a last page should keep offset paging. A caller that walks a large, changing collection from start to end is better served by a cursor.

The complete files for this lesson are in the Complete files lesson after this one.

@all
## Try it

Start the server from the runner for this lesson. If a server was already running from an earlier lesson, stop it first, so the server that answers is running this lesson's code. The server starts with the 25 quotes from the seed file.

Set a cursor that comes before every Id, so the first page starts at the beginning of the list:

```pwsh
$cursor = "00000000-0000-0000-0000-000000000000"
```

Ask for the first page of five, and check that the answer has no page number:

```pwsh
$first = curl.exe -s "http://localhost:5000/loan-quotes?after=$cursor&pageSize=5" | ConvertFrom-Json
$first.Quotes.Count
$first.Page -eq $null
```

The first line is `5`, and the second is `True`. The `Next` address has `after=` followed by the Id of the fifth quote, and ends with `&pageSize=5`:

```pwsh
$first.Next
```

Now walk the whole list by following `Next`, and count the quotes:

```pwsh
$page = curl.exe -s "http://localhost:5000/loan-quotes?after=$cursor&pageSize=10" | ConvertFrom-Json
$count = $page.Quotes.Count
while ($page.Next) {
    $page = curl.exe -s "http://localhost:5000$($page.Next)" | ConvertFrom-Json
    $count += $page.Quotes.Count
}
$count
```

The answer is `25`, the number of quotes the server starts with. Last, send a cursor together with a page number, which the server doesn't accept:

```pwsh
curl.exe -i "http://localhost:5000/loan-quotes?after=$cursor&page=2"
```

The first line is `HTTP/1.1 400 Bad Request`, and the `Errors` list says `after can't be used with page. Send only the Next address to move through the list.`

## Check it automatically

The check file has twenty-three tests. Six are new.

* The eighteenth checks that a cursor returns quotes after the given Id, in Id order, with no page number.
* The nineteenth checks that the `Next` address continues from the cursor without repeats.
* The twentieth checks that walking with `Next` visits every quote exactly once.
* The twenty-first checks that `after` with `page` answers `400 Bad Request`.
* The twenty-second checks that `after` with a `sort` answers `400 Bad Request`.
* The twenty-third checks that a blank `after` answers `400 Bad Request`.

The other seventeen are the checks from The Link to the Next Page. The checks add quotes when they need more of them, so they don't depend on how many quotes the server starts with.

@csharp
Run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 23`.

@python
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `23 passed`.

@javascript
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 23`.

~~~

---
