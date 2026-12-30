# One Route in OpenAPI

~~~paths
@all
A caller who has never seen your API has two sources of truth: the description you publish, and the server's behavior. OpenAPI is the standard format that most tools read for that description. It's a document with a `paths` section, one entry for each address the API answers, and each entry lists the methods it accepts and the answers it gives.

This lesson describes one route: `GET /loan-quotes/{quote_id}`, which reads one quote. The server builds the document at `/openapi.json`. The description covers only the route you list, so the rest of the API stays out of it until a later lesson adds it.

@python
FastAPI already knows every route, because the route decorators declare them. The description is built from those routes, then trimmed to the ones in a table called `DOCS`:

```python
DOCS = {
    "/loan-quotes/{quote_id}": {
        "get": {
            "responses": {
                200: {"description": "The quote.", "content": {"application/json": {"schema": QUOTE_SCHEMA}}},
                404: {"description": "No quote has that Id."},
            },
        },
    },
}
```

* FastAPI writes the path, its parameters, and the default answers. The table adds the descriptions and the answers a caller can expect.
* `documented_only` keeps only the paths and methods in `DOCS`, and it's installed as `app.openapi`.
* `QUOTE_SCHEMA` says the answer is an object. Later lessons describe its fields.

@javascript
Express has no generator in this course, so the description is a YAML file written by hand, in `openapi.yaml`:

```yaml
paths:
  /loan-quotes/{quoteId}:
    get:
      summary: Read one loan quote
      parameters:
        - name: quoteId
          in: path
          required: true
          schema:
            type: string
      responses:
        "200":
          description: The quote.
        "404":
          description: No quote has that Id.
```

The server reads the file once when it starts, parses it, and answers at `/openapi.json`:

```javascript
const openapiDocument = parse(readFileSync(new URL("./openapi.yaml", import.meta.url), "utf8"));
app.get("/openapi.json", (req, res) => res.json(openapiDocument));
```

* The `yaml` package turns the text into an object the server can send as JSON.
* `{quoteId}` is the name the description uses for the path parameter. Express names it `:id` in the route, and the two names describe the same address.

@csharp
ASP.NET Core doesn't write the description by itself. The Swashbuckle package reads the controllers and writes it. Its setup goes in `Program.cs`:

```csharp
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("openapi", new OpenApiInfo { Title = "Loan Calculator", Version = "1.0" });
    options.DocInclusionPredicate((documentName, description) =>
        description.RelativePath == "loan-quotes/{id}" && description.HttpMethod == "GET");
});
```

```csharp
app.UseSwagger(options => options.RouteTemplate = "{documentName}.json");
```

* `DocInclusionPredicate` is the C# version of the table. It keeps only the route and method this lesson describes.
* The route's answers come from `[ProducesResponseType(200)]` and `[ProducesResponseType(404)]` on the read-one action. Swashbuckle writes the path and its `{id}` parameter from the route itself.
* `UseSwagger` answers at `/openapi.json`, because the document is named `openapi`.

~~~

~~~paths
@all
## Try it

Start the server from the runner for this lesson. Ask for the description:

```pwsh
curl.exe -s http://localhost:5000/openapi.json
```

The answer is JSON. Its `paths` section holds one entry, `/loan-quotes/{quote_id}` (or `{quoteId}` in JavaScript, `{id}` in C#), with a `get` method.

## Check it automatically

The check file has seventy-six tests. Two are new. They check that `/openapi.json` answers 200, that the description lists the read route, and that the read route describes its 200 and 404 answers.

@python
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `76 passed`.

@javascript
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 76`.

@csharp
With the server running, run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that says `Passed!` with `Passed: 76`.

~~~
