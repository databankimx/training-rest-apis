# The Swagger UI Page

~~~paths
@all
A description is hard to read as raw JSON, so tools show it as a page. Swagger UI is the most common one. It lists each route, lets a caller try a request, and shows the answers.

The page reads the description from `/openapi.json`, so it always shows what the server publishes. It doesn't know anything else about the server. This step describes one route, so the page shows only that route. The other routes join the page in a later lesson.

Open the [Swagger page at localhost:5000/docs](http://localhost:5000/docs) in a browser after you start the server. The runner's Send button shows the JSON answer, not the page, so the page is the one place to look at it. If the page's title says Swagger Petstore, you are looking at the sample page that ships with Swagger UI, not this server's page. Check the address, and check that the server you started is this step's server.

The complete files for this step are in the Complete files lesson after this one.

@csharp
`UseSwaggerUI` serves the page. It needs the address of the description, and the `RoutePrefix` sets where the page lives:

```csharp
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi.json", "Loan Quote API");
    options.RoutePrefix = "docs";
});
```

* `SwaggerEndpoint` points the page at the description from step 1.
* `RoutePrefix` `docs` puts the page at `/docs`.

@python
FastAPI already serves a Swagger UI page at `/docs`, so the code only adds a description for the page to show:

```python
app = FastAPI(title="Loan Calculator", version="1.0", description="Quotes for loans. Each quote has an Id, and you use that Id in its address.", redirect_slashes=False)
```

* The `description` appears at the top of the page.
* Nothing else changes, because the page is built in.

FastAPI doesn't send `/docs/` on to `/docs` here, because `redirect_slashes` is off. The code answers `/docs/` and `/docs/index.html` with the same page:

```python
from fastapi.openapi.docs import get_swagger_ui_html

@app.get("/docs/", include_in_schema=False)
@app.get("/docs/index.html", include_in_schema=False)
def docs_with_slash():
    return get_swagger_ui_html(openapi_url="/openapi.json", title="Loan Calculator")
```

* `get_swagger_ui_html` builds the same page that FastAPI builds for `/docs`.
* `include_in_schema=False` keeps this route out of the description, so the page doesn't list itself.

@javascript
The `swagger-ui-express` package serves the page from the parsed description:

```javascript
import swaggerUi from "swagger-ui-express";

app.get(["/docs", "/docs/", "/docs/index.html"], swaggerUi.setup(openapiDocument));
app.use("/docs", swaggerUi.serve, swaggerUi.setup(openapiDocument));
```

* `swaggerUi.serve` provides the page's files, and `setup` gives it the description to display.
* The first line answers `/docs`, `/docs/` and `/docs/index.html` with this description. Without it, `/docs/index.html` shows the stock page that ships with the package, which points at a sample petstore description.
* The description line you see at the top of the page comes from `info.description` in `openapi.yaml`.

Start the server, open the [Swagger page](http://localhost:5000/docs), and find the read-one route. Open it and press Try it out with the seed Id, `7c9e6679-7425-40de-944b-e07fc1f90ae7`.
~~~
