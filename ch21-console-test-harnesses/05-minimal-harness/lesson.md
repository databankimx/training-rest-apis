# Minimal API Console Harness

The Minimal API host answers the same contract as the others. This harness is a C# console project, and it checks the host the same way a caller would, over HTTP. It's the same program as the MVC harness, because the contract is the same.

The complete files for this step are in the Complete files lesson after this one.

## Start the host

Start the Minimal API host from its own project, the one from Deploying the Minimal API Host, with `dotnet run` in one pwsh window. Leave it running.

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

* The check sends the same body as the MVC harness, and compares the status with the contract's answer.
* The harness doesn't know which framework the host uses. Only the answers matter.

## The list of checks and the exit code

The list pairs each name with its check. The loop runs every check and keeps going after a failure. The exit code is 0 when every check passes, and 1 when one fails.

## Connection errors

When the host isn't running, the request throws an `HttpRequestException`. The harness reports "could not reach the host" for that check.
