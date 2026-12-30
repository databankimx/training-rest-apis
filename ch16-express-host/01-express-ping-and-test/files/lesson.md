# Complete Files for Ping and Test in Express

~~~paths
@all
Copy the files below into your project. Each file is complete, so it replaces the copy you have from an earlier lesson.
### `server.js`

```javascript
// The reference server for the loan calculator in JavaScript, built on Express.
// Start it from your project folder with `node server.js`.
// It listens on http://127.0.0.1:5000.

import express from "express";

const app = express();
app.disable("x-powered-by");

// Read every body as text, so the checks can run before any JSON is parsed.
app.use(express.text({ type: () => true, limit: "1mb" }));

// True when the request says its body is JSON.
function isJson(req) {
  return (req.headers["content-type"] ?? "").toLowerCase().startsWith("application/json");
}

// Every error answer has the same shape: RequestId when the request had one, Success set to false, and Errors.
function rejected(res, status, requestId, errors) {
  const body = {};
  if (requestId !== null) body.RequestId = requestId;
  body.Success = false;
  body.Errors = errors;
  res.status(status).json(body);
}

// Read the body as JSON. If the content type or the JSON is wrong, send the error answer and return null.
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

// The one answer both Test routes give: the same RequestId, back as a successful answer.
function testAnswer(res, requestId) {
  if (typeof requestId !== "string" || requestId.trim() === "") {
    return rejected(res, 400, null, ["RequestId is required."]);
  }
  res.json({ RequestId: requestId, Success: true, Errors: [] });
}

app.get("/", (req, res) => {
  res.type("text/plain").send("Loan Calculator reference server. Try GET /ping.");
});

app.get("/ping", (req, res) => {
  const stamp = new Date().toISOString().replace(/\.\d{3}Z$/, "Z");
  res.type("text/plain").send(`${stamp} - Loan Calculator is online`);
});

app.post("/test", (req, res) => {
  const body = readBody(req, res);
  if (body === null) return;
  testAnswer(res, body.RequestId);
});

app.get("/test/:requestId", (req, res) => testAnswer(res, req.params.requestId));

app.listen(5000, "127.0.0.1", () => {
  console.log("Now listening on http://127.0.0.1:5000");
});
```

### `tests\test.js`

```javascript
import { test } from "node:test";
import assert from "node:assert/strict";

// The server must already be running at this address.
const BASE = process.env.BASE_URL ?? "http://127.0.0.1:5000";

// Send one request and return the status, the content type and the body.
async function send(method, path, body, contentType = "application/json") {
  const options = { method, headers: {} };
  if (body !== undefined) {
    options.headers["Content-Type"] = contentType;
    options.body = typeof body === "string" ? body : JSON.stringify(body);
  }
  const response = await fetch(BASE + path, options);
  const text = await response.text();
  let json = null;
  try { json = JSON.parse(text); } catch { /* not JSON */ }
  return { status: response.status, type: response.headers.get("content-type") ?? "", text, json, headers: response.headers };
}

// The quote in the seed data, with the values Chapter 14 documented.
const SEED_ID = "7c9e6679-7425-40de-944b-e07fc1f90ae7";

test("GET /ping answers with plain text and the online message", async () => {
  const r = await send("GET", "/ping");
  assert.equal(r.status, 200);
  assert.match(r.type, /text\/plain/);
  assert.match(r.text, /^\d{4}-\d{2}-\d{2}T.* - Loan Calculator is online$/);
});

test("POST /test sends the RequestId back as a success", async () => {
  const r = await send("POST", "/test", { RequestId: "123ABC" });
  assert.equal(r.status, 200);
  assert.deepEqual(r.json, { RequestId: "123ABC", Success: true, Errors: [] });
});

test("POST /test refuses a body that is not JSON with 415", async () => {
  const r = await send("POST", "/test", "RequestId=123", "text/plain");
  assert.equal(r.status, 415);
  assert.equal(r.json.Success, false);
});

test("POST /test refuses a missing RequestId with 400", async () => {
  const r = await send("POST", "/test", {});
  assert.equal(r.status, 400);
  assert.deepEqual(r.json.Errors, ["RequestId is required."]);
});

test("GET /test/{RequestId} sends the RequestId back as a success", async () => {
  const r = await send("GET", "/test/xyz789");
  assert.equal(r.status, 200);
  assert.deepEqual(r.json, { RequestId: "xyz789", Success: true, Errors: [] });
});
```

~~~
