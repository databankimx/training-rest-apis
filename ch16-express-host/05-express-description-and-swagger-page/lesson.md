# The Description and Swagger Page in Express

A description tells a caller what the API does, which routes it has, and what each answer looks like. Express does not write one for you, so this step keeps the description in a file called `openapi.yaml` and serves it in two ways: as JSON at `/openapi.json`, and as a page you can read in a browser at `/docs`.

The description is a shorter version of the one from Describing the API. It covers only the five routes this host answers, which are Ping, Test, read one quote, create a quote, and the Test route by address. The host serves it in a new way.

The complete files for this step are in the Complete files lesson after this one.

## Read the file

```javascript
import { readFileSync } from "node:fs";
import { parse } from "yaml";

const openapiDocument = parse(readFileSync(new URL("./openapi.yaml", import.meta.url), "utf8"));
```

* `readFileSync` reads the file from disk. The `new URL` part finds the file next to `server.js`, whichever folder the host starts from.
* `parse` turns the YAML text into a JavaScript object. YAML is a readable format, and JSON is the format the host sends.
* The result is read once, when the host starts.

## Serve it as JSON

```javascript
app.get("/openapi.json", (req, res) => res.json(openapiDocument));
```

Any tool that reads OpenAPI, such as a code generator or a test runner, can read this address.

## Serve the Swagger page

```javascript
import swaggerUi from "swagger-ui-express";

app.get(["/docs", "/docs/", "/docs/index.html"], swaggerUi.setup(openapiDocument));
app.use("/docs", swaggerUi.serve, swaggerUi.setup(openapiDocument));
```

* `swagger-ui-express` brings a page that reads an OpenAPI description and shows it as a set of routes you can try.
* The page has one stock description built in, a sample from a different API. Browsers ask for `/docs/index.html` in some cases, so the first line answers all three addresses with this host's description before the stock page can answer.
* The second line serves the page's own files, such as its scripts and styles, and points them at this description.

## What openapi.yaml holds

The file has three parts:

* `paths` lists every route, with its method, its parameters, and the answers it can give.
* `components` holds the shapes that routes share, such as `Quote` and `ResponseBase`.
* `info` gives the title and the version of the API.

Each `$ref` points to a shape in `components`, so the shape is written once and used in many places.

## Try it

You can start the host in either of two ways:

* Run `node server.js` in a pwsh window in your project folder.
* Click the **Start server** button in the lesson runner.

Then open these addresses in a browser:

* [http://localhost:5000/openapi.json](http://localhost:5000/openapi.json) shows the description as JSON.
* [http://localhost:5000/docs](http://localhost:5000/docs) shows the Swagger page. Open the POST route for loan quotes and try the example body.

## Check it automatically

You can run the tests in either of two ways, with the host running:

* Run `node --test tests/test.js` in a second pwsh window in your project folder.
* Click the **Test** button in the lesson runner.

The tests check that the JSON lists the five routes, and that the page is the one for this API and not the stock sample.
