# ASP.NET Core Minimal API Console Harness

The Minimal API host from Chapter 15 answers the same contract as the MVC host. This harness is the same C# console project as the MVC one, and it checks the Minimal API host from outside.

The complete files for this step are in the Complete files lesson after this one.

## Start the host

Start the Minimal API host from its Chapter 15 project in one terminal:

```pwsh
dotnet run
```

## Run the harness

In a second terminal, from the folder that holds `Harness.csproj`:

```pwsh
dotnet run
```

You should see a PASS or a FAIL for each of the twelve checks.

## Why the harness doesn't change

The harness knows nothing about how the host is built. It sends HTTP requests and reads the answers, so the MVC and Minimal API hosts pass the same checks. That is what the contract is for. A difference the harness finds is a difference in the host, not in the harness.

## Read the exit code

`return failed == 0 ? 0 : 1;` sets the exit code, the same as in the MVC harness.
