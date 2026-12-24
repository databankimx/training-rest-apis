# Page Size Limits

~~~paths
@all
Offset Paging lets the caller choose the page size, and as it stands the server accepts any number of 1 or more. A caller who sends `pageSize=1000000` gets the whole list back in one answer, which is the problem paging was meant to solve.

The server now sets a ceiling of 100. A `pageSize` above 100 answers `400 Bad Request`, and the message gives the range. The default is still 10, so a caller who doesn't send a size gets a small page.

The number 100 is a choice, not a rule. It should be large enough that a caller rarely needs more than one request for a screen of results, and small enough that no single request can make the server build a huge answer. A published limit also lets callers plan. A caller who asks for too much learns the limit right away, instead of getting a slow answer and wondering why.

The server rejects an oversized page size rather than quietly answering with 100 quotes. A quiet cap hides the mistake, and the caller goes on counting the wrong number of quotes. A `400` says the request was wrong and names the rule.

The check for a page size below 1 now reads from 1 to 100, so one message names the whole range.

The complete files for this lesson are in the Complete files lesson after this one.

@all
## Try it

Start the server fresh, so it holds the 25 quotes from the seed file. Create 80 more, so the list holds more than 100:

```pwsh
1..80 | ForEach-Object { curl.exe -s -X POST http://localhost:5000/loan-quotes -H "Content-Type: application/json" -d '{"Amount":10000,"AnnualRate":0.06,"TermMonths":12}' | Out-Null }
```

Ask for a page of 100. The answer holds exactly 100 quotes:

```pwsh
(curl.exe -s "http://localhost:5000/loan-quotes?pageSize=100" | ConvertFrom-Json).Quotes.Count
```

The answer is `100`. Now ask for a page of 101:

```pwsh
curl.exe -i "http://localhost:5000/loan-quotes?pageSize=101"
```

The first line is `HTTP/1.1 400 Bad Request`, and the `Errors` list says `pageSize must be a whole number from 1 to 100.`

## Check it automatically

The check file has thirteen tests. Two are new.

* The twelfth checks that a page size of 100 answers 100 quotes.
* The thirteenth checks that a page size of 101 answers `400 Bad Request`, with the range in the `Errors` list.

The other eleven are the checks from Offset Paging. The check for a page size below 1 now expects the range message. The checks add quotes when they need more of them, so they don't depend on how many quotes the server starts with.

@csharp
Run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 13`.

@python
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `13 passed`.

@javascript
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 13`.

~~~

---
