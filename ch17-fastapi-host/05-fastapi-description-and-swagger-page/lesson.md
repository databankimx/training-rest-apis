# The Description and Swagger Page in FastAPI

FastAPI builds the description for you from the routes, the models and the decorators in your code. This step gives it the parts it can't work out alone: a title, an example for each answer, and a list of the routes that belong on the page.

The complete files for this step are in the Complete files lesson after this one.

## The top of the page

```python
app = FastAPI(title="Loan Calculator", version="1.0", description="Quotes for loans. Each quote has an Id, and you use that Id in its address.", redirect_slashes=False)
```

* The `title`, `version` and `description` arguments become the top of the page and the `info` part of the description.
* FastAPI reads these when it builds the description, so you set them once, where the app is created.

## Examples for the answers

```python
QUOTE_RESPONSES = {
    200: {"description": "The quote.", "content": {"application/json": {"example": QUOTE_EXAMPLE}}},
    404: {"description": "No quote has that Id."},
}

@app.get("/loan-quotes/{quote_id}", summary="Read one loan quote", responses=QUOTE_RESPONSES)
```

* `responses` lists the answers a route can give. Each one has a description, and a 200 can carry an example.
* `summary` is the short line shown beside the route on the page.
* The `QUOTE_EXAMPLE` dictionary is the same quote you saw in the last steps, so the page and the real answer agree.

## The create example

```python
CREATE_DOCS = {
    "status_code": 201,
    "responses": {201: {...}},
    "openapi_extra": {"requestBody": {"required": True, "content": {"application/json": {"example": CREATE_EXAMPLE}}}},
}

@app.post("/loan-quotes", **CREATE_DOCS)
```

* The create route takes the raw request, so FastAPI has no model to read the body from. `openapi_extra` supplies the body example by hand.
* `status_code` sets the answer FastAPI expects, which is 201 for a create.
* The `**CREATE_DOCS` line passes all of those settings to the decorator at once.

## Show only the routes on the page

```python
DOCUMENTED_ROUTES = {"/loan-quotes/{quote_id}": ["get"], "/loan-quotes": ["post"]}

def documented_only():
    ...

app.openapi = documented_only
```

* FastAPI lists every route in the app, and the page would show routes you haven't finished documenting.
* `documented_only` builds the description, then keeps only the operations in `DOCUMENTED_ROUTES`.
* Replacing `app.openapi` with this function makes FastAPI use it for `/openapi.json` and the page.

## The docs addresses

```python
@app.get("/docs/", include_in_schema=False)
@app.get("/docs/index.html", include_in_schema=False)
def docs_with_slash():
    return get_swagger_ui_html(openapi_url="/openapi.json", title="Loan Calculator")
```

* FastAPI serves the page at `/docs`. Because this host turns off `redirect_slashes`, `/docs/` and `/docs/index.html` need their own answers, so they get the same page.
* `include_in_schema=False` keeps these address routes off the page.

## Check it

Open `http://localhost:5000/docs` in your browser. You should see the title and the two routes.

Open `http://localhost:5000/openapi.json`. The `paths` part should list only the read-one and create routes.

Open `/docs/` and `/docs/index.html`. Each one should show the same page.
