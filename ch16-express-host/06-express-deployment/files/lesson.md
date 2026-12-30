# Complete Files for Deploying the Express Host

~~~paths
@all
Copy the files below into your project. Each file is complete, so it replaces the copy you have from an earlier lesson.
### `server.js`

```javascript
// The reference server for the loan calculator in JavaScript, built on Express.
// Start it from your project folder with `node server.js`.
// It listens on http://127.0.0.1:5000 unless PORT or HOST is set.

import { readFileSync } from "node:fs";
import express from "express";
import swaggerUi from "swagger-ui-express";
import { parse } from "yaml";
import { monthlyPayment } from "./loancalculator/payment.js";
import { validateTerms } from "./loancalculator/validation.js";
import { addQuote, findQuote } from "./store.js";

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

// Every successful answer starts with RequestId when there is one, then Success and Errors, then the data.
function answer(requestId, data) {
  const body = {};
  if (requestId !== null) body.RequestId = requestId;
  return { ...body, Success: true, Errors: [], ...data };
}

// The quote as a caller sees it. TotalPaid is the monthly payment times the number of months, rounded to cents.
function view(quote) {
  return { ...quote, TotalPaid: Number((quote.MonthlyPayment * quote.TermMonths).toFixed(2)) };
}

// A GET has no body, so its RequestId comes from the query string. It's optional, but a blank one is refused.
function readQueryRequestId(req, errors) {
  if (!("RequestId" in req.query)) return null;
  const value = req.query.RequestId;
  if (typeof value === "string" && value.trim() !== "") return value;
  errors.push("RequestId must be text that isn't blank.");
  return null;
}

app.get("/loan-quotes/:id", (req, res) => {
  const errors = [];
  const requestId = readQueryRequestId(req, errors);
  if (errors.length > 0) return rejected(res, 400, null, errors);
  const quote = findQuote(req.params.id);
  if (!quote) return rejected(res, 404, requestId, [`No quote has the Id ${req.params.id}.`]);
  res.json(answer(requestId, view(quote)));
});

// Each loan term must be present and a number. A missing or wrong term adds its own message.
function checkTermsPresent(body) {
  const errors = [];
  for (const name of ["Amount", "AnnualRate", "TermMonths"]) {
    const value = body[name];
    if (!(name in body)) errors.push(`${name} is required.`);
    else if (typeof value !== "number") errors.push(`${name} must be a number.`);
    else if (name === "TermMonths" && !Number.isInteger(value)) errors.push("TermMonths must be a whole number.");
  }
  return errors;
}

// If the body has a RequestId, it must be text that isn't blank.
function readRequestId(body, errors) {
  if (!("RequestId" in body)) return null;
  const value = body.RequestId;
  if (typeof value === "string" && value.trim() !== "") return value;
  errors.push("RequestId must be text that isn't blank.");
  return null;
}

app.post("/loan-quotes", (req, res) => {
  const body = readBody(req, res);
  if (body === null) return;
  const errors = [];
  const requestId = readRequestId(body, errors);
  if (errors.length > 0) return rejected(res, 400, null, errors);
  // Check that each term is present and a number. Check the rules only when the shapes are right.
  let problems = checkTermsPresent(body);
  if (problems.length === 0) problems = validateTerms(body.Amount, body.AnnualRate, body.TermMonths);
  if (problems.length > 0) return rejected(res, 400, requestId, problems);
  const payment = monthlyPayment(body.Amount, body.AnnualRate, body.TermMonths);
  const quote = addQuote(body.Amount, body.AnnualRate, body.TermMonths, Number(payment.toString()));
  res.status(201).set("Location", `/loan-quotes/${quote.Id}`).json(answer(requestId, view(quote)));
});

// The description of the API, written by hand in openapi.yaml. It is served as JSON at /openapi.json.
const openapiDocument = parse(readFileSync(new URL("./openapi.yaml", import.meta.url), "utf8"));
app.get("/openapi.json", (req, res) => res.json(openapiDocument));
// Register the page's addresses first, so a browser that asks for /docs/index.html gets this description, not the sample in swagger-ui-express.
app.get(["/docs", "/docs/", "/docs/index.html"], swaggerUi.setup(openapiDocument));
app.use("/docs", swaggerUi.serve, swaggerUi.setup(openapiDocument));

// PORT and HOST come from the environment on a real server. Without them, the host uses 127.0.0.1 and port 5000.
const PORT = Number(process.env.PORT ?? 5000);
const HOST = process.env.HOST ?? "127.0.0.1";

app.listen(PORT, HOST, () => {
  console.log(`Now listening on http://${HOST}:${PORT}`);
});
```

### `store.js`

```javascript
// The in-memory store for loan quotes. It lives as long as the server process does.
import { randomUUID } from "node:crypto";
import { readFileSync } from "node:fs";

