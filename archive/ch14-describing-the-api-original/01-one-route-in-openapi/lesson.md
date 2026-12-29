# One Route in OpenAPI

~~~paths
@all
An OpenAPI description is a document with a fixed set of parts. `openapi` names the version of the format. `info` gives the API a title and a version. `paths` lists each route, its method, its parameters and what each status code answers. `components` holds the schemas, the named shapes of the data, so a route can point to them.

This step describes one route, the read-one route, `GET /loan-quotes/{quoteId}`. It has two answers, `200` with a quote and `404` with an error. The description is served at `/openapi.json`, so any tool can fetch it.

The documentation page isn't there yet. Its Swagger page won't show up in this lesson, but it will show up in the next lesson, when you add it. Until then, the description is the only place to read the API.

The lesson request fetches the description. Find `paths`, then `/loan-quotes/{quoteId}`, then `get`. That is the route the description covers.

The complete files for this step are in the Complete files lesson after this one.

@csharp
The description is generated from the code. `AddSwaggerGen` collects the routes, and `ProducesResponseType` tells it which status codes a route answers:

```csharp
[ProducesResponseType(200)]
[ProducesResponseType(404)]
public IActionResult GetQuote(string id)
```

* `SwaggerDoc` declares the description, and it names it `openapi`.
* `UseSwagger` serves the description. The `RouteTemplate` turns the name into the address, so `openapi` becomes `/openapi.json`.

@python
FastAPI generates the description from the routes. A status code the route doesn't declare doesn't appear, so the 404 is added in the decorator:

```python
QUOTE_RESPONSES = {404: {"description": "No quote has that Id."}}


@app.get("/loan-quotes/{quote_id}", summary="Read one loan quote", responses=QUOTE_RESPONSES)
def get_quote(quote_id: str, request: Request):
```

* `summary` gives the route a short name for the page you'll see in step 2.
* The 200 answer has no schema yet. FastAPI can't know the shape of an answer that the code builds by hand, so the description leaves it out until it's declared.

@javascript
Express doesn't generate a description, so the file is written by hand. The server reads it and serves it as JSON:

```javascript
const openapiDocument = parse(readFileSync(new URL("./openapi.yaml", import.meta.url), "utf8"));
app.get("/openapi.json", (req, res) => res.json(openapiDocument));
```

* `parse` turns the YAML text into an object, which Express can send as JSON.
* The file itself is `openapi.yaml`. Its `QuoteAnswer` schema lists each field a quote answer has, including `TotalPaid` from Chapter 13.

Send `GET /openapi.json`. The answer is the description. Find the `/loan-quotes/{quoteId}` path and check that `404` is in its `responses`.
~~~
