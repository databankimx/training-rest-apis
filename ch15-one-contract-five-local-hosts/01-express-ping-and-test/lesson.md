# Ping and Test in Express

Express is a small host for JavaScript. Each route is one line that names a method, a path, and the function that answers it. This step starts the host and gives it the two routes you have used since Chapter 1: Ping and Test.

The complete file for this step is in the Complete files lesson after this one.

## The app and its body reader

```javascript
import express from "express";

const app = express();

app.use(express.text({ type: () => true, limit: "1mb" }));
```

* `express()` creates the host. Every route you add after it belongs to this host.
* `express.text` reads each request body as plain text. The checks run on that text first, so a body that isn't JSON gets a clear message instead of a crash.
* `limit` refuses a body larger than 1 MB.

## Ping

```javascript
app.get("/ping", (req, res) => {
  const stamp = new Date().toISOString().replace(/\.\d{3}Z$/, "Z");
  res.type("text/plain").send(`${stamp} - Loan Calculator is online`);
});
```

* `app.get` answers GET requests to `/ping`.
* `toISOString` gives the time in UTC. The `replace` takes off the milliseconds, so the stamp matches the other hosts.
* `res.type` sets the Content-Type to text/plain, and `send` writes the text.

## Test

```javascript
app.post("/test", (req, res) => {
  if (!isJson(req)) {
    return rejected(res, 415, null, ["The Content-Type must be application/json."]);
  }
  let body;
  try {
    body = JSON.parse(req.body ?? "");
  } catch {
    return rejected(res, 400, null, ["The body must be valid JSON."]);
  }
  // ...the object check and the RequestId check follow.
});
```

* The first check is the Content-Type. A body that isn't JSON gets 415, Unsupported Media Type.
* `JSON.parse` turns the text into a value. If the text isn't valid JSON, the server answers 400.
* The rest of the function checks that the body is an object with a RequestId, and then sends the answer.

## Test by URL

```javascript
app.get("/test/:requestId", (req, res) => testAnswer(res, req.params.requestId));
```

* `:requestId` in the path is a placeholder. Express puts whatever the caller sends there into `req.params`.
* Both Test routes use the same `testAnswer` function, so they give the same answer.

## Check it

Send GET `/ping`. You should see a time stamp and the words "Loan Calculator is online."

Then send POST `/test` with this body:

```json
{ "RequestId": "step-1" }
```

The answer should echo `step-1` with `Success` set to true.