// The quote that is here when the server starts. The lessons use its Id, so each request has a quote to work on.
const SEED_ID = "7c9e6679-7425-40de-944b-e07fc1f90ae7";
// The quotes the store holds when the server starts. They come from seed-quotes.json, so every lesson starts from the same data.
const seed = JSON.parse(readFileSync(new URL("./seed-quotes.json", import.meta.url), "utf8"));
const quotes = new Map(seed.map((quote) => [quote.Id, quote]));

export function allQuotes() {
  return [...quotes.values()];
}

export function findQuote(id) {
  return quotes.get(id);
}

export function replaceQuote(id, amount, annualRate, termMonths, payment) {
  const quote = {
    Id: id,
    Amount: amount,
    AnnualRate: annualRate,
    TermMonths: termMonths,
    MonthlyPayment: payment,
    Status: quotes.get(id).Status,
  };
  quotes.set(id, quote);
  return quote;
}

export function removeQuote(id) {
  return quotes.delete(id);
}

export function acceptQuote(id) {
  const quote = { ...quotes.get(id), Status: "Accepted" };
  quotes.set(id, quote);
  return quote;
}

export function addQuote(amount, annualRate, termMonths, payment) {
  const quote = {
    Id: randomUUID(),
    Amount: amount,
    AnnualRate: annualRate,
    TermMonths: termMonths,
    MonthlyPayment: payment,
    Status: "Open",
  };
  quotes.set(quote.Id, quote);
  return quote;
}
```

### `seed-quotes.json`

```javascript
[
  {
    "Id": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
    "Amount": 10000,
    "AnnualRate": 0.06,
    "TermMonths": 12,
    "MonthlyPayment": 860.66,
    "Status": "Open"
  },
  {
    "Id": "1a373aef-31f4-51b6-bf79-3b0a6e2971cd",
    "Amount": 5000,
    "AnnualRate": 0.045,
    "TermMonths": 24,
    "MonthlyPayment": 218.24,
    "Status": "Open"
  },
  {
    "Id": "b28b368a-c083-566a-acdb-387a7813eeb2",
    "Amount": 7500,
    "AnnualRate": 0.0525,
    "TermMonths": 36,
    "MonthlyPayment": 225.62,
    "Status": "Open"
  },
  {
    "Id": "5a9d82d6-6c4a-5b81-b670-12de3dcb2bf1",
    "Amount": 12000,
    "AnnualRate": 0.06,
    "TermMonths": 48,
    "MonthlyPayment": 281.82,
    "Status": "Open"
  },
  {
    "Id": "d4f21497-bd34-5490-b4cc-80d912da75ba",
    "Amount": 15000,
    "AnnualRate": 0.0725,
    "TermMonths": 60,
    "MonthlyPayment": 298.79,
    "Status": "Accepted"
  },
  {
    "Id": "39f8327d-ea4d-5393-ae17-797929c5fd28",
    "Amount": 18500,
    "AnnualRate": 0.035,
    "TermMonths": 72,
    "MonthlyPayment": 285.24,
    "Status": "Open"
  },
  {
    "Id": "b3bc8e82-1814-515a-bd8d-f79d2a8922c4",
    "Amount": 20000,
    "AnnualRate": 0.045,
    "TermMonths": 84,
    "MonthlyPayment": 278.0,
    "Status": "Open"
  },
  {
    "Id": "4222bbe7-759c-525d-8081-329434dbd275",
    "Amount": 22500,
    "AnnualRate": 0.0525,
    "TermMonths": 96,
    "MonthlyPayment": 287.53,
    "Status": "Open"
  },
  {
    "Id": "0ed6b2c2-c13e-5aef-b039-2620217d20d5",
    "Amount": 27500,
    "AnnualRate": 0.06,
    "TermMonths": 120,
    "MonthlyPayment": 305.31,
    "Status": "Open"
  },
  {
    "Id": "6c01aa4c-2532-5f00-b554-198c73394410",
    "Amount": 30000,
    "AnnualRate": 0.0725,
    "TermMonths": 144,
    "MonthlyPayment": 312.53,
    "Status": "Accepted"
  },
  {
    "Id": "7d1f144a-0101-597c-a8cd-21d78bf380d6",
    "Amount": 35000,
    "AnnualRate": 0.035,
    "TermMonths": 180,
    "MonthlyPayment": 250.21,
    "Status": "Open"
  },
  {
    "Id": "a564ef2e-68da-5b96-957c-5b2c8df9cd25",
    "Amount": 40000,
    "AnnualRate": 0.045,
    "TermMonths": 240,
    "MonthlyPayment": 253.06,
    "Status": "Open"
  },
  {
    "Id": "5a358646-7d6f-598c-84d6-7666846230e5",
    "Amount": 42500,
    "AnnualRate": 0.0525,
    "TermMonths": 300,
    "MonthlyPayment": 254.68,
    "Status": "Open"
  },
  {
    "Id": "6333058d-cc73-5fb4-a00c-320155e3962d",
    "Amount": 50000,
    "AnnualRate": 0.06,
    "TermMonths": 360,
    "MonthlyPayment": 299.78,
    "Status": "Open"
  },
  {
    "Id": "d10bd2e5-fc86-562a-a3e2-73f7a766fc11",
    "Amount": 62000,
    "AnnualRate": 0.0725,
    "TermMonths": 12,
    "MonthlyPayment": 5371.81,
    "Status": "Accepted"
  },
  {
    "Id": "4f04ca31-67d9-5149-be26-05658a533ab3",
    "Amount": 75000,
    "AnnualRate": 0.035,
    "TermMonths": 24,
    "MonthlyPayment": 3240.2,
    "Status": "Open"
  },
  {
    "Id": "a9689856-63d4-5fa8-9e49-333c0ea5e007",
    "Amount": 88000,
    "AnnualRate": 0.045,
    "TermMonths": 36,
    "MonthlyPayment": 2617.73,
    "Status": "Open"
  },
  {
    "Id": "d4f9922f-6f11-5514-9aa1-c995b16d6c8a",
    "Amount": 95000,
    "AnnualRate": 0.0525,
    "TermMonths": 48,
    "MonthlyPayment": 2198.56,
    "Status": "Open"
  },
  {
    "Id": "ca1a651c-7e78-5e98-a7e7-a8e4155faf82",
    "Amount": 120000,
    "AnnualRate": 0.06,
    "TermMonths": 60,
    "MonthlyPayment": 2319.94,
    "Status": "Open"
  },
  {
    "Id": "9daf2324-ce00-5c3f-8de4-f316ce7d36db",
    "Amount": 150000,
    "AnnualRate": 0.0725,
    "TermMonths": 72,
    "MonthlyPayment": 2575.4,
    "Status": "Accepted"
  },
  {
    "Id": "e7a7d0ed-5367-571d-b71a-d1061da3d204",
    "Amount": 180000,
    "AnnualRate": 0.035,
    "TermMonths": 84,
    "MonthlyPayment": 2419.17,
    "Status": "Open"
  },
  {
    "Id": "0f67d7b9-5de8-5f75-a92c-28a97f517dc1",
    "Amount": 200000,
    "AnnualRate": 0.045,
    "TermMonths": 96,
    "MonthlyPayment": 2484.65,
    "Status": "Open"
  },
  {
    "Id": "f1d23553-ddf6-5ded-b5ee-43862ba191b0",
    "Amount": 225000,
    "AnnualRate": 0.0525,
    "TermMonths": 120,
    "MonthlyPayment": 2414.06,
    "Status": "Open"
  },
  {
    "Id": "20d64562-5601-52b7-b67b-2ff2afe4aaa4",
    "Amount": 250000,
    "AnnualRate": 0.06,
    "TermMonths": 144,
    "MonthlyPayment": 2439.63,
    "Status": "Open"
  },
  {
    "Id": "33731d78-6e03-5abf-abdb-c19b98005a59",
    "Amount": 300000,
    "AnnualRate": 0.0725,
    "TermMonths": 180,
    "MonthlyPayment": 2738.59,
    "Status": "Accepted"
  }
]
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

