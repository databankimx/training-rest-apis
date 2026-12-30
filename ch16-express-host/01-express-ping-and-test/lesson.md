# Ping and Test in Express

Express is a small framework for JavaScript web hosts. In Express, each route is one line that names a method, a path, and the function that answers it. This step builds the smallest useful host: it answers the two routes you already know from Ping, Test, and HTTP.

The complete file for this step is in the Complete files lesson after this one.

## Start the app

```javascript
import express from "express";

const app = express();
app.use(express.text({ type: () => true, limit: "1mb" }));
```

* `express()` creates the host. Every route you add after it belongs to this host.
* `express.text` reads each request body as plain text first. The checks look at that text before anything is parsed, so a body that is not JSON gets a clear answer instead of a crash.
* `limit: "1mb"` refuses a body larger than 1 megabyte.

## The helpers

Every route in this step uses the same three helpers. They do the work that the framework leaves to you.

```javascript
function isJson(req) {
  return (req.headers["content-type"] ?? "").toLowerCase().startsWith("application/json");
}

function rejected(res, status, requestId, errors) {
  const body = {};
  if (requestId !== null) body.RequestId = requestId;
  body.Success = false;
  body.Errors = errors;
  res.status(status).json(body);
}

function testAnswer(res, requestId) {
  if (typeof requestId !== "string" || requestId.trim() === "") {
    return rejected(res, 400, null, ["RequestId is required."]);
  }
  res.json({ RequestId: requestId, Success: true, Errors: [] });
}
```

* `isJson` checks the Content-Type header. If the caller did not say it is sending JSON, the body is not read as JSON.
* `rejected` builds every error answer in the same shape. It leaves out `RequestId` when the caller did not send one.
* `testAnswer` sends back the RequestId, or refuses a RequestId that is missing or blank.

## Ping

```javascript
app.get("/", (req, res) => {
  res.type("text/plain").send("Loan Calculator reference server. Try GET /ping.");
});

app.get("/ping", (req, res) => {
  const stamp = new Date().toISOString().replace(/\.\d{3}Z$/, "Z");
  res.type("text/plain").send(`${stamp} - Loan Calculator is online`);
});
```

* `app.get` answers GET requests. The first argument is the path and the second is the function.
* `new Date().toISOString()` gives the time in UTC. The `replace` removes the milliseconds so the stamp is shorter.
* `res.type("text/plain")` sets the Content-Type header, and `send` writes the text.
* The `/` route is a small hello, so a browser opened on the server's address shows something useful.

## Test

```javascript
function readBody(req, res) {
  if (!isJson(req)) {
    rejected(res, 415, null, ["The Content-Type must be application/json."]);
    return null;
  }
  let body;
  try {
    body = JSON.parse(req.body ?? "");
  } catch {
    rejected(res, 400, null, ["The body must be valid JSON."]);
    return null;
  }
  if (body === null || typeof body !== "object" || Array.isArray(body)) {
    rejected(res, 400, null, ["The body must be a JSON object."]);
    return null;
  }
  return body;
}

app.post("/test", (req, res) => {
  const body = readBody(req, res);
  if (body === null) return;
  testAnswer(res, body.RequestId);
});
```

* `readBody` does the checks in order. It refuses a wrong Content-Type with 415, broken JSON with 400, and a body that is not an object with 400.
* A `null` return means "I already sent an answer", so the route stops.
* The route takes the RequestId from the body and hands it to `testAnswer`.

## Test by address

```javascript
app.get("/test/:requestId", (req, res) => testAnswer(res, req.params.requestId));
```

* `:requestId` is a placeholder in the path. Express puts whatever the caller sends into `req.params.requestId`.
* Both Test routes use the same `testAnswer` function, so they always agree.

## Try it

You can start the host in either of two ways:

* Run `node server.js` in a pwsh window in your project folder.
* Click the **Start server** button in the lesson runner.

Open [http://localhost:5000/ping](http://localhost:5000/ping) in a browser. You should see a time stamp and the words "Loan Calculator is online."

## Check it automatically

You can run the tests in either of two ways, with the host running:

* Run `node --test tests/test.js` in a second pwsh window in your project folder.
* Click the **Test** button in the lesson runner.

The tests should all pass. If one fails, read its message first. It names the request that went wrong and what the host sent back.
