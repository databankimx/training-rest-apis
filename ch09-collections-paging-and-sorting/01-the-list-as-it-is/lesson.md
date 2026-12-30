# The List as It Is

~~~paths
@all
A collection is a list of things the server holds. The quotes you've created are a collection, and so is the list route, `GET /loan-quotes`. Chapter 7 built that route, and it answers with every quote the store holds, all in one answer.

That's the right design with three quotes. It stops being right with thousands. The answer grows with every quote, the server builds all of it on every request, and a caller who only wants the first screen of results waits for the whole list.

This lesson doesn't change the route. It shows what the route does now, so the lessons that follow have a baseline to improve.

The server now starts with 25 quotes, loaded from `seed-quotes.json` in the server's folder. Every lesson in this chapter starts from the same data, so the counts and sorted lists in the Try it sections match yours.

The complete files for this lesson are in the Complete files lesson after this one.

@csharp
The program reads `seed-quotes.json` from the folder it runs in, so the file has to be copied next to the program. Add this to `ReferenceServer.csproj`, inside the `<Project>` element:

```xml
<ItemGroup>
  <None Update="seed-quotes.json">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </None>
</ItemGroup>
```

@python
The Python server reads `seed-quotes.json` from its own folder, so nothing else is needed for this part.

@javascript
The JavaScript server reads `seed-quotes.json` from its own folder, so nothing else is needed for this part.

@all
## Try it

Start the server, and count the quotes it holds. The answer is `25`, the quotes in the seed file:

```pwsh
(curl.exe -s http://localhost:5000/loan-quotes | ConvertFrom-Json).Quotes.Count
```

Now create 25 more quotes with a short loop:

```pwsh
1..25 | ForEach-Object { curl.exe -s -X POST http://localhost:5000/loan-quotes -H "Content-Type: application/json" -d '{"Amount":10000,"AnnualRate":0.06,"TermMonths":12}' | Out-Null }
```

Count the list again. The answer is `50`, and all of them came back in one response. The size of that response is the number of characters it contains:

```pwsh
(curl.exe -s http://localhost:5000/loan-quotes).Length
```

Run the list again after you create more quotes. The number grows with every quote.

## Check it automatically

The check file has three tests.

* The first checks that the list answers `200 OK` with a `Quotes` array.
* The second checks that a quote the check creates appears in the list.
* The third creates 25 quotes and checks that the list holds all of them in one answer.

The checks don't depend on the quotes the server starts with, so you don't need to restart the server between runs.

@csharp
Run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 3`.

@python
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `3 passed`.

@javascript
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 3`.

~~~

---
