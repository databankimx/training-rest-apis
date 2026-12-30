# Create Your Project

~~~paths
@all
You'll build the server in a project of your own, outside the course folder. The course folder holds the finished samples and the shared library. Your project is where you type the code, and it stays yours. Keep it outside the course folder, for example in `C:\Projects`, so the course's files never change while you work.

Each step in this chapter names the files relative to your project folder. Name the project as shown below so the paths match.

@csharp
In Visual Studio, choose **File > New > Project**. Search for **ASP.NET Core Empty**, choose the C# template, and click **Next**.

On the first page, name the project **ReferenceServer**, and name the solution **ReferenceServer** too. Put both in `C:\Projects`, and click **Next**.

The **Additional information** page has these choices. Set **Framework** to **.NET 10.0 (Long Term Support)**, because the library targets .NET 10. Leave every other option at its default:

* **Configure for HTTPS** stays checked.
* **Enable container support** stays unchecked.
* **Do not use top-level statements** stays unchecked, so `Program.cs` uses the short form the lessons that follow expect.
* **Use the .dev.localhost TLD in the application URL** stays unchecked.
* **Enlist in Aspire orchestration** stays unchecked.

Click **Create**.

Visual Studio creates a solution folder with the solution file and a project folder, `ReferenceServer`, that holds `Program.cs` and the project file. The template's `Program.cs` is a short sample app. The lessons that follow replace it, so leave it as it is for now.

Build the solution with **Build > Build Solution**, or press Ctrl+Shift+B. The Output window should say `Build succeeded`.

Next, delete `ReferenceServer\Properties\launchSettings.json`. Visual Studio and `dotnet run` read that file, and its launch profile sets the address the server listens on. It overrides the address `Program.cs` sets, so the server would listen on a port other than 5000 and every later lesson would fail. With the file gone, `Program.cs` sets the address. Leave the other template files alone.

@python
Python needs its own environment and two packages. Open PowerShell 7 and run these commands, which create the project folder, a virtual environment, and the package folder:

```pwsh
mkdir C:\Projects\loan-server
cd C:\Projects\loan-server
python -m venv .venv
.venv\Scripts\Activate.ps1
python -m pip install fastapi uvicorn
mkdir ch01_reference_server
New-Item ch01_reference_server\__init__.py
code .
```

The virtual environment keeps this project's packages apart from the course's and from any other project's. `code .` opens the folder in VS Code. The `__init__.py` file starts out empty, and the lesson "The Start-Up Code" adds one comment to it. It tells Python that `ch01_reference_server` is a package, so `python -m ch01_reference_server.app` can find the module.

Check the setup from the project folder. Expect `ready`:

```pwsh
python -c "import fastapi, uvicorn; print('ready')"
```

@javascript
JavaScript needs Express, which handles the HTTP details. It also needs one setting. Node reads `import` lines only in ES module mode, and the setting turns that mode on for this project. Open PowerShell 7 and run these commands:

```pwsh
mkdir C:\Projects\loan-server
cd C:\Projects\loan-server
npm init -y
npm install express
npm pkg set type=module
code .
```

`npm pkg set type=module` writes `"type": "module"` into `package.json`. Without it, the `import` lines in the later steps fail. `code .` opens the folder in VS Code.

Check the setup from the project folder. Expect `ready`:

```pwsh
node --input-type=module -e "import('express').then(() => console.log('ready'))"
```

@all
## Summary

You now have an empty project, with the packages the server needs and nothing else. The next lesson, Copy the Shared Library, adds the loan calculator's code to it.
~~~