test("GET /loan-quotes/{id} returns a seed quote with TotalPaid", async () => {
  const r = await send("GET", `/loan-quotes/${SEED_ID}`);
  assert.equal(r.status, 200);
  assert.equal(r.json.Id, SEED_ID);
  assert.equal(r.json.Amount, 10000);
  assert.equal(r.json.AnnualRate, 0.06);
  assert.equal(r.json.TermMonths, 12);
  assert.equal(r.json.MonthlyPayment, 860.66);
  assert.equal(r.json.Status, "Open");
  assert.equal(r.json.TotalPaid, 10327.92);
  assert.equal(r.json.Success, true);
  assert.deepEqual(r.json.Errors, []);
});

test("GET /loan-quotes/{id} echoes a RequestId from the query string", async () => {
  const r = await send("GET", `/loan-quotes/${SEED_ID}?RequestId=abc`);
  assert.equal(r.json.RequestId, "abc");
});

test("GET /loan-quotes/{id} refuses a blank RequestId with 400", async () => {
  const r = await send("GET", `/loan-quotes/${SEED_ID}?RequestId=%20`);
  assert.equal(r.status, 400);
  assert.deepEqual(r.json.Errors, ["RequestId must be text that isn't blank."]);
});

test("GET /loan-quotes/{id} answers 404 for an unknown Id", async () => {
  const r = await send("GET", "/loan-quotes/no-such-id");
  assert.equal(r.status, 404);
  assert.deepEqual(r.json.Errors, ["No quote has the Id no-such-id."]);
});

