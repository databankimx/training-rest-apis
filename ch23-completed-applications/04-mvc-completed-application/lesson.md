# MVC Completed Application

This step opens the finished ASP.NET Core MVC host, builds it, runs it, and checks it. The host is the one from The ASP.NET Core MVC Host, with the page from Serve the Page and the checks from MVC Console Harness. You need the .NET 10 SDK.

## Open the project

You can use Visual Studio or VS Code.

* In Visual Studio, choose File, Open, Project/Solution, and open `projects\mvc\LoanCalculatorMvc.csproj` from the course root.
* In VS Code, choose File, Open Folder, and open `projects\mvc`. Accept the prompt to add the required C# assets if it appears.

## Restore and build

Visual Studio restores the packages when you open the project. In a terminal, from the `projects\mvc` folder, run:

```pwsh
dotnet restore
dotnet build
```

The build should finish with no errors. The restore downloads Swashbuckle, which builds the description.

## Start the host

In Visual Studio, press F5 or choose Debug, Start Without Debugging. In a terminal, run:

```pwsh
dotnet run
```

Leave the host running. Open [http://localhost:5000](http://localhost:5000) in your browser. The page shows the form and the Location link.

## Run the tests

The tests are a separate project in `tests`, so the host does not compile them. With the host still running, open a second terminal in the `projects\mvc` folder:

```pwsh
dotnet test tests\LoanCalculatorMvc.Tests.csproj
```

In Visual Studio, you can also open Test Explorer and run the tests from there, as long as the host is running.

## Run the harness

The harness is a console program in `harness`. With the host running, run it from the second terminal:

```pwsh
dotnet run --project harness\Harness.csproj
```

The harness prints a PASS or FAIL line for each check, and then a final count.

## What changed from the lessons

* `Program.cs` serves the page at `/`, and it serves the `static` folder at `/static`.
* The page owns the `/` address, so the controllers have no route there. The page loads from the static file instead.
* The host reads `PORT` and `HOST`, and listens on `127.0.0.1` and port `5000` when they are not set.
* The harness and the tests are separate projects, so the host project does not compile them.

## Stop the host

Press Shift+F5 in Visual Studio, or press Ctrl+C in the terminal that runs `dotnet run`.
