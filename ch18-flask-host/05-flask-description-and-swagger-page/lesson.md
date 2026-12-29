# The Description and Swagger Page in Flask

Flask doesn't describe its own routes, so this step adds flask-smorest. It builds the description from the routes on its blueprints, and it serves the description and a Swagger UI page. The loan quote routes move onto a blueprint, and the ping and test routes stay on the app, so they don't appear in the description.

The complete files for this step are in the Complete files lesson after this one.

## The settings

```python
app.config.update(
    API_TITLE="Loan Calculator",
    API_VERSION="1.0",
    OPENAPI_VERSION="3.0.3",
    API_DESCRIPTION="Quotes for loans. Each quote has an Id, and you use that Id in its address.",
    OPENAPI_URL_PREFIX="/",
    OPENAPI_SWAGGER_UI_PATH="/docs",
    OPENAPI_SWAGGER_UI_URL="https://cdn.jsdelivr.net/npm/swagger-ui-dist/",
)
api = Api(app)
```

* `app.config` holds the settings flask-smorest reads. The title, version and description appear at the top of the page.
* `OPENAPI_URL_PREFIX="/"` tells flask-smorest to serve the description at `/openapi.json`. Without it, flask-smorest serves nothing.
* `OPENAPI_SWAGGER_UI_PATH="/docs"` sets the address of the Swagger page.
* `OPENAPI_SWAGGER_UI_URL` is where the page loads its script from. The page uses a public CDN, the same as the FastAPI page does.
* `Api(app)` connects flask-smorest to the app.

## The blueprint

```python
loan_quotes = Blueprint("loan-quotes", __name__, description="Read and create loan quotes.")
```

* A blueprint is a group of routes. flask-smorest describes only the routes on a blueprint, which is how the page stays limited to the loan quote routes.
* The `description` argument gives the group its heading on the page.

## Describe a route

```python
@loan_quotes.route("/loan-quotes/<quote_id>", methods=["GET"])
@loan_quotes.doc(
    summary="Read one loan quote",
    responses={
        200: {"description": "The quote.", "content": {"application/json": {"example": QUOTE_EXAMPLE}}},
        404: {"description": "No quote has that Id."},
    },
)
def get_quote(quote_id: str):
```

* `route` replaces `app.get`. It takes the path and the methods, and the function underneath stays the same.
* `doc` adds what the description says about the route. The `summary` is the line beside the route, and `responses` lists each answer with a description and an example.
* The create route uses the same pattern, with a `requestBody` entry that carries the example body. The create route reads the raw request, so flask-smorest has no model to read the body from. The example is what the page shows.

## Register the blueprint last

```python
api.register_blueprint(loan_quotes)
```

* The blueprint joins the app after its routes are defined. Registering it sooner gives an error, because flask-smorest needs every route in place before it reads them.

## The docs addresses

```python
@app.get("/docs/")
@app.get("/docs/index.html")
def docs_redirect():
    return redirect("/docs", code=301)
```

* flask-smorest serves the page at `/docs`. The two other addresses send the caller on to it with a permanent redirect, so there is one page to keep.
* The redirect is a choice made for this host. The other hosts serve the page at all three addresses.

## Check it

Open `http://localhost:5000/docs` in your browser. You should see the title, the description, and the loan quote routes. The ping and test routes shouldn't appear.

Open `http://localhost:5000/openapi.json`. The `paths` part should list only the read-one and create routes.

Open `/docs/` and `/docs/index.html`. Each should take you to `/docs`.
