# ASP.NET Core MVC Console Harness

The MVC host from Chapter 15 answers the same contract as the other hosts. This harness is a C# console project. It checks the host from outside, using the `HttpClient` class that comes with .NET.

The complete files for this step are in the Complete files lesson after this one.

## Start the host

Start the MVC host from its Chapter 15 project in one terminal:

```pwsh
dotnet run
```

## Run the harness

In a second terminal, from the folder that holds `Harness.csproj`:

```pwsh
dotnet run
```

You should see a PASS or a FAIL for each of the twelve checks, and a total at the end.

## The project

`Harness.csproj` is a console project. `OutputType` set to `Exe` makes it a program that runs, and `TargetFramework` sets .NET 10.

## The shape of a check

```csharp
async Task<string?> CheckCreateRejectsRule() => ExpectStatus((await Send(HttpMethod.Post, "/loan-quotes", "{...}")).Status, 422);
```

* `Send` sends one request and returns its status, text and `Location` header.
* A check returns `null` when it passes, and a message when it fails. `ExpectStatus` builds the message for a status code.
* The checks are local functions, so they can use `client` and the constants above them.

## The list of checks

```csharp
var checks = new List<(string Name, Func<Task<string?>> Run)> { ... };
```

* Each entry pairs a name with the check to run. The loop prints the name and the result.
* A `try` around each check catches `HttpRequestException`, so a stopped host shows as "could not reach the host".

## Read the exit code

`return failed == 0 ? 0 : 1;` at the end of the top-level code sets the exit code, so a pipeline can read it.
