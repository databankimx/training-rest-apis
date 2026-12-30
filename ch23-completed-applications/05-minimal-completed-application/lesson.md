# Minimal API Completed Application

This step opens the finished ASP.NET Core Minimal API host, builds it, runs it, and checks it. The host is the one from The ASP.NET Core Minimal API Host, with the page from Serve the Page and the checks from Minimal API Console Harness. You need the .NET 10 SDK.

## Open the project

You can use Visual Studio or VS Code.

* In Visual Studio, choose File, Open, Project/Solution, and open `projects\minimal\LoanCalculatorMinimal.csproj` from the course root.
* In VS Code, choose File, Open Folder, and open `projects\minimal`. Accept the prompt to add the required C# assets if it appears.

## Restore and build

From the `projects\minimal` folder, run:

```pwsh
dotnet restore
dotnet build
```

The build should finish with no errors.

## Start the host

In Visual Studio, press F5 or choose Debug, Start Without Debugging. In a terminal, run:

```pwsh
dotnet run
```

Leave the host running. Open [http://localhost:5000](http://localhost:5000) in your browser. The page shows the form and the Location link.

## Run the tests

The tests are a separate project in `tests`. With the host still running, open a second terminal in the `projects\minimal` folder:

```pwsh
dotnet test tests\LoanCalculatorMinimal.Tests.csproj
```

## Run the harness

With the host running, run the harness from the second terminal:

```pwsh
dotnet run --project harness\Harness.csproj
```

The harness prints a PASS or FAIL line for each check, and then a final count.

## What changed from the lessons

* `Program.cs` maps every route in one file, with no controllers. The `/loan-quotes` routes sit beside the page route, so you can read the whole host in one place.
* Swashbuckle reads each route's `Produces` lines to build the description, so the description lists each route with its answers.
* The host reads `PORT` and `HOST`, and listens on `127.0.0.1` and port `5000` when they are not set.
* The harness and the tests are separate projects, so the host project does not compile them.

## Stop the host

Press Shift+F5 in Visual Studio, or press Ctrl+C in the terminal that runs `dotnet run`.
