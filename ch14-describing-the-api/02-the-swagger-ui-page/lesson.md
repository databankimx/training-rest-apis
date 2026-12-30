# The Swagger UI Page

~~~paths
@all
A description is useful to a machine, but a person usually wants to click through it. Swagger UI is a page that reads the description and shows each route, its parameters, and its answers. A caller can try a request from the page without writing any code.

The page is served at `/docs`. It loads the description from `/openapi.json`, so the page always shows what the description says, and nothing else.

@python
FastAPI serves a Swagger UI page at `/docs` by default. A trailing slash is a different address, so this lesson adds an answer for `/docs/` and `/docs/index.html` that uses the same page:

```python
@app.get("/docs/", include_in_schema=False)
@app.get("/docs/index.html", include_in_schema=False)
def docs_with_slash():
    return get_swagger_ui_html(openapi_url="/openapi.json", title="Loan Calculator")
```

* `include_in_schema=False` keeps the docs addresses out of the description.
* `get_swagger_ui_html` builds the page. It points the page at the description, so the page and the description always match.

@javascript
The `swagger-ui-express` package serves the page. The server registers the addresses a browser might use before it registers the package's own middleware, because the package's default page points at a sample API:

```javascript
app.get(["/docs", "/docs/", "/docs/index.html"], swaggerUi.setup(openapiDocument));
app.use("/docs", swaggerUi.serve, swaggerUi.setup(openapiDocument));
```

* `swaggerUi.setup(openapiDocument)` gives the page the same description the server sends at `/openapi.json`.
* The order matters. Express uses the first route that matches, so the addresses come first.

@csharp
Swashbuckle includes a Swagger UI page. One call in `Program.cs` serves it, and it reads the description the server already publishes at `/openapi.json`:

```csharp
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi.json", "Loan Calculator");
    options.RoutePrefix = "docs";
});
```

* `SwaggerEndpoint` points the page at the description, so the page and the description always match.
* `RoutePrefix` sets the address of the page. The address `/docs` redirects to `/docs/`, and the page is served there.

~~~

~~~paths
@all
## Try it

Start the server from the runner for this lesson. Open the page in a browser at `http://localhost:5000/docs`. The page lists the read route under the title of the API, and its "Try it out" button sends a real request.

Ask for the page with curl to see the HTML itself:

```pwsh
curl.exe -s http://localhost:5000/docs
```

## Check it automatically

The check file has seventy-eight tests. Two are new. They check that `/docs` answers with a page that mentions Swagger, and that `/docs/` answers too.

@python
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `78 passed`.

@javascript
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 78`.

@csharp
With the server running, run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that says `Passed!` with `Passed: 78`.

~~~