test("POST /loan-quotes creates a quote with 201 and a Location", async () => {
  const r = await send("POST", "/loan-quotes", { RequestId: "make-1", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 });
  assert.equal(r.status, 201);
  assert.match(r.headers.get("location"), /^\/loan-quotes\/.+/);
  assert.equal(r.json.RequestId, "make-1");
  assert.equal(r.json.Status, "Open");
  assert.equal(r.json.MonthlyPayment, 860.66);
  assert.equal(r.json.TotalPaid, 10327.92);
});

test("the quote from POST can be read back with GET", async () => {
  const created = await send("POST", "/loan-quotes", { Amount: 5000, AnnualRate: 0.05, TermMonths: 24 });
  const id = created.json.Id;
  const read = await send("GET", `/loan-quotes/${id}`);
  assert.equal(read.status, 200);
  assert.equal(read.json.Id, id);
  assert.equal(read.json.Amount, 5000);
});

test("POST /loan-quotes refuses a body that is not JSON with 415", async () => {
  const r = await send("POST", "/loan-quotes", "Amount=1", "text/plain");
  assert.equal(r.status, 415);
});

test("POST /loan-quotes refuses broken JSON with 400", async () => {
  const r = await send("POST", "/loan-quotes", "{ broken");
  assert.equal(r.status, 400);
  assert.deepEqual(r.json.Errors, ["The body must be valid JSON."]);
});

