# Create the Server Project

Every server in this chapter starts as an empty project. You'll build yours in `ch01-http-in-one-page\my-server`, so the finished version in `ch01-http-in-one-page\samples` stays as it is. When you finish a step, compare your files with the finished ones.

Run these commands from the course folder, the one that contains `ch01-http-in-one-page`. Pick your language and skip the other two.

## C#

A C# web project is a folder with a project file (`.csproj`), a `Program.cs` file, and a few settings. The `dotnet` command creates them:

```pwsh
cd ch01-http-in-one-page
mkdir my-server
cd my-server
dotnet new web -n ReferenceServer
cd ReferenceServer
dotnet add reference ..\..\..\samples\csharp\LoanCalculator\LoanCalculator.csproj
```

The last command connects your project to the shared library, `LoanCalculator`. The library holds the calculation and the validation rules, so the server doesn't repeat them. The path climbs out of `ReferenceServer`, then `my-server`, then `ch01-http-in-one-page`, and then goes down into `samples`.

The template also makes `appsettings.json`, `ReferenceServer.http`, and a `Properties` folder. You won't use them in this chapter, so leave them alone.

## Python

Python needs two packages. FastAPI defines the endpoints, and uvicorn runs them:

```pwsh
cd ch01-http-in-one-page
mkdir my-server
cd my-server
python -m pip install fastapi uvicorn
mkdir ch01_reference_server
New-Item ch01_reference_server\__init__.py
```

The `__init__.py` file is empty. It tells Python that `ch01_reference_server` is a package, so `python -m ch01_reference_server.app` can find the module. The name starts with `ch01` so this copy never clashes with the server in a later chapter.

## JavaScript

JavaScript needs Express, which handles the HTTP details. It also needs one setting. Node reads `import` lines only in ES module mode, and the setting turns that mode on for this folder:

```pwsh
cd ch01-http-in-one-page
mkdir my-server
cd my-server
npm init -y
npm install express
npm pkg set type=module
```

`npm pkg set type=module` writes `"type": "module"` into `package.json`. Without it, the `import` lines in the later steps fail.

## Check the setup

For C#, run `dotnet build` inside `ReferenceServer`, and expect `Build succeeded`. The template's `Program.cs` is valid code, so the build proves the project and the library reference are correct.

For Python, run `python -c "import fastapi, uvicorn; print('ready')"` from `my-server`, and expect `ready`.

For JavaScript, run `node --input-type=module -e "import('express').then(() => console.log('ready'))"` from `my-server`, and expect `ready`.

## Summary

You now have an empty server project, connected to the packages it needs. The next step adds the first endpoint, Ping.
