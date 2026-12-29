# The Description and Swagger Page in Express

Express has no generator in this course, so its description is written by hand in `openapi.yaml`. This step loads that file, serves it at `/openapi.json`, and shows it on a Swagger UI page at `/docs`.

The description is the same one you wrote in Chapter 14, with the read-one route and the create route. Open the [Swagger page](http://localhost:5000/docs) in a browser after you start the server.

The complete files for this step are in the Complete files lesson after this one.

## Load the file

```javascript
const openapiDocument = parse(readFileSync(new URL("./openapi.yaml", import.meta.url), "utf8"));
app.get("/openapi.json", (req, res) => res.json(openapiDocument));
```

* `readFileSync` reads `openapi.yaml` from the folder that holds `server.js`.
* `parse` turns the YAML text into an object, so the server can send it as JSON.
* The route answers GET `/openapi.json` with the description.

## Serve the page

```javascript
app.get(["/docs", "/docs/", "/docs/index.html"], swaggerUi.setup(openapiDocument));
app.use("/docs", swaggerUi.serve, swaggerUi.setup(openapiDocument));
```

* `swaggerUi.setup` builds the page from the description.
* The first line answers each address a browser might use with the page. Without it, `/docs/index.html` would show the stock page that ships with the package, which points at a sample petstore description.
* `swaggerUi.serve` provides the page's own files, such as its styles and scripts.

## Check it

Open the Swagger page at `/docs`. You should see the title "Loan Calculator", the two routes and the two schemas.

Check the create route on the page. Its example body should send to the server and get 201 back.
