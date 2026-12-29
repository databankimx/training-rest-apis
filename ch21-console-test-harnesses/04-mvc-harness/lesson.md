# MVC Console Harness

The ASP.NET Core MVC host answers the same contract as the others. This harness is a C# console project, so it checks the host the same way a caller would, over HTTP.

The complete files for this step are in the Complete files lesson after this one.

## Start the host

Start the MVC host from its own project, the one from Deploying the ASP.NET Core MVC Host, with `dotnet run` in one pwsh window. Leave it running.

## Run the harness

In a second pwsh window, from the harness project folder:

```pwsh
dotnet run
```

You should see a PASS or a FAIL for each of the twelve checks, and a total at the end.

## The shape of a check

```csharp
async Task<string?> CheckCreateRejectsRule() => ExpectStatus((await Send(HttpMethod.Post, "/loan-quotes", "{\"RequestId\":\"harness-create\",\"Amount\":-1,\"AnnualRate\":0.06,\"TermMonths\":12}")).Status, 400);
```

* A check sends a request and returns `null` when the answer is what the contract gives. Otherwise it returns the reason.
* `ExpectStatus` builds the message for a status code, so each check reads in one line.

## The list of checks

The list pairs each name with its check. The loop runs every check and keeps going after a failure. The last line is the exit code: 0 when every check passes, and 1 when one fails.

## Connection errors

When the host isn't running, the request throws an `HttpRequestException`. The harness catches it and prints "could not reach the host" for that check.