test("POST /loan-quotes refuses a JSON array with 400", async () => {
  const r = await send("POST", "/loan-quotes", [1, 2]);
  assert.equal(r.status, 400);
  assert.deepEqual(r.json.Errors, ["The body must be a JSON object."]);
});

test("POST /loan-quotes reports a missing term with 400", async () => {
  const r = await send("POST", "/loan-quotes", { Amount: 1000, AnnualRate: 0.05 });
  assert.equal(r.status, 400);
  assert.deepEqual(r.json.Errors, ["TermMonths is required."]);
});

test("POST /loan-quotes reports a term that is not a whole number", async () => {
  const r = await send("POST", "/loan-quotes", { Amount: 1000, AnnualRate: 0.05, TermMonths: 1.5 });
  assert.equal(r.status, 400);
  assert.ok(r.json.Errors.includes("TermMonths must be a whole number."));
});

test("POST /loan-quotes reports every rule that fails", async () => {
  const r = await send("POST", "/loan-quotes", { RequestId: "bad-1", Amount: 0, AnnualRate: 2, TermMonths: 1000 });
  assert.equal(r.status, 400);
  assert.equal(r.json.RequestId, "bad-1");
  assert.ok(r.json.Errors.includes("Amount must be greater than 0."));
  assert.ok(r.json.Errors.includes("AnnualRate must be between 0 and 1."));
  assert.ok(r.json.Errors.includes("TermMonths must be between 1 and 600."));
});

test("POST /loan-quotes refuses a blank RequestId with 400", async () => {
  const r = await send("POST", "/loan-quotes", { RequestId: "  ", Amount: 1000, AnnualRate: 0.05, TermMonths: 12 });
  assert.equal(r.status, 400);
  assert.deepEqual(r.json.Errors, ["RequestId must be text that isn't blank."]);
});

test("GET /openapi.json serves the description as JSON", async () => {
  const r = await send("GET", "/openapi.json");
  assert.equal(r.status, 200);
  assert.equal(r.json.openapi, "3.1.0");
  for (const path of ["/ping", "/test", "/test/{requestId}", "/loan-quotes", "/loan-quotes/{id}"]) {
    assert.ok(r.json.paths[path], `missing ${path}`);
  }
});

test("GET /docs serves the Swagger page for this API", async () => {
  const r = await send("GET", "/docs/");
  assert.equal(r.status, 200);
  assert.match(r.type, /text\/html/);
  assert.match(r.text, /swagger/i);
  assert.doesNotMatch(r.text, /petstore/i);
});

test("the deployed host still answers /ping", async () => {
  const r = await send("GET", "/ping");
  assert.equal(r.status, 200);
  assert.match(r.text, /Loan Calculator is online/);
});
```

### `openapi.yaml`

```javascript
openapi: 3.1.0
info:
  title: Loan Calculator
  version: "1.0"
  description: Quotes for loans. Each quote has an Id, and you use that Id in its address.
