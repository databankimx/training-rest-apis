# Swagger Page in Flask

A description tells a caller what the API does, which routes it has, and what each answer looks like. flask-smorest builds the description from the routes it knows about, and serves it as JSON at `/openapi.json` and as a page you can read in a browser at `/docs`.

flask-smorest describes only the routes on a blueprint. A blueprint is a group of routes that Flask registers together. So this step moves every route of the host onto one of two blueprints, `host` and `loan-quotes`. The routes themselves do not change, so the tests still pass.

The complete files for this step are in the Complete files lesson after this one.

## Configure the description

```python
from flask_smorest import Api, Blueprint

app = Flask(__name__)

app.config.update(
    API_TITLE="Loan Calculator",
    API_VERSION="1.0",
    OPENAPI_VERSION="3.1.0",
    API_DESCRIPTION="Quotes for loans. Each quote has an Id, and you use that Id in its address.",
    OPENAPI_URL_PREFIX="/",
    OPENAPI_SWAGGER_UI_PATH="/docs",
    OPENAPI_SWAGGER_UI_URL="https://cdn.jsdelivr.net/npm/swagger-ui-dist/",
)
api = Api(app)
```

* `API_TITLE`, `API_VERSION`, and `API_DESCRIPTION` appear at the top of the Swagger page.
* `OPENAPI_VERSION` sets the version of the description format. This host uses 3.1.0, the same as Describing the API.
* `OPENAPI_SWAGGER_UI_URL` tells the page where to load its scripts from.

## Group the routes on blueprints

```python
host = Blueprint("host", __name__, description="Ping, Test, and the start page.")
loan_quotes = Blueprint("loan-quotes", __name__, description="Read and create loan quotes.")
```

* A `Blueprint` has a name and a description, which the page shows as the heading over each group.
* Each route now uses `@host.route` or `@loan_quotes.route`, instead of `@app.get`.

## Describe a route

```python
@host.route("/ping", methods=["GET"])
@host.doc(summary="Check that the calculator is online", responses={200: {"description": "One line of text with the time and the name of the API.", "content": {"text/plain": {"schema": {"type": "string"}}}}})
def ping():
    stamp = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    return Response(f"{stamp} - Loan Calculator is online", mimetype="text/plain")
```

* `@host.doc` adds the words the page shows for the route: a summary, and what each status code means.
* The `responses` dictionary gives each status code its own description. The contract's answers appear this way.
* The function itself is unchanged.

## Register the blueprints and serve the page

```python
api.register_blueprint(host)
api.register_blueprint(loan_quotes)

@app.get("/docs/")
@app.get("/docs/index.html")
def docs_redirect():
    return redirect("/docs", code=301)
```

* `register_blueprint` joins each group to the app. It runs after the routes are defined, so the description sees all of them.
* flask-smorest serves the page at `/docs`. A browser that asks for `/docs/` or `/docs/index.html` is sent on to `/docs` with a 301 redirect, so there is one page to keep.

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
