# Range Filters

~~~paths
@all
A caller often wants the quotes for a span of amounts, such as the loans between 100,000 and 200,000, rather than one exact amount. A filter for one value can't express that.

`AmountMin` keeps the quotes whose amount is at least the number given. `AmountMax` keeps the quotes whose amount is at most the number given. Both ends are included, so a quote for exactly 100,000 matches `AmountMin=100000`. A caller can send one of them or both. Together they form a band.

A band that's empty because its minimum is above its maximum is a mistake, not an empty answer. The server refuses it with `400 Bad Request`, and the message says the minimum can't be more than the maximum. A value that isn't a number also answers `400 Bad Request`, and the message names the parameter.

Range filters combine with the other filters. A quote has to match every filter the caller sends. The next lesson, Combining Filters, covers that together with sorting and paging.

The complete files for this lesson are in the Complete files lesson after this one.

@all
## Try it

Start the server from the runner for this lesson. If a server was already running from an earlier lesson, stop it first, so the server that answers is running this lesson's code.

Count the quotes between 100,000 and 200,000, both included. The seed file has 4 of them, so the answer is `4`:

```pwsh
(curl.exe -s "http://localhost:5000/loan-quotes?AmountMin=100000&AmountMax=200000&pageSize=100" | ConvertFrom-Json).Quotes.Count
```

Now set both ends to 5,000. The seed file has 1 quote for exactly 5,000, and the band includes both ends, so the answer is `1`:

```pwsh
(curl.exe -s "http://localhost:5000/loan-quotes?AmountMin=5000&AmountMax=5000&pageSize=100" | ConvertFrom-Json).Quotes.Count
```

Last, send a minimum above the maximum:

```pwsh
curl.exe -i "http://localhost:5000/loan-quotes?AmountMin=250000&AmountMax=100000"
```

The first line is `HTTP/1.1 400 Bad Request`, and the `Errors` list says `AmountMin can't be more than AmountMax.`

## Check it automatically

The check file has sixteen tests. Six are new.

* The eleventh checks that a range keeps only the quotes between its two amounts.
* The twelfth checks that a range includes both of its ends.
* The thirteenth checks that `AmountMin` alone keeps the quotes at or above it.
* The fourteenth checks that `AmountMax` alone keeps the quotes at or below it.
* The fifteenth checks that a minimum above the maximum answers `400 Bad Request`.
* The sixteenth checks that an amount that isn't a number answers `400 Bad Request`.

The other ten are the checks from Filtering by a Field. The checks add quotes when they need them, so they don't depend on how many quotes the server starts with.

@csharp
Run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 16`.

@python
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `16 passed`.

@javascript
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 16`.

~~~

---