paths:
  /ping:
    get:
      summary: Check that the calculator is online
      responses:
        "200":
          description: One line of text with the time and the name of the API.
          content:
            text/plain:
              schema:
                type: string
                example: "2026-12-29T13:00:00Z - Loan Calculator is online"
  /test:
    post:
      summary: Send a RequestId in a JSON body and get it back
      requestBody:
        required: true
        content:
          application/json:
            schema:
              $ref: "#/components/schemas/RequestBase"
            example:
              RequestId: "123ABC"
      responses:
        "200":
          description: The same RequestId, as a successful answer.
          content:
            application/json:
              schema:
                $ref: "#/components/schemas/ResponseBase"
              example:
                RequestId: "123ABC"
                Success: true
                Errors: []
        "400":
          description: The body isn't a JSON object, or the RequestId is missing.
          content:
            application/json:
              schema:
                $ref: "#/components/schemas/ResponseBase"
        "415":
          description: The Content-Type isn't application/json.
          content:
            application/json:
              schema:
                $ref: "#/components/schemas/ResponseBase"
  /test/{requestId}:
    get:
      summary: Send a RequestId in the address and get it back
      parameters:
        - name: requestId
          in: path
          required: true
          schema:
            type: string
          example: "123ABC"
      responses:
        "200":
          description: The same RequestId, as a successful answer.
          content:
            application/json:
              schema:
                $ref: "#/components/schemas/ResponseBase"
        "400":
          description: The RequestId is blank.
          content:
            application/json:
              schema:
                $ref: "#/components/schemas/ResponseBase"
  /loan-quotes:
    post:
      summary: Create a loan quote
      requestBody:
        required: true
        content:
          application/json:
            schema:
              $ref: "#/components/schemas/LoanRequest"
            example:
              RequestId: "123ABC"
              Amount: 10000
              AnnualRate: 0.06
              TermMonths: 12
      responses:
        "201":
          description: The new quote. Location names its address.
          headers:
            Location:
              description: The address of the new quote.
              schema:
                type: string
          content:
            application/json:
              schema:
                $ref: "#/components/schemas/Quote"
              example:
                RequestId: "123ABC"
                Success: true
                Errors: []
                Id: "7c9e6679-7425-40de-944b-e07fc1f90ae7"
                Amount: 10000
                AnnualRate: 0.06
                TermMonths: 12
                MonthlyPayment: 860.66
                Status: "Open"
                TotalPaid: 10327.92
        "400":
          description: A loan term is missing or outside its limits. Each problem is listed in Errors.
          content:
            application/json:
              schema:
                $ref: "#/components/schemas/ResponseBase"
        "415":
          description: The Content-Type isn't application/json.
          content:
            application/json:
              schema:
                $ref: "#/components/schemas/ResponseBase"
  /loan-quotes/{id}:
    get:
      summary: Read one loan quote
      parameters:
        - name: id
          in: path
          required: true
          schema:
            type: string
          example: "7c9e6679-7425-40de-944b-e07fc1f90ae7"
        - name: RequestId
          in: query
          required: false
          schema:
            type: string
      responses:
        "200":
          description: The quote.
          content:
            application/json:
              schema:
                $ref: "#/components/schemas/Quote"
        "400":
          description: The RequestId in the query string is blank.
          content:
            application/json:
              schema:
                $ref: "#/components/schemas/ResponseBase"
        "404":
          description: No quote has that Id.
          content:
            application/json:
              schema:
                $ref: "#/components/schemas/ResponseBase"
components:
  schemas:
    RequestBase:
      type: object
      properties:
        RequestId:
          type: string
          description: A value the caller chooses. The server sends it back unchanged.
    ResponseBase:
      type: object
      required: [Success, Errors]
      properties:
        RequestId:
          type: string
        Success:
          type: boolean
        Errors:
          type: array
          items:
            type: string
    LoanRequest:
      type: object
      required: [Amount, AnnualRate, TermMonths]
      properties:
        RequestId:
          type: string
        Amount:
          type: number
          description: Greater than 0 and at most 10,000,000.
        AnnualRate:
          type: number
          description: From 0 to 1.
        TermMonths:
          type: integer
          description: From 1 to 600.
    Quote:
      type: object
      required: [Success, Errors, Id, Amount, AnnualRate, TermMonths, MonthlyPayment, Status, TotalPaid]
      properties:
        RequestId:
          type: string
        Success:
          type: boolean
        Errors:
          type: array
          items:
            type: string
        Id:
          type: string
        Amount:
          type: number
        AnnualRate:
          type: number
        TermMonths:
          type: integer
        MonthlyPayment:
          type: number
          description: Rounded to cents.
        Status:
          type: string
          enum: [Open, Accepted]
        TotalPaid:
          type: number
          description: MonthlyPayment times TermMonths, rounded to cents.
```

~~~
