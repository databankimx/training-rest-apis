# Swagger Page in FastAPI

A description tells a caller what the API does, which routes it has, and what each answer looks like. FastAPI builds the description for you from the routes it has, so this step gives it a title and a description, and then serves the result in two ways: as JSON at `/openapi.json`, and as a page you can read in a browser at `/docs`.

The description covers the five routes this host answers, and nothing else. It is the same set of routes as in Describing the API, but FastAPI writes the document from the code instead of from a file.

The complete files for this step are in the Complete files lesson after this one.

## Give the API its title

```python
app = FastAPI(title="Loan Calculator", version="1.0", description="Quotes for loans. Each quote has an Id, and you use that Id in its address.")
```

* `title` and `version` appear at the top of the Swagger page.
* `description` is the text a reader sees first. It explains what the API is for.

## Serve the Swagger page

```python
from fastapi.openapi.docs import get_swagger_ui_html

@app.get("/docs/", include_in_schema=False)
@app.get("/docs/index.html", include_in_schema=False)
def docs_with_slash():
    return get_swagger_ui_html(openapi_url="/openapi.json", title="Loan Calculator")
```

* FastAPI already serves the Swagger page at `/docs` and the description at `/openapi.json`.
* A browser sometimes asks for `/docs/` or `/docs/index.html`. These two routes answer those addresses with the same page.
* `include_in_schema=False` keeps these two routes out of the description, since they are not part of the API.

## What FastAPI builds for you

FastAPI reads each route's path, its method, its parameters, and the function's name and docstring. From those it writes the description. A route with a clear docstring gets a clear description on the page.

The description has three parts:

* `paths` lists every route, with its method and its parameters.
* `components` holds the shapes that routes share.
* `info` gives the title and the version.

## Try it

You can start the host in either of two ways:

* Run `python -m ch15_reference_server.app` in a pwsh window in your project folder.
* Click the **Start server** button in the lesson runner.

Then open these addresses in a browser:

* [http://localhost:5000/openapi.json](http://localhost:5000/openapi.json) shows the description as JSON.
* [http://localhost:5000/docs](http://localhost:5000/docs) shows the Swagger page. Open the POST route for loan quotes and try the example body.

## Check it automatically

You can run the tests in either of two ways, with the host running:

* Run `python -m pytest tests/test.py` in a second pwsh window in your project folder.
* Click the **Test** button in the lesson runner.

The tests check that the JSON lists the five routes, and that the page is the one for this API and not the stock sample.
