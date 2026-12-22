# Minimal API Completed Application

This step opens the finished ASP.NET Core Minimal API host, builds it, runs it, and checks it. The host is the one from Chapter 15, with the page from Chapter 17 and the harness from Chapter 16. You need the .NET 10 SDK.

## Open the project

You can use Visual Studio or VS Code.

* In Visual Studio, choose File, Open, Project/Solution, and open `projects\minimal\LoanCalculatorMinimal.csproj` in this chapter's folder.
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

Leave the host running. Open `http://localhost:5000` in your browser. The page shows the form and the Location link.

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

The harness prints twelve PASS lines and a final count.

## What changed from the lessons

* `Program.cs` maps every route in one file, with no controllers. The `/loan-quotes` routes live beside the page route, so you can read the whole host in one place.
* The routes that the harness uses, `/ping` and `/test`, are marked to stay off the description, so Swagger shows only the loan routes.
* The host reads `PORT` and `HOST`, and listens on `localhost:5000` when they are not set.
* The harness and the tests are separate projects, so the host project does not compile them.

## Stop the host

Press Shift+F5 in Visual Studio, or press Ctrl+C in the terminal that runs `dotnet run`.
