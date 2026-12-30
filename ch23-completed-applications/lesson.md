# Completed Applications

Chapters 15 to 22 built one loan calculator a step at a time. Each step has a sample that runs in the lesson runner, and that is the right place to learn each idea.

This chapter gathers the finished version for each platform into one project. You open the project in Visual Studio or VS Code, build it, run it, and run its tests, the same way you would open any application you did not write yourself.

The projects are in the `projects` folder at the root of the course, not inside this chapter:

* `projects\express`: the Express host from Chapter 16, with the page from Chapter 22 and a test suite.
* `projects\fastapi`: the FastAPI host.
* `projects\flask`: the Flask host.
* `projects\mvc`: the ASP.NET Core MVC host.
* `projects\minimal`: the ASP.NET Core Minimal API host.

Each project holds the same parts:

* The host, which serves the API at `/loan-quotes`, the description at `/openapi.json`, and the Swagger page at `/docs`.
* The page in `static`, which the host serves at `/`. Its script calls the API with relative addresses, so the page needs no CORS rules.
* A `harness` that checks the host against the contract and prints a PASS or a FAIL for each check. You met this in Chapter 21.
* A `tests` folder with automatic checks. You met these in Chapters 16 to 20.
* The loan calculations, in a `loancalculator` folder for Python and JavaScript, or a `LoanCalculator` folder for C#.

Each platform step has the same order. You open the project, start the host, run the tests and the harness, and then read what changed from the lessons. The runner does not run these projects, so each step tells you what to type or click.

Each project listens on port 5000 unless you set `PORT`, and each step names the address the host uses. Open the page at [http://localhost:5000](http://localhost:5000). The tests and the harness call `127.0.0.1` on port 5000. Start the host in one terminal, and run the tests or the harness in a second terminal while the host is still running. The tests and the harness are clients, so they fail when the host is not running.

Each project is a complete application, so there are no complete-file sub-lessons in this chapter.
