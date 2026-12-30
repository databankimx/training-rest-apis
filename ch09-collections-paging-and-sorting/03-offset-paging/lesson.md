# Offset Paging

~~~paths
@all
The list is sorted now, but it still comes back whole. With three quotes that's fine. With thousands, a caller who only wants the first screen waits for every quote, and the answer is large enough to slow down both ends.

Paging answers one slice of the list at a time. The caller asks for a page number and a page size, and the server skips the quotes on the earlier pages and answers with the slice that's left. Pages count from 1. When the caller doesn't send a `pageSize`, the server uses 10.

The slice is cut from the sorted list, so the sort happens first. That's why the rule from Sorting the List matters here. Every request sorts the same way, and ties keep the same order, so page 2 always starts right after page 1 ends.

Each answer now says where the caller is. `Page` is the page that came back, `PageSize` is how many quotes a page holds, and `TotalCount` is how many quotes the store holds in all, not just on this page. A caller divides `TotalCount` by `PageSize` to know how many pages there are.

A page past the end isn't an error. The answer is an empty `Quotes` list with the same `TotalCount`, and the status is still `200 OK`.

The server rejects a `page` or `pageSize` below 1 with `400 Bad Request`, and the message names the rule. This lesson doesn't set an upper limit on `pageSize`. Page Size Limits adds that limit and explains why a server needs one.

Some checks from earlier lessons changed. The check that asked for every quote in one answer is gone, because one answer no longer holds every quote. The checks that read the list now read a page, and the tie check asks for a larger page so its quotes all fit.

The complete files for this lesson are in the Complete files lesson after this one.

@all
## Try it

Start the server fresh, so it holds the 25 quotes from the seed file. First, ask for the default page:

```pwsh
(curl.exe -s "http://localhost:5000/loan-quotes" | ConvertFrom-Json).Quotes.Count
```

The answer is `10`. Now ask for page 3 with a page size of 10. It holds the last five quotes:

```pwsh
(curl.exe -s "http://localhost:5000/loan-quotes?page=3&pageSize=10" | ConvertFrom-Json).Quotes.Count
```

The answer is `5`. Show the paging fields for the same page:

```pwsh
curl.exe -s "http://localhost:5000/loan-quotes?page=3&pageSize=10" | ConvertFrom-Json | Select-Object Page, PageSize, TotalCount
```

The three values are `3`, `10`, and `25`. Next, ask for a page past the end:

```pwsh
(curl.exe -s "http://localhost:5000/loan-quotes?page=4" | ConvertFrom-Json).Quotes.Count
```

The answer is `0`, and the request still answers `200 OK`. Last, send a page number the server doesn't accept:

```pwsh
curl.exe -i "http://localhost:5000/loan-quotes?page=0"
```

The first line is `HTTP/1.1 400 Bad Request`, and the `Errors` list says `page must be a whole number of 1 or more.`

## Check it automatically

The check file has eleven tests.

* The first checks that the list answers `200 OK` with a `Quotes` array.
* The second checks that the default page holds ten quotes, with `Page` 1 and `PageSize` 10.
* The third checks that creating a quote raises `TotalCount` by one.
* The fourth checks that page 2 holds ten quotes, none of them also on page 1.
* The fifth checks that a page past the end is empty and still reports `TotalCount`.
* The sixth checks that `page=0` answers `400 Bad Request`.
* The seventh checks that `pageSize=0` answers `400 Bad Request`.
* The eighth and ninth check that `sort=Amount` and `sort=-Amount` order the quotes.
* The tenth checks that quotes with the same amount appear in `Id` order.
* The eleventh checks that an unknown sort name answers `400 Bad Request`.

The checks add quotes when they need more of them, so they don't depend on how many quotes the server starts with.

@csharp
Run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 11`.

@python
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `11 passed`.

@javascript
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 11`.

~~~

---
