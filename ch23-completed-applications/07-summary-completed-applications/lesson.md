# Summary: Completed Applications

## What each project holds

* The host, which serves the API at `/loan-quotes`, the description, and the Swagger page.
* The page in `static`, which the host serves at `/`.
* A harness that prints a PASS or a FAIL for each check.
* A tests folder with automatic checks.
* The loan calculations, which the host uses from its own copy.

## How you check a project

* Start the host first, and leave it running in one terminal.
* Run the tests or the harness in a second terminal.
* The tests and the harness are clients, so they fail with a connection error while the host is stopped.
* Stop the host when you finish, with Ctrl+C or Shift+F5.

## Check yourself

```quiz
Why does each C# project keep its harness and tests in their own project files?
○ The tests run inside the host process, so they must share its folder.
→ The tests call the host over HTTP. They do not run inside it.
○ The host cannot start until the harness is built.
→ The host starts on its own. The harness is a client.
○ The tests need the harness to define the routes.
→ The routes are defined in the host, not in the tests.
◉ Otherwise the host project would compile the test framework and the console code, so the host would need packages it does not use.
→ Right. Keeping them apart keeps the host small and its build simple.
```

```quiz
Which step must come first before you run the tests or the harness?
◉ Start the host, because the tests and the harness are clients that call it on localhost:5000.
→ Right. The checks send requests, so the host must be listening when they run.
○ Build the test project, because the host does not read the tests.
→ The host does not depend on the test project at all.
○ Set the BASE_URL variable, because every project needs it before it starts.
→ Only the tests and the harness read BASE_URL. The host does not need it.
○ Open the page in a browser, because the tests read the page.
→ The tests call the API. They do not read the page.
```

```quiz
Why does the page in these projects use relative addresses, such as /loan-quotes?
○ Because the browser cannot call an address that begins with a slash.
→ The browser can call those addresses. The problem is where a file opened from disk would point.
○ Because the host refuses requests with a full address.
→ The host accepts both forms. The relative form is simply easier here.
◉ Because the host serves the page, so the page and the API share one origin and need no CORS rules.
→ Right. A shared origin is the reason the call works without extra headers.
○ Because the page must be opened from a file for the tests to pass.
→ The tests do not open the page. They call the API directly.
```
