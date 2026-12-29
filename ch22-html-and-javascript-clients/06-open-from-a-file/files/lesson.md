# Complete Files for Open the Page from a File

Copy the files below into your project. They are complete, so each one replaces the copy you have from an earlier step. Each host has its own folder, and its files are named from that folder.

### `main.js`

```javascript
// Remove the status line from the default page, so only this step's controls show.
document.getElementById("status")?.remove();

// The page was opened from a file, so its address starts with file:. A relative address such as /loan-quotes would
// point at the computer's files, so the calls below use the host's full address.
const host = "http://localhost:5000";

const note = document.createElement("p");
note.textContent = `This page was opened from ${location.protocol}, and it calls the host at ${host}.`;
document.body.append(note);

// A small form for the loan, and a place to show the answer or the errors.
const form = document.createElement("form");
form.innerHTML = `
  <label>Amount <input name="amount" type="number" value="10000"></label>
  <label>Annual rate <input name="rate" type="number" step="0.001" value="0.06"></label>
  <label>Term in months <input name="term" type="number" value="12"></label>
  <button type="submit">Create the quote</button>
`;
const answer = document.createElement("div");
document.body.append(form, answer);

form.addEventListener("submit", async (event) => {
  event.preventDefault();
  const body = {
    RequestId: crypto.randomUUID(),
    Amount: Number(form.amount.value),
    AnnualRate: Number(form.rate.value),
    TermMonths: Number(form.term.value),
  };
  const response = await fetch(`${host}/loan-quotes`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body),
  });
  const text = await response.text();
  answer.replaceChildren();
  if (response.status === 201) {
    // The link opens the quote in the learner's browser, because this page's window stays on its own files.
    const location = new URL(response.headers.get("Location"), host).href;
    answer.textContent = `The host answered ${response.status}. Location: `;
    const link = document.createElement("a");
    link.href = location;
    link.textContent = location;
    answer.append(link);
    return;
  }
  let errors = [`The host answered ${response.status}.`];
  try {
    const parsed = JSON.parse(text);
    if (Array.isArray(parsed.Errors) && parsed.Errors.length > 0) errors = parsed.Errors;
  } catch {
    // The answer was not JSON, so the status line above is all there is to show.
  }
  const list = document.createElement("ul");
  for (const message of errors) {
    const item = document.createElement("li");
    item.textContent = message;
    list.append(item);
  }
  answer.append(list);
});
```

### `express/openapi.yaml`

```yaml
openapi: 3.1.0
info:
  title: Loan Calculator
  version: "1.0"
  description: Quotes for loans. Each quote has an Id, and you use that Id in its address.
paths:
  /loan-quotes/{quoteId}:
    get:
      summary: Read one loan quote
      parameters:
        - name: quoteId
          in: path
          required: true
          description: The Id the server gave the quote.
          schema:
            type: string
      responses:
        "200":
          description: The quote.
          content:
            application/json:
              schema:
                $ref: "#/components/schemas/QuoteAnswer"
              example:
                RequestId: null
                Success: true
                Errors: []
                Id: 7c9e6679-7425-40de-944b-e07fc1f90ae7
                Amount: 10000
                AnnualRate: 0.06
                TermMonths: 12
                MonthlyPayment: 860.66
                TotalPaid: 10327.92
                Status: Open
        "404":
          description: No quote has that Id.
          content:
            application/json:
              schema:
                $ref: "#/components/schemas/ErrorAnswer"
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
              RequestId: lesson-1
              Amount: 10000
              AnnualRate: 0.06
              TermMonths: 12
      responses:
        "201":
          description: The quote was created. The Location header holds its address.
          content:
            application/json:
              schema:
                $ref: "#/components/schemas/QuoteAnswer"
              example:
                RequestId: lesson-1
                Success: true
                Errors: []
                Id: 7c9e6679-7425-40de-944b-e07fc1f90ae7
                Amount: 10000
                AnnualRate: 0.06
                TermMonths: 12
                MonthlyPayment: 860.66
                TotalPaid: 10327.92
                Status: Open
        "400":
          description: A term is missing or has the wrong type.
          content:
            application/json:
              schema:
                $ref: "#/components/schemas/ErrorAnswer"
        "422":
          description: The terms are well formed, but a rule rejects them.
          content:
            application/json:
              schema:
                $ref: "#/components/schemas/ErrorAnswer"
components:
  schemas:
    QuoteAnswer:
      type: object
      required: [RequestId, Success, Errors, Id, Amount, AnnualRate, TermMonths, MonthlyPayment, TotalPaid, Status]
      properties:
        RequestId:
          type: ["string", "null"]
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
        TotalPaid:
          type: number
        Status:
          type: string
          enum: [Open, Accepted]
    LoanRequest:
      type: object
      required: [RequestId, Amount, AnnualRate, TermMonths]
      properties:
        RequestId:
          type: string
        Amount:
          type: number
        AnnualRate:
          type: number
        TermMonths:
          type: integer
    ErrorAnswer:
      type: object
      required: [RequestId, Success, Errors]
      properties:
        RequestId:
          type: ["string", "null"]
        Success:
          type: boolean
          const: false
        Errors:
          type: array
          items:
            type: string
```

### `express/server.js`

```javascript
// The Express host for the loan calculator. This step reads its address from the environment, so it can run on a real server.
// Start it from your project folder with `node server.js`.
// It listens on http://localhost:5000.
import { readFileSync } from "node:fs";
import { fileURLToPath } from "node:url";
import express from "express";
import swaggerUi from "swagger-ui-express";
import { parse } from "yaml";
import { monthlyPayment } from "./loancalculator/payment.js";
import { validateTerms } from "./loancalculator/validation.js";
import { findQuote, addQuote } from "./store.js";

const app = express();

// A page opened from a file calls this host from another origin, so the host says which methods and headers it accepts.
// Browsers ask first with an OPTIONS request, and this answers it.
app.use((req, res, next) => {
  res.set("Access-Control-Allow-Origin", "*");
  res.set("Access-Control-Allow-Methods", "GET, POST, OPTIONS");
  res.set("Access-Control-Allow-Headers", "Content-Type");
  if (req.method === "OPTIONS") return res.sendStatus(204);
  next();
});

// The description, written by hand in openapi.yaml. It is served as JSON at /openapi.json.
const openapiDocument = parse(readFileSync(new URL("./openapi.yaml", import.meta.url), "utf8"));
app.get("/openapi.json", (req, res) => res.json(openapiDocument));

// The Swagger UI page reads the description and shows it. Each address a browser might use gets the page.
app.get(["/docs", "/docs/", "/docs/index.html"], swaggerUi.setup(openapiDocument));
app.use("/docs", swaggerUi.serve, swaggerUi.setup(openapiDocument));

// Read every body as text, so the checks can run before any parsing.
app.use(express.text({ type: () => true, limit: "1mb" }));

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

// The page in the static folder: index.html at / and its scripts under /static.
app.use("/static", express.static(fileURLToPath(new URL("./static", import.meta.url))));
app.get("/", (req, res) => {
  res.sendFile("index.html", { root: fileURLToPath(new URL("./static", import.meta.url)) });
});

app.get("/ping", (req, res) => {
  const stamp = new Date().toISOString().replace(/\.\d{3}Z$/, "Z");
  res.type("text/plain").send(`${stamp} - Loan Calculator is online`);
});

// The one answer both Test endpoints give: the same RequestId, back as a successful response.
function testAnswer(res, requestId) {
  if (typeof requestId !== "string" || requestId.trim() === "") {
    return rejected(res, 400, null, ["RequestId is required."]);
  }
  res.json({ RequestId: requestId, Success: true, Errors: [] });
}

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
  if (body === null || typeof body !== "object" || Array.isArray(body)) {
    return rejected(res, 400, null, ["The body must be a JSON object."]);
  }
  return testAnswer(res, body.RequestId);
});

app.get("/test/:requestId", (req, res) => testAnswer(res, req.params.requestId));

// Adds TotalPaid, the monthly payment times the number of months. Every answer about a quote has it from now on.
function withTotal(quote) {
  return { ...quote, TotalPaid: Math.round(quote.MonthlyPayment * quote.TermMonths * 100) / 100 };
}

// Builds the envelope: RequestId, Success and Errors come first, then the answer's own fields.
function answer(requestId, data) {
  return { RequestId: requestId, Success: true, Errors: [], ...data };
}

// Reads one quote by the Id in its address. A quote that isn't there gets 404 with the same envelope.
app.get("/loan-quotes/:quoteId", (req, res) => {
  const quote = findQuote(req.params.quoteId);
  if (quote === null) {
    return rejected(res, 404, null, ["No quote has that Id."]);
  }
  res.json(answer(null, withTotal(quote)));
});

// Reads a JSON object with a RequestId. Returns the object, or null after it has written the error answer.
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
  if (typeof body.RequestId !== "string" || body.RequestId.trim() === "") {
    rejected(res, 400, null, ["RequestId is required."]);
    return null;
  }
  return body;
}

// Checks that each loan term is present and is a number. Each missing or wrong term adds its message.
function checkTerms(body) {
  const errors = [];
  for (const name of ["Amount", "AnnualRate", "TermMonths"]) {
    if (!(name in body)) errors.push(`${name} is required.`);
    else if (typeof body[name] !== "number") errors.push(`${name} must be a number.`);
    else if (name === "TermMonths" && !Number.isInteger(body[name])) errors.push("TermMonths must be a whole number.");
  }
  return errors;
}

// Creates a quote. Bad JSON or missing terms get 400, and terms that break a loan rule get 422.
app.post("/loan-quotes", (req, res) => {
  const body = readBody(req, res);
  if (body === null) return;
  const requestId = body.RequestId;
  let errors = checkTerms(body);
  if (errors.length > 0) return rejected(res, 400, requestId, errors);
  errors = validateTerms(body.Amount, body.AnnualRate, body.TermMonths);
  if (errors.length > 0) return rejected(res, 422, requestId, errors);
  const payment = Number(monthlyPayment(body.Amount, body.AnnualRate, body.TermMonths).toString());
  const quote = addQuote(body.Amount, body.AnnualRate, body.TermMonths, payment);
  res.status(201).set("Location", `/loan-quotes/${quote.Id}`).json(answer(requestId, withTotal(quote)));
});

// A real server sets PORT and HOST. Without them, the host listens on http://localhost:5000, as in the lessons.
const port = Number(process.env.PORT ?? 5000);
const host = process.env.HOST ?? "localhost";
app.listen(port, host, () => {
  console.log(`Now listening on http://${host}:${port}`);
});
```

### `express/static/index.html`

```html
<!DOCTYPE html>
<html lang="en">
<head>
  <meta charset="utf-8">
  <title>Loan Calculator</title>
  <style>
    body { font-family: system-ui, -apple-system, "Segoe UI", sans-serif; max-width: 42rem; margin: 2.5rem auto; padding: 0 1.25rem; color: #1f2933; background: #f5f7fa; line-height: 1.5; }
    h1 { font-size: 1.75rem; margin: 0 0 1rem; }
    #status { background: #ffffff; border: 1px solid #d9e2ec; border-radius: 6px; padding: 1rem 1.25rem; }
    form { display: flex; flex-direction: column; gap: 1rem; max-width: 22rem; margin: 1.5rem 0; }
    label { display: flex; flex-direction: column; gap: 0.35rem; font-weight: 600; font-size: 0.95rem; }
    input { box-sizing: border-box; width: 100%; padding: 0.55rem 0.7rem; font: inherit; font-weight: 400; color: #1f2933; background: #ffffff; border: 1px solid #bcccdc; border-radius: 4px; }
    input:focus { outline: 2px solid #3b82f6; outline-offset: 1px; }
    button { align-self: flex-start; padding: 0.6rem 1.1rem; font: inherit; font-weight: 600; color: #ffffff; background: #1f5fbf; border: 0; border-radius: 4px; cursor: pointer; }
    button:hover { background: #184b99; }
    ul { padding-left: 1.25rem; }
    li { margin: 0.25rem 0; }
  </style>
</head>
<body>
  <h1>Loan Calculator</h1>
  <p id="status">The page is loaded. Your script has not run yet.</p>
  <script src="/static/main.js"></script>
</body>
</html>
```

### `express/store.js`

```javascript
// The in-memory store for loan quotes. It lives as long as the server process does.
import { randomUUID } from "node:crypto";

// The quote that is here when the server starts. The lessons use its Id, so each request has a quote to work on.
const SEED_ID = "7c9e6679-7425-40de-944b-e07fc1f90ae7";
// Twenty-four more quotes, generated from fixed terms, so a list has enough quotes to page through.
const quotes = new Map([
  ["7c9e6679-7425-40de-944b-e07fc1f90ae7", { Id: "7c9e6679-7425-40de-944b-e07fc1f90ae7", Amount: 10000, AnnualRate: 0.06, TermMonths: 12, MonthlyPayment: 860.66, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000001", { Id: "00000000-0000-4000-8000-000000000001", Amount: 5000, AnnualRate: 0.03, TermMonths: 12, MonthlyPayment: 423.47, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000002", { Id: "00000000-0000-4000-8000-000000000002", Amount: 7500, AnnualRate: 0.035, TermMonths: 24, MonthlyPayment: 324.02, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000003", { Id: "00000000-0000-4000-8000-000000000003", Amount: 10000, AnnualRate: 0.04, TermMonths: 36, MonthlyPayment: 295.24, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000004", { Id: "00000000-0000-4000-8000-000000000004", Amount: 12500, AnnualRate: 0.045, TermMonths: 48, MonthlyPayment: 285.04, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000005", { Id: "00000000-0000-4000-8000-000000000005", Amount: 15000, AnnualRate: 0.05, TermMonths: 60, MonthlyPayment: 283.07, Status: "Accepted" }],
  ["00000000-0000-4000-8000-000000000006", { Id: "00000000-0000-4000-8000-000000000006", Amount: 17500, AnnualRate: 0.055, TermMonths: 12, MonthlyPayment: 1502.14, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000007", { Id: "00000000-0000-4000-8000-000000000007", Amount: 20000, AnnualRate: 0.06, TermMonths: 24, MonthlyPayment: 886.41, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000008", { Id: "00000000-0000-4000-8000-000000000008", Amount: 22500, AnnualRate: 0.065, TermMonths: 36, MonthlyPayment: 689.6, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000009", { Id: "00000000-0000-4000-8000-000000000009", Amount: 25000, AnnualRate: 0.03, TermMonths: 48, MonthlyPayment: 553.36, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000010", { Id: "00000000-0000-4000-8000-000000000010", Amount: 27500, AnnualRate: 0.035, TermMonths: 60, MonthlyPayment: 500.27, Status: "Accepted" }],
  ["00000000-0000-4000-8000-000000000011", { Id: "00000000-0000-4000-8000-000000000011", Amount: 30000, AnnualRate: 0.04, TermMonths: 12, MonthlyPayment: 2554.5, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000012", { Id: "00000000-0000-4000-8000-000000000012", Amount: 32500, AnnualRate: 0.045, TermMonths: 24, MonthlyPayment: 1418.55, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000013", { Id: "00000000-0000-4000-8000-000000000013", Amount: 35000, AnnualRate: 0.05, TermMonths: 36, MonthlyPayment: 1048.98, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000014", { Id: "00000000-0000-4000-8000-000000000014", Amount: 37500, AnnualRate: 0.055, TermMonths: 48, MonthlyPayment: 872.12, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000015", { Id: "00000000-0000-4000-8000-000000000015", Amount: 40000, AnnualRate: 0.06, TermMonths: 60, MonthlyPayment: 773.31, Status: "Accepted" }],
  ["00000000-0000-4000-8000-000000000016", { Id: "00000000-0000-4000-8000-000000000016", Amount: 42500, AnnualRate: 0.065, TermMonths: 12, MonthlyPayment: 3667.6, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000017", { Id: "00000000-0000-4000-8000-000000000017", Amount: 45000, AnnualRate: 0.03, TermMonths: 24, MonthlyPayment: 1934.15, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000018", { Id: "00000000-0000-4000-8000-000000000018", Amount: 47500, AnnualRate: 0.035, TermMonths: 36, MonthlyPayment: 1391.85, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000019", { Id: "00000000-0000-4000-8000-000000000019", Amount: 50000, AnnualRate: 0.04, TermMonths: 48, MonthlyPayment: 1128.95, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000020", { Id: "00000000-0000-4000-8000-000000000020", Amount: 52500, AnnualRate: 0.045, TermMonths: 60, MonthlyPayment: 978.76, Status: "Accepted" }],
  ["00000000-0000-4000-8000-000000000021", { Id: "00000000-0000-4000-8000-000000000021", Amount: 55000, AnnualRate: 0.05, TermMonths: 12, MonthlyPayment: 4708.41, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000022", { Id: "00000000-0000-4000-8000-000000000022", Amount: 57500, AnnualRate: 0.055, TermMonths: 24, MonthlyPayment: 2535.5, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000023", { Id: "00000000-0000-4000-8000-000000000023", Amount: 60000, AnnualRate: 0.06, TermMonths: 36, MonthlyPayment: 1825.32, Status: "Open" }],
  ["00000000-0000-4000-8000-000000000024", { Id: "00000000-0000-4000-8000-000000000024", Amount: 62500, AnnualRate: 0.065, TermMonths: 48, MonthlyPayment: 1482.18, Status: "Open" }],
]);
const acceptances = new Map([
  ["00000000-0000-4000-8000-000000000005", "2026-11-30T15:00:00Z"],
  ["00000000-0000-4000-8000-000000000010", "2026-11-30T15:00:00Z"],
  ["00000000-0000-4000-8000-000000000015", "2026-11-30T15:00:00Z"],
  ["00000000-0000-4000-8000-000000000020", "2026-11-30T15:00:00Z"],
]);

export function allQuotes() {
  // Sorted by Id, so every request sees the same order. A page is only meaningful if the order is fixed.
  return [...quotes.values()].sort((a, b) => (a.Id < b.Id ? -1 : a.Id > b.Id ? 1 : 0));
}

export function findQuote(quoteId) {
  return quotes.get(quoteId) ?? null;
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

export function replaceQuote(quoteId, amount, annualRate, termMonths, payment) {
  const existing = quotes.get(quoteId);
  if (existing === undefined) return null;
  const updated = { ...existing, Amount: amount, AnnualRate: annualRate, TermMonths: termMonths, MonthlyPayment: payment };
  quotes.set(quoteId, updated);
  return updated;
}

export function removeQuote(quoteId) {
  acceptances.delete(quoteId);
  return quotes.delete(quoteId);
}

export function acceptQuote(quoteId, stamp) {
  quotes.set(quoteId, { ...quotes.get(quoteId), Status: "Accepted" });
  acceptances.set(quoteId, stamp);
}

export function acceptedAt(quoteId) {
  return acceptances.get(quoteId) ?? null;
}
```

### `fastapi/ch15_reference_server/__init__.py`

```python

```

### `fastapi/ch15_reference_server/app.py`

```python
"""The FastAPI host for the loan calculator. This step reads the address from the environment, for a real server.

Start it from your project folder with `python -m ch15_reference_server.app`.
It listens on http://localhost:5000.
"""
import json
import os
from datetime import datetime, timezone

import uvicorn
from fastapi import FastAPI, Request
from fastapi.openapi.docs import get_swagger_ui_html
from fastapi.openapi.utils import get_openapi
from fastapi.responses import FileResponse, JSONResponse, PlainTextResponse
from fastapi.middleware.cors import CORSMiddleware
from fastapi.staticfiles import StaticFiles
from pydantic import BaseModel, StrictFloat, StrictInt, ValidationError

from ch15_reference_server import store
from loancalculator.payment import monthly_payment
from loancalculator.validation import validate_terms

# The title, version and description become the top of the page at /docs. redirect_slashes stays off, so /test/ is not sent on to /test.
app = FastAPI(title="Loan Calculator", version="1.0", description="Quotes for loans. Each quote has an Id, and you use that Id in its address.", redirect_slashes=False)

# The page in the static folder: index.html at / and its scripts under /static.
STATIC_DIR = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "static")
app.mount("/static", StaticFiles(directory=STATIC_DIR), name="static")

# A page opened from a file calls this host from another origin. These are the methods and headers the host accepts.
app.add_middleware(CORSMiddleware, allow_origins=["*"], allow_methods=["GET", "POST", "OPTIONS"], allow_headers=["Content-Type"])


# The example quote, as the read-one and create answers show it. The description uses it for the 200 and 201 answers.
QUOTE_EXAMPLE = {"RequestId": None, "Success": True, "Errors": [], "Id": "7c9e6679-7425-40de-944b-e07fc1f90ae7", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12, "MonthlyPayment": 860.66, "TotalPaid": 10327.92, "Status": "Open"}

# The example body for a create. FastAPI can't read it from the code, because the route takes the raw request, so it comes from openapi_extra.
CREATE_EXAMPLE = {"RequestId": "lesson-1", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}
CREATE_DOCS = {
    "status_code": 201,
    "responses": {201: {"description": "The quote was created. The Location header holds its address.", "content": {"application/json": {"example": QUOTE_EXAMPLE}}}},
    "openapi_extra": {"requestBody": {"required": True, "content": {"application/json": {"example": CREATE_EXAMPLE}}}},
}

# What the description says a read-one answer can be.
QUOTE_RESPONSES = {
    200: {"description": "The quote.", "content": {"application/json": {"example": QUOTE_EXAMPLE}}},
    404: {"description": "No quote has that Id."},
}

# The page describes only the routes this step covers. Other routes join the page in a later lesson.
DOCUMENTED_ROUTES = {"/loan-quotes/{quote_id}": ["get"], "/loan-quotes": ["post"]}


def documented_only():
    if app.openapi_schema:
        return app.openapi_schema
    schema = get_openapi(title=app.title, version=app.version, description=app.description, routes=app.routes)
    schema["paths"] = {
        path: {method: operation for method, operation in methods.items() if method in DOCUMENTED_ROUTES[path]}
        for path, methods in schema["paths"].items()
        if path in DOCUMENTED_ROUTES
    }
    app.openapi_schema = schema
    return schema


app.openapi = documented_only


# FastAPI serves its Swagger UI page at /docs. With redirect_slashes off, /docs/ and /docs/index.html need their own answer, so they get the same page.
@app.get("/docs/", include_in_schema=False)
@app.get("/docs/index.html", include_in_schema=False)
def docs_with_slash():
    return get_swagger_ui_html(openapi_url="/openapi.json", title="Loan Calculator")


def is_json(request: Request) -> bool:
    return request.headers.get("content-type", "").lower().startswith("application/json")


def rejected(status: int, request_id, errors: list) -> JSONResponse:
    body = {}
    if request_id is not None:
        body["RequestId"] = request_id
    body["Success"] = False
    body["Errors"] = errors
    return JSONResponse(body, status_code=status)


@app.get("/")
def index():
    return FileResponse(os.path.join(STATIC_DIR, "index.html"), media_type="text/html")


@app.get("/ping")
def ping():
    stamp = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    return PlainTextResponse(f"{stamp} - Loan Calculator is online")


# The one answer both Test endpoints give: the same RequestId, back as a successful response.
def echo_answer(request_id):
    if not (isinstance(request_id, str) and request_id.strip()):
        return rejected(400, None, ["RequestId is required."])
    return JSONResponse({"RequestId": request_id, "Success": True, "Errors": []})


# The body is read by hand, so a body that isn't JSON gets the contract's 415 and 400 answers, not FastAPI's own 422.
@app.post("/test")
async def test(request: Request):
    if not is_json(request):
        return rejected(415, None, ["The Content-Type must be application/json."])
    try:
        body = json.loads(await request.body())
    except ValueError:
        return rejected(400, None, ["The body must be valid JSON."])
    if not isinstance(body, dict):
        return rejected(400, None, ["The body must be a JSON object."])
    return echo_answer(body.get("RequestId"))


@app.get("/test/{request_id}")
def test_by_url(request_id: str):
    return echo_answer(request_id)


# Adds TotalPaid, the monthly payment times the number of months. Every answer about a quote has it from now on.
def with_total(quote: dict) -> dict:
    return {**quote, "TotalPaid": round(quote["MonthlyPayment"] * quote["TermMonths"], 2)}


# Builds the envelope: RequestId, Success and Errors come first, then the answer's own fields.
def answer(request_id, data: dict) -> dict:
    return {"RequestId": request_id, "Success": True, "Errors": [], **data}


# Reads one quote by the Id in its address. A quote that isn't there gets 404 with the same envelope.
@app.get("/loan-quotes/{quote_id}", summary="Read one loan quote", responses=QUOTE_RESPONSES)
def read_quote(quote_id: str):
    quote = store.find(quote_id)
    if quote is None:
        return rejected(404, None, ["No quote has that Id."])
    return JSONResponse(answer(None, with_total(quote)))


# The shape of a create body. StrictInt and StrictFloat refuse a number written as text, such as "10000".
class LoanRequest(BaseModel):
    RequestId: str
    Amount: StrictInt | StrictFloat
    AnnualRate: StrictInt | StrictFloat
    TermMonths: StrictInt


# Finds the RequestId in a body that may be broken, so the error answer can still echo it. Returns None when there isn't one.
def request_id_of(raw: bytes):
    try:
        body = json.loads(raw)
    except ValueError:
        return None
    if isinstance(body, dict) and isinstance(body.get("RequestId"), str) and body["RequestId"].strip():
        return body["RequestId"]
    return None


# Turns FastAPI's type errors into the contract's messages. Each message says what to fix.
def contract_messages(error: ValidationError) -> list[str]:
    messages = []
    for item in error.errors():
        field = str(item["loc"][0]) if item["loc"] else ""
        if item["type"] == "json_invalid":
            return ["The body must be valid JSON."]
        if not field:
            return ["The body must be a JSON object."]
        if field == "RequestId":
            messages.append("RequestId is required.")
        elif item["type"] == "missing":
            messages.append(f"{field} is required.")
        elif field == "TermMonths" and isinstance(item["input"], (int, float)) and not isinstance(item["input"], bool):
            messages.append("TermMonths must be a whole number.")
        else:
            messages.append(f"{field} must be a number.")
    return list(dict.fromkeys(messages))


# Creates a quote. A bad body gets 415 or 400, and terms that break a loan rule get 422.
@app.post("/loan-quotes", **CREATE_DOCS)
async def create_quote(request: Request):
    raw = await request.body()
    if not is_json(request):
        return rejected(415, None, ["The Content-Type must be application/json."])
    try:
        loan = LoanRequest.model_validate_json(raw)
    except ValidationError as error:
        return rejected(400, request_id_of(raw), contract_messages(error))
    if loan.RequestId.strip() == "":
        return rejected(400, None, ["RequestId is required."])
    errors = validate_terms(loan.Amount, loan.AnnualRate, loan.TermMonths)
    if errors:
        return rejected(422, loan.RequestId, errors)
    payment = float(monthly_payment(loan.Amount, loan.AnnualRate, loan.TermMonths))
    quote = store.add(loan.Amount, loan.AnnualRate, loan.TermMonths, payment)
    headers = {"Location": f"/loan-quotes/{quote['Id']}"}
    return JSONResponse(answer(loan.RequestId, with_total(quote)), status_code=201, headers=headers)


# A real server sets PORT and HOST. Without them, the host listens on http://localhost:5000, as in the lessons.
if __name__ == "__main__":
    uvicorn.run(app, host=os.environ.get("HOST", "localhost"), port=int(os.environ.get("PORT", "5000")))
```

### `fastapi/ch15_reference_server/store.py`

```python
"""The in-memory store for loan quotes. It lives as long as the server process does."""
import uuid

# The quote that is here when the server starts. The lessons use its Id, so each request has a quote to work on.
SEED_ID = "7c9e6679-7425-40de-944b-e07fc1f90ae7"
# Twenty-four more quotes, generated from fixed terms, so a list has enough quotes to page through.
_quotes: dict[str, dict] = {
    "7c9e6679-7425-40de-944b-e07fc1f90ae7": {"Id": "7c9e6679-7425-40de-944b-e07fc1f90ae7", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12, "MonthlyPayment": 860.66, "Status": "Open"},
    "00000000-0000-4000-8000-000000000001": {"Id": "00000000-0000-4000-8000-000000000001", "Amount": 5000, "AnnualRate": 0.03, "TermMonths": 12, "MonthlyPayment": 423.47, "Status": "Open"},
    "00000000-0000-4000-8000-000000000002": {"Id": "00000000-0000-4000-8000-000000000002", "Amount": 7500, "AnnualRate": 0.035, "TermMonths": 24, "MonthlyPayment": 324.02, "Status": "Open"},
    "00000000-0000-4000-8000-000000000003": {"Id": "00000000-0000-4000-8000-000000000003", "Amount": 10000, "AnnualRate": 0.04, "TermMonths": 36, "MonthlyPayment": 295.24, "Status": "Open"},
    "00000000-0000-4000-8000-000000000004": {"Id": "00000000-0000-4000-8000-000000000004", "Amount": 12500, "AnnualRate": 0.045, "TermMonths": 48, "MonthlyPayment": 285.04, "Status": "Open"},
    "00000000-0000-4000-8000-000000000005": {"Id": "00000000-0000-4000-8000-000000000005", "Amount": 15000, "AnnualRate": 0.05, "TermMonths": 60, "MonthlyPayment": 283.07, "Status": "Accepted"},
    "00000000-0000-4000-8000-000000000006": {"Id": "00000000-0000-4000-8000-000000000006", "Amount": 17500, "AnnualRate": 0.055, "TermMonths": 12, "MonthlyPayment": 1502.14, "Status": "Open"},
    "00000000-0000-4000-8000-000000000007": {"Id": "00000000-0000-4000-8000-000000000007", "Amount": 20000, "AnnualRate": 0.06, "TermMonths": 24, "MonthlyPayment": 886.41, "Status": "Open"},
    "00000000-0000-4000-8000-000000000008": {"Id": "00000000-0000-4000-8000-000000000008", "Amount": 22500, "AnnualRate": 0.065, "TermMonths": 36, "MonthlyPayment": 689.6, "Status": "Open"},
    "00000000-0000-4000-8000-000000000009": {"Id": "00000000-0000-4000-8000-000000000009", "Amount": 25000, "AnnualRate": 0.03, "TermMonths": 48, "MonthlyPayment": 553.36, "Status": "Open"},
    "00000000-0000-4000-8000-000000000010": {"Id": "00000000-0000-4000-8000-000000000010", "Amount": 27500, "AnnualRate": 0.035, "TermMonths": 60, "MonthlyPayment": 500.27, "Status": "Accepted"},
    "00000000-0000-4000-8000-000000000011": {"Id": "00000000-0000-4000-8000-000000000011", "Amount": 30000, "AnnualRate": 0.04, "TermMonths": 12, "MonthlyPayment": 2554.5, "Status": "Open"},
    "00000000-0000-4000-8000-000000000012": {"Id": "00000000-0000-4000-8000-000000000012", "Amount": 32500, "AnnualRate": 0.045, "TermMonths": 24, "MonthlyPayment": 1418.55, "Status": "Open"},
    "00000000-0000-4000-8000-000000000013": {"Id": "00000000-0000-4000-8000-000000000013", "Amount": 35000, "AnnualRate": 0.05, "TermMonths": 36, "MonthlyPayment": 1048.98, "Status": "Open"},
    "00000000-0000-4000-8000-000000000014": {"Id": "00000000-0000-4000-8000-000000000014", "Amount": 37500, "AnnualRate": 0.055, "TermMonths": 48, "MonthlyPayment": 872.12, "Status": "Open"},
    "00000000-0000-4000-8000-000000000015": {"Id": "00000000-0000-4000-8000-000000000015", "Amount": 40000, "AnnualRate": 0.06, "TermMonths": 60, "MonthlyPayment": 773.31, "Status": "Accepted"},
    "00000000-0000-4000-8000-000000000016": {"Id": "00000000-0000-4000-8000-000000000016", "Amount": 42500, "AnnualRate": 0.065, "TermMonths": 12, "MonthlyPayment": 3667.6, "Status": "Open"},
    "00000000-0000-4000-8000-000000000017": {"Id": "00000000-0000-4000-8000-000000000017", "Amount": 45000, "AnnualRate": 0.03, "TermMonths": 24, "MonthlyPayment": 1934.15, "Status": "Open"},
    "00000000-0000-4000-8000-000000000018": {"Id": "00000000-0000-4000-8000-000000000018", "Amount": 47500, "AnnualRate": 0.035, "TermMonths": 36, "MonthlyPayment": 1391.85, "Status": "Open"},
    "00000000-0000-4000-8000-000000000019": {"Id": "00000000-0000-4000-8000-000000000019", "Amount": 50000, "AnnualRate": 0.04, "TermMonths": 48, "MonthlyPayment": 1128.95, "Status": "Open"},
    "00000000-0000-4000-8000-000000000020": {"Id": "00000000-0000-4000-8000-000000000020", "Amount": 52500, "AnnualRate": 0.045, "TermMonths": 60, "MonthlyPayment": 978.76, "Status": "Accepted"},
    "00000000-0000-4000-8000-000000000021": {"Id": "00000000-0000-4000-8000-000000000021", "Amount": 55000, "AnnualRate": 0.05, "TermMonths": 12, "MonthlyPayment": 4708.41, "Status": "Open"},
    "00000000-0000-4000-8000-000000000022": {"Id": "00000000-0000-4000-8000-000000000022", "Amount": 57500, "AnnualRate": 0.055, "TermMonths": 24, "MonthlyPayment": 2535.5, "Status": "Open"},
    "00000000-0000-4000-8000-000000000023": {"Id": "00000000-0000-4000-8000-000000000023", "Amount": 60000, "AnnualRate": 0.06, "TermMonths": 36, "MonthlyPayment": 1825.32, "Status": "Open"},
    "00000000-0000-4000-8000-000000000024": {"Id": "00000000-0000-4000-8000-000000000024", "Amount": 62500, "AnnualRate": 0.065, "TermMonths": 48, "MonthlyPayment": 1482.18, "Status": "Open"},
}
_acceptances: dict[str, str] = {
    "00000000-0000-4000-8000-000000000005": "2026-11-30T15:00:00Z",
    "00000000-0000-4000-8000-000000000010": "2026-11-30T15:00:00Z",
    "00000000-0000-4000-8000-000000000015": "2026-11-30T15:00:00Z",
    "00000000-0000-4000-8000-000000000020": "2026-11-30T15:00:00Z",
}


def all_quotes() -> list[dict]:
    # Sorted by Id, so every request sees the same order. A page is only meaningful if the order is fixed.
    return sorted(_quotes.values(), key=lambda quote: quote["Id"])


def find(quote_id: str) -> dict | None:
    return _quotes.get(quote_id)


def add(amount, annual_rate, term_months, payment: float) -> dict:
    quote_id = str(uuid.uuid4())
    quote = {
        "Id": quote_id,
        "Amount": amount,
        "AnnualRate": annual_rate,
        "TermMonths": term_months,
        "MonthlyPayment": payment,
        "Status": "Open",
    }
    _quotes[quote_id] = quote
    return quote


def replace(quote_id: str, amount, annual_rate, term_months, payment: float) -> dict | None:
    existing = _quotes.get(quote_id)
    if existing is None:
        return None
    updated = {**existing, "Amount": amount, "AnnualRate": annual_rate, "TermMonths": term_months, "MonthlyPayment": payment}
    _quotes[quote_id] = updated
    return updated


def remove(quote_id: str) -> bool:
    _acceptances.pop(quote_id, None)
    return _quotes.pop(quote_id, None) is not None


def accept(quote_id: str, accepted_at: str) -> None:
    _quotes[quote_id] = {**_quotes[quote_id], "Status": "Accepted"}
    _acceptances[quote_id] = accepted_at


def accepted_at(quote_id: str) -> str | None:
    return _acceptances.get(quote_id)
```

### `fastapi/static/index.html`

```html
<!DOCTYPE html>
<html lang="en">
<head>
  <meta charset="utf-8">
  <title>Loan Calculator</title>
  <style>
    body { font-family: system-ui, -apple-system, "Segoe UI", sans-serif; max-width: 42rem; margin: 2.5rem auto; padding: 0 1.25rem; color: #1f2933; background: #f5f7fa; line-height: 1.5; }
    h1 { font-size: 1.75rem; margin: 0 0 1rem; }
    #status { background: #ffffff; border: 1px solid #d9e2ec; border-radius: 6px; padding: 1rem 1.25rem; }
    form { display: flex; flex-direction: column; gap: 1rem; max-width: 22rem; margin: 1.5rem 0; }
    label { display: flex; flex-direction: column; gap: 0.35rem; font-weight: 600; font-size: 0.95rem; }
    input { box-sizing: border-box; width: 100%; padding: 0.55rem 0.7rem; font: inherit; font-weight: 400; color: #1f2933; background: #ffffff; border: 1px solid #bcccdc; border-radius: 4px; }
    input:focus { outline: 2px solid #3b82f6; outline-offset: 1px; }
    button { align-self: flex-start; padding: 0.6rem 1.1rem; font: inherit; font-weight: 600; color: #ffffff; background: #1f5fbf; border: 0; border-radius: 4px; cursor: pointer; }
    button:hover { background: #184b99; }
    ul { padding-left: 1.25rem; }
    li { margin: 0.25rem 0; }
  </style>
</head>
<body>
  <h1>Loan Calculator</h1>
  <p id="status">The page is loaded. Your script has not run yet.</p>
  <script src="/static/main.js"></script>
</body>
</html>
```

### `flask/ch15_reference_server/__init__.py`

```python

```

### `flask/ch15_reference_server/app.py`

```python
"""The Flask host for the loan calculator. This step reads the address from the environment, for a real server.

Start it from your project folder with `python -m ch15_reference_server.app`.
It listens on http://localhost:5000.
"""
import json
import os
from datetime import datetime, timezone

from flask import Flask, Response, redirect, request, send_from_directory
from flask_smorest import Api, Blueprint

from loancalculator.payment import monthly_payment
from loancalculator.validation import validate_terms

from ch15_reference_server import store

app = Flask(__name__, static_folder=None)

# The page in the static folder: index.html at / and its scripts under /static.
STATIC_DIR = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "static")


# A page opened from a file calls this host from another origin. Every answer says which methods and headers are accepted,
# and Flask's own answer to an OPTIONS request gets the same headers.
@app.after_request
def allow_page_from_file(response):
    response.headers["Access-Control-Allow-Origin"] = "*"
    response.headers["Access-Control-Allow-Methods"] = "GET, POST, OPTIONS"
    response.headers["Access-Control-Allow-Headers"] = "Content-Type"
    return response

# The title, version and description become the top of the page at /docs. The page loads its scripts from jsDelivr, as the FastAPI page does.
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

# The loan quote routes live on a blueprint, because flask-smorest describes only the routes on blueprints.
loan_quotes = Blueprint("loan-quotes", __name__, description="Read and create loan quotes.")


def is_json() -> bool:
    return request.headers.get("Content-Type", "").lower().startswith("application/json")


def json_response(body: dict, status: int = 200, headers: dict | None = None) -> Response:
    return Response(json.dumps(body), status=status, mimetype="application/json", headers=headers)


def rejected(status: int, request_id, errors: list) -> Response:
    body = {}
    if request_id is not None:
        body["RequestId"] = request_id
    body["Success"] = False
    body["Errors"] = errors
    return json_response(body, status)


# The envelope every answer shares: the RequestId, Success, and the Errors list, then the answer's own data.
def answer(request_id, data: dict) -> dict:
    return {"RequestId": request_id, "Success": True, "Errors": [], **data}


# Adds TotalPaid, the monthly payment times the number of months. A caller that doesn't read the field doesn't notice it.
def with_total(quote: dict) -> dict:
    return {**quote, "TotalPaid": round(quote["MonthlyPayment"] * quote["TermMonths"], 2)}


@app.get("/")
def index():
    return send_from_directory(STATIC_DIR, "index.html")


@app.get("/static/<path:filename>")
def static_file(filename):
    return send_from_directory(STATIC_DIR, filename)


@app.get("/ping")
def ping():
    stamp = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    return Response(f"{stamp} - Loan Calculator is online", mimetype="text/plain")


# The one answer both Test endpoints give: the same RequestId, back as a successful response.
def echo_answer(request_id):
    if not (isinstance(request_id, str) and request_id.strip()):
        return rejected(400, None, ["RequestId is required."])
    return json_response(answer(request_id, {}))


# The body is read by hand, so a body that isn't JSON gets the contract's 415 and 400 answers.
@app.post("/test")
def test():
    if not is_json():
        return rejected(415, None, ["The Content-Type must be application/json."])
    try:
        body = json.loads(request.get_data())
    except ValueError:
        return rejected(400, None, ["The body must be valid JSON."])
    if not isinstance(body, dict):
        return rejected(400, None, ["The body must be a JSON object."])
    return echo_answer(body.get("RequestId"))


@app.get("/test/<request_id>")
def test_by_url(request_id: str):
    return echo_answer(request_id)


# The loan quote endpoints. The quotes live in the store, so they last only as long as the server runs.
QUOTE_EXAMPLE = {"RequestId": None, "Success": True, "Errors": [], "Id": "7c9e6679-7425-40de-944b-e07fc1f90ae7", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12, "MonthlyPayment": 860.66, "TotalPaid": 10327.92, "Status": "Open"}
CREATE_EXAMPLE = {"RequestId": "lesson-1", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}


@loan_quotes.route("/loan-quotes/<quote_id>", methods=["GET"])
@loan_quotes.doc(
    summary="Read one loan quote",
    responses={
        200: {"description": "The quote.", "content": {"application/json": {"example": QUOTE_EXAMPLE}}},
        404: {"description": "No quote has that Id."},
    },
)
def get_quote(quote_id: str):
    quote = store.find(quote_id)
    if quote is None:
        return rejected(404, None, ["No quote has that Id."])
    return json_response(answer(None, with_total(quote)))


# Reads a JSON object that has a RequestId. Returns (body, None), or (None, the error answer).
def read_body():
    if not is_json():
        return None, rejected(415, None, ["The Content-Type must be application/json."])
    try:
        body = json.loads(request.get_data())
    except ValueError:
        return None, rejected(400, None, ["The body must be valid JSON."])
    if not isinstance(body, dict):
        return None, rejected(400, None, ["The body must be a JSON object."])
    request_id = body.get("RequestId")
    if not (isinstance(request_id, str) and request_id.strip()):
        return None, rejected(400, None, ["RequestId is required."])
    return body, None


# Checks that each loan term is present and a number. A missing term, or one of the wrong type, adds its message.
def check_terms(body: dict) -> list:
    errors = []
    for name in ("Amount", "AnnualRate", "TermMonths"):
        if name not in body:
            errors.append(f"{name} is required.")
        elif isinstance(body[name], bool) or not isinstance(body[name], (int, float)):
            errors.append(f"{name} must be a number.")
        elif name == "TermMonths" and not isinstance(body[name], int):
            errors.append("TermMonths must be a whole number.")
    return errors


# Creates a quote. A bad body gets 415 or 400, and terms that break a loan rule get 422.
@loan_quotes.route("/loan-quotes", methods=["POST"])
@loan_quotes.doc(
    summary="Create a loan quote",
    requestBody={"required": True, "content": {"application/json": {"example": CREATE_EXAMPLE}}},
    responses={
        201: {"description": "The quote was created. The Location header holds its address.", "content": {"application/json": {"example": QUOTE_EXAMPLE}}},
        400: {"description": "A term is missing or the wrong type, or the body is not a JSON object with a RequestId."},
        415: {"description": "The Content-Type is not application/json."},
        422: {"description": "The terms break a loan rule."},
    },
)
def create_quote():
    body, error = read_body()
    if error is not None:
        return error
    request_id = body["RequestId"]
    errors = check_terms(body)
    if errors:
        return rejected(400, request_id, errors)
    errors = validate_terms(body["Amount"], body["AnnualRate"], body["TermMonths"])
    if errors:
        return rejected(422, request_id, errors)
    payment = float(monthly_payment(body["Amount"], body["AnnualRate"], body["TermMonths"]))
    quote = store.add(body["Amount"], body["AnnualRate"], body["TermMonths"], payment)
    headers = {"Location": f"/loan-quotes/{quote['Id']}"}
    return json_response(answer(request_id, with_total(quote)), 201, headers)


# The blueprint joins the app after its routes are defined, so the description sees all of them.
api.register_blueprint(loan_quotes)


# flask-smorest serves the page at /docs. The other two addresses send the caller on to it, so there is one page to keep.
@app.get("/docs/")
@app.get("/docs/index.html")
def docs_redirect():
    return redirect("/docs", code=301)


# A real server sets PORT and HOST. Without them, the host listens on http://localhost:5000, as in the lessons.
if __name__ == "__main__":
    app.run(host=os.environ.get("HOST", "localhost"), port=int(os.environ.get("PORT", "5000")))
```

### `flask/ch15_reference_server/store.py`

```python
"""The in-memory store for loan quotes. It lives as long as the server process does."""
import uuid

# The quote that is here when the server starts. The lessons use its Id, so each request has a quote to work on.
SEED_ID = "7c9e6679-7425-40de-944b-e07fc1f90ae7"
# Twenty-four more quotes, generated from fixed terms, so a list has enough quotes to page through.
_quotes: dict[str, dict] = {
    "7c9e6679-7425-40de-944b-e07fc1f90ae7": {"Id": "7c9e6679-7425-40de-944b-e07fc1f90ae7", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12, "MonthlyPayment": 860.66, "Status": "Open"},
    "00000000-0000-4000-8000-000000000001": {"Id": "00000000-0000-4000-8000-000000000001", "Amount": 5000, "AnnualRate": 0.03, "TermMonths": 12, "MonthlyPayment": 423.47, "Status": "Open"},
    "00000000-0000-4000-8000-000000000002": {"Id": "00000000-0000-4000-8000-000000000002", "Amount": 7500, "AnnualRate": 0.035, "TermMonths": 24, "MonthlyPayment": 324.02, "Status": "Open"},
    "00000000-0000-4000-8000-000000000003": {"Id": "00000000-0000-4000-8000-000000000003", "Amount": 10000, "AnnualRate": 0.04, "TermMonths": 36, "MonthlyPayment": 295.24, "Status": "Open"},
    "00000000-0000-4000-8000-000000000004": {"Id": "00000000-0000-4000-8000-000000000004", "Amount": 12500, "AnnualRate": 0.045, "TermMonths": 48, "MonthlyPayment": 285.04, "Status": "Open"},
    "00000000-0000-4000-8000-000000000005": {"Id": "00000000-0000-4000-8000-000000000005", "Amount": 15000, "AnnualRate": 0.05, "TermMonths": 60, "MonthlyPayment": 283.07, "Status": "Accepted"},
    "00000000-0000-4000-8000-000000000006": {"Id": "00000000-0000-4000-8000-000000000006", "Amount": 17500, "AnnualRate": 0.055, "TermMonths": 12, "MonthlyPayment": 1502.14, "Status": "Open"},
    "00000000-0000-4000-8000-000000000007": {"Id": "00000000-0000-4000-8000-000000000007", "Amount": 20000, "AnnualRate": 0.06, "TermMonths": 24, "MonthlyPayment": 886.41, "Status": "Open"},
    "00000000-0000-4000-8000-000000000008": {"Id": "00000000-0000-4000-8000-000000000008", "Amount": 22500, "AnnualRate": 0.065, "TermMonths": 36, "MonthlyPayment": 689.6, "Status": "Open"},
    "00000000-0000-4000-8000-000000000009": {"Id": "00000000-0000-4000-8000-000000000009", "Amount": 25000, "AnnualRate": 0.03, "TermMonths": 48, "MonthlyPayment": 553.36, "Status": "Open"},
    "00000000-0000-4000-8000-000000000010": {"Id": "00000000-0000-4000-8000-000000000010", "Amount": 27500, "AnnualRate": 0.035, "TermMonths": 60, "MonthlyPayment": 500.27, "Status": "Accepted"},
    "00000000-0000-4000-8000-000000000011": {"Id": "00000000-0000-4000-8000-000000000011", "Amount": 30000, "AnnualRate": 0.04, "TermMonths": 12, "MonthlyPayment": 2554.5, "Status": "Open"},
    "00000000-0000-4000-8000-000000000012": {"Id": "00000000-0000-4000-8000-000000000012", "Amount": 32500, "AnnualRate": 0.045, "TermMonths": 24, "MonthlyPayment": 1418.55, "Status": "Open"},
    "00000000-0000-4000-8000-000000000013": {"Id": "00000000-0000-4000-8000-000000000013", "Amount": 35000, "AnnualRate": 0.05, "TermMonths": 36, "MonthlyPayment": 1048.98, "Status": "Open"},
    "00000000-0000-4000-8000-000000000014": {"Id": "00000000-0000-4000-8000-000000000014", "Amount": 37500, "AnnualRate": 0.055, "TermMonths": 48, "MonthlyPayment": 872.12, "Status": "Open"},
    "00000000-0000-4000-8000-000000000015": {"Id": "00000000-0000-4000-8000-000000000015", "Amount": 40000, "AnnualRate": 0.06, "TermMonths": 60, "MonthlyPayment": 773.31, "Status": "Accepted"},
    "00000000-0000-4000-8000-000000000016": {"Id": "00000000-0000-4000-8000-000000000016", "Amount": 42500, "AnnualRate": 0.065, "TermMonths": 12, "MonthlyPayment": 3667.6, "Status": "Open"},
    "00000000-0000-4000-8000-000000000017": {"Id": "00000000-0000-4000-8000-000000000017", "Amount": 45000, "AnnualRate": 0.03, "TermMonths": 24, "MonthlyPayment": 1934.15, "Status": "Open"},
    "00000000-0000-4000-8000-000000000018": {"Id": "00000000-0000-4000-8000-000000000018", "Amount": 47500, "AnnualRate": 0.035, "TermMonths": 36, "MonthlyPayment": 1391.85, "Status": "Open"},
    "00000000-0000-4000-8000-000000000019": {"Id": "00000000-0000-4000-8000-000000000019", "Amount": 50000, "AnnualRate": 0.04, "TermMonths": 48, "MonthlyPayment": 1128.95, "Status": "Open"},
    "00000000-0000-4000-8000-000000000020": {"Id": "00000000-0000-4000-8000-000000000020", "Amount": 52500, "AnnualRate": 0.045, "TermMonths": 60, "MonthlyPayment": 978.76, "Status": "Accepted"},
    "00000000-0000-4000-8000-000000000021": {"Id": "00000000-0000-4000-8000-000000000021", "Amount": 55000, "AnnualRate": 0.05, "TermMonths": 12, "MonthlyPayment": 4708.41, "Status": "Open"},
    "00000000-0000-4000-8000-000000000022": {"Id": "00000000-0000-4000-8000-000000000022", "Amount": 57500, "AnnualRate": 0.055, "TermMonths": 24, "MonthlyPayment": 2535.5, "Status": "Open"},
    "00000000-0000-4000-8000-000000000023": {"Id": "00000000-0000-4000-8000-000000000023", "Amount": 60000, "AnnualRate": 0.06, "TermMonths": 36, "MonthlyPayment": 1825.32, "Status": "Open"},
    "00000000-0000-4000-8000-000000000024": {"Id": "00000000-0000-4000-8000-000000000024", "Amount": 62500, "AnnualRate": 0.065, "TermMonths": 48, "MonthlyPayment": 1482.18, "Status": "Open"},
}
_acceptances: dict[str, str] = {
    "00000000-0000-4000-8000-000000000005": "2026-11-30T15:00:00Z",
    "00000000-0000-4000-8000-000000000010": "2026-11-30T15:00:00Z",
    "00000000-0000-4000-8000-000000000015": "2026-11-30T15:00:00Z",
    "00000000-0000-4000-8000-000000000020": "2026-11-30T15:00:00Z",
}


def all_quotes() -> list[dict]:
    # Sorted by Id, so every request sees the same order. A page is only meaningful if the order is fixed.
    return sorted(_quotes.values(), key=lambda quote: quote["Id"])


def find(quote_id: str) -> dict | None:
    return _quotes.get(quote_id)


def add(amount, annual_rate, term_months, payment: float) -> dict:
    quote_id = str(uuid.uuid4())
    quote = {
        "Id": quote_id,
        "Amount": amount,
        "AnnualRate": annual_rate,
        "TermMonths": term_months,
        "MonthlyPayment": payment,
        "Status": "Open",
    }
    _quotes[quote_id] = quote
    return quote


def replace(quote_id: str, amount, annual_rate, term_months, payment: float) -> dict | None:
    existing = _quotes.get(quote_id)
    if existing is None:
        return None
    updated = {**existing, "Amount": amount, "AnnualRate": annual_rate, "TermMonths": term_months, "MonthlyPayment": payment}
    _quotes[quote_id] = updated
    return updated


def remove(quote_id: str) -> bool:
    _acceptances.pop(quote_id, None)
    return _quotes.pop(quote_id, None) is not None


def accept(quote_id: str, accepted_at: str) -> None:
    _quotes[quote_id] = {**_quotes[quote_id], "Status": "Accepted"}
    _acceptances[quote_id] = accepted_at


def accepted_at(quote_id: str) -> str | None:
    return _acceptances.get(quote_id)
```

### `flask/static/index.html`

```html
<!DOCTYPE html>
<html lang="en">
<head>
  <meta charset="utf-8">
  <title>Loan Calculator</title>
  <style>
    body { font-family: system-ui, -apple-system, "Segoe UI", sans-serif; max-width: 42rem; margin: 2.5rem auto; padding: 0 1.25rem; color: #1f2933; background: #f5f7fa; line-height: 1.5; }
    h1 { font-size: 1.75rem; margin: 0 0 1rem; }
    #status { background: #ffffff; border: 1px solid #d9e2ec; border-radius: 6px; padding: 1rem 1.25rem; }
    form { display: flex; flex-direction: column; gap: 1rem; max-width: 22rem; margin: 1.5rem 0; }
    label { display: flex; flex-direction: column; gap: 0.35rem; font-weight: 600; font-size: 0.95rem; }
    input { box-sizing: border-box; width: 100%; padding: 0.55rem 0.7rem; font: inherit; font-weight: 400; color: #1f2933; background: #ffffff; border: 1px solid #bcccdc; border-radius: 4px; }
    input:focus { outline: 2px solid #3b82f6; outline-offset: 1px; }
    button { align-self: flex-start; padding: 0.6rem 1.1rem; font: inherit; font-weight: 600; color: #ffffff; background: #1f5fbf; border: 0; border-radius: 4px; cursor: pointer; }
    button:hover { background: #184b99; }
    ul { padding-left: 1.25rem; }
    li { margin: 0.25rem 0; }
  </style>
</head>
<body>
  <h1>Loan Calculator</h1>
  <p id="status">The page is loaded. Your script has not run yet.</p>
  <script src="/static/main.js"></script>
</body>
</html>
```

### `mvc/Controllers/ApiControllerBase.cs`

```csharp
using LoanCalculator;
using Microsoft.AspNetCore.Mvc;

namespace LoanCalculator.Ch15.Mvc.Controllers;

// The shared responses for every controller. Each error answer is a response base with Success set to false.
public abstract class ApiControllerBase : ControllerBase
{
    protected IActionResult Rejected(int status, string? requestId, List<string> errors) =>
        StatusCode(status, new ResponseBase { RequestId = requestId, Success = false, Errors = errors });

    protected IActionResult RejectUnsupportedType() =>
        Rejected(415, null, new List<string> { "The Content-Type must be application/json." });
}
```

### `mvc/Controllers/CoreController.cs`

```csharp
using System.Globalization;
using LoanCalculator;
using Microsoft.AspNetCore.Mvc;

namespace LoanCalculator.Ch15.Mvc.Controllers;

// Ping, and the two Test endpoints. Both Test endpoints give the same answer.
public sealed class CoreController : ApiControllerBase
{
    [HttpGet("ping")]
    public ContentResult Ping()
    {
        string stamp = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        return Content($"{stamp} - Loan Calculator is online", "text/plain");
    }

    [HttpPost("test")]
    public async Task<IActionResult> Test()
    {
        if (!Requests.IsJson(Request))
        {
            return RejectUnsupportedType();
        }
        var errors = new List<string>();
        var body = await Requests.ReadBodyAsync(Request, errors);
        if (body is null)
        {
            return Rejected(400, null, errors);
        }
        string? requestId = Requests.ReadRequestId(body.Value, errors);
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        return Answer(requestId);
    }

    [HttpGet("test/{requestId}")]
    public IActionResult TestByUrl(string requestId) => Answer(requestId);

    // The one answer both Test endpoints give: the same RequestId, back as a successful response.
    private IActionResult Answer(string? requestId)
    {
        if (string.IsNullOrWhiteSpace(requestId))
        {
            return Rejected(400, null, new List<string> { "RequestId is required." });
        }
        return Ok(new ResponseBase { RequestId = requestId, Success = true });
    }
}
```

### `mvc/Controllers/QuotesController.cs`

```csharp
using System.Text.Json;
using LoanCalculator;
using Microsoft.AspNetCore.Mvc;

namespace LoanCalculator.Ch15.Mvc.Controllers;

// The loan quote endpoints. The quotes live in QuoteStore, so they last only as long as the server runs.
public sealed class QuotesController : ApiControllerBase
{
    // The terms a create body carries. The record's constructor matches the property names in the body.
    public sealed record CreateBody(string RequestId, decimal Amount, decimal AnnualRate, int TermMonths);

    // Checks that each loan term is present and a number. A missing term, or one of the wrong type, adds its message.
    private static List<string> CheckTerms(JsonElement body)
    {
        var errors = new List<string>();
        foreach (string name in new[] { "Amount", "AnnualRate", "TermMonths" })
        {
            if (!body.TryGetProperty(name, out var value))
            {
                errors.Add($"{name} is required.");
            }
            else if (value.ValueKind != JsonValueKind.Number)
            {
                errors.Add($"{name} must be a number.");
            }
            else if (name == "TermMonths" && !value.TryGetInt32(out _))
            {
                errors.Add("TermMonths must be a whole number.");
            }
        }
        return errors;
    }

    // POST /loan-quotes creates a quote. A bad body gets 415 or 400, and terms that break a loan rule get 422.
    [HttpPost("loan-quotes")]
    [ProducesResponseType(201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(415)]
    [ProducesResponseType(422)]
    public async Task<IActionResult> CreateQuote()
    {
        if (!Requests.IsJson(Request))
        {
            return RejectUnsupportedType();
        }
        var errors = new List<string>();
        var body = await Requests.ReadBodyAsync(Request, errors);
        if (body is null)
        {
            return Rejected(400, null, errors);
        }
        string? requestId = Requests.ReadRequestId(body.Value, errors);
        if (errors.Count > 0)
        {
            return Rejected(400, null, errors);
        }
        errors.AddRange(CheckTerms(body.Value));
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        CreateBody loan = body.Value.Deserialize<CreateBody>()!;
        errors.AddRange(Validation.ValidateTerms(loan.Amount, loan.AnnualRate, loan.TermMonths));
        if (errors.Count > 0)
        {
            return Rejected(422, requestId, errors);
        }
        decimal payment = Payment.MonthlyPaymentFor(loan.Amount, loan.AnnualRate, loan.TermMonths);
        Quote quote = QuoteStore.Add(loan.Amount, loan.AnnualRate, loan.TermMonths, payment);
        Response.Headers["Location"] = $"/loan-quotes/{quote.Id}";
        return StatusCode(201, Answer(requestId, quote));
    }

    // GET /loan-quotes/{id} answers with the quote and its TotalPaid, or 404 when no quote has that Id.
    [HttpGet("loan-quotes/{id}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(404)]
    public IActionResult GetQuote(string id)
    {
        Quote? quote = QuoteStore.Find(id);
        if (quote is null)
        {
            return Rejected(404, null, new List<string> { "No quote has that Id." });
        }
        return Ok(Answer(null, quote));
    }

    // The answer for a quote: the response base first, then the quote's own fields.
    private static object Answer(string? requestId, Quote quote)
    {
        decimal totalPaid = Math.Round(quote.MonthlyPayment * quote.TermMonths, 2);
        return new
        {
            RequestId = requestId,
            Success = true,
            Errors = new List<string>(),
            quote.Id,
            quote.Amount,
            quote.AnnualRate,
            quote.TermMonths,
            quote.MonthlyPayment,
            quote.Status,
            TotalPaid = totalPaid,
        };
    }
}
```

### `mvc/ExamplesFilter.cs`

```csharp
using System.Text.Json.Nodes;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace LoanCalculator.Ch15.Mvc;

// Adds an example to the read-one route's 200 response, and a request body with an example to the create route.
public sealed class ExamplesFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (context.ApiDescription.HttpMethod == "POST" && context.ApiDescription.RelativePath == "loan-quotes")
        {
            AddCreateBody(operation);
            return;
        }
        if (context.ApiDescription.HttpMethod != "GET" || context.ApiDescription.RelativePath != "loan-quotes/{id}")
        {
            return;
        }
        if (operation.Responses is null || !operation.Responses.TryGetValue("200", out var answer) || answer.Content is null)
        {
            return;
        }
        // The example can be set only on the concrete media type class, not on the interface it is read through.
        if (!answer.Content.TryGetValue("application/json", out var media) || media is not OpenApiMediaType concrete)
        {
            return;
        }
        concrete.Example = new JsonObject
        {
            ["Id"] = "7c9e6679-7425-40de-944b-e07fc1f90ae7",
            ["Amount"] = 10000,
            ["AnnualRate"] = 0.06,
            ["TermMonths"] = 12,
            ["MonthlyPayment"] = 860.66,
            ["TotalPaid"] = 10327.92,
            ["Status"] = "Open",
        };
    }

    // The create route reads its body by hand, so the page needs this to show a body to send.
    private static void AddCreateBody(OpenApiOperation operation)
    {
        // Content starts out null, so the dictionary is created with the body.
        var body = new OpenApiRequestBody
        {
            Required = true,
            Content = new Dictionary<string, IOpenApiMediaType>
            {
                ["application/json"] = new OpenApiMediaType
                {
                    Example = new JsonObject
                    {
                        ["RequestId"] = "lesson-1",
                        ["Amount"] = 10000,
                        ["AnnualRate"] = 0.06,
                        ["TermMonths"] = 12,
                    },
                },
            },
        };
        operation.RequestBody = body;
    }
}
```

### `mvc/Program.cs`

```csharp
using LoanCalculator;
using LoanCalculator.Ch15.Mvc;
using Microsoft.Extensions.FileProviders;
using Microsoft.OpenApi;

// The MVC host with its description. A real server sets PORT and HOST. Without them, it listens on http://localhost:5000, the address the lessons use.
var builder = WebApplication.CreateBuilder(args);
string port = Environment.GetEnvironmentVariable("PORT") ?? "5000";
string host = Environment.GetEnvironmentVariable("HOST") ?? "localhost";
builder.WebHost.UseUrls($"http://{host}:{port}");

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("openapi", new OpenApiInfo { Title = "Loan Calculator", Version = "1.0", Description = "Quotes for loans. Each quote has an Id, and you use that Id in its address." });
    options.OperationFilter<ExamplesFilter>();
    // This step covers the read-one and create routes. The other routes join the page in a later lesson.
    options.DocInclusionPredicate((name, api) => (api.HttpMethod == "GET" && api.RelativePath == "loan-quotes/{id}") || (api.HttpMethod == "POST" && api.RelativePath == "loan-quotes"));
});

builder.Services.AddControllers().AddJsonOptions(options =>
{
    // Send property names exactly as they are written in C#.
    options.JsonSerializerOptions.PropertyNamingPolicy = null;
});

// A page opened from a file calls this host from another origin, so the host allows any origin, method and header.
builder.Services.AddCors();

var app = builder.Build();

app.UseCors(policy => policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());

// The page in the static folder: index.html at / and its scripts under /static.
string staticFolder = Path.Combine(app.Environment.ContentRootPath, "static");
app.UseStaticFiles(new StaticFileOptions { FileProvider = new PhysicalFileProvider(staticFolder), RequestPath = "/static" });
app.MapGet("/", () => Results.File(Path.Combine(staticFolder, "index.html"), "text/html"));
app.UseSwagger(options => options.RouteTemplate = "{documentName}.json");
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi.json", "Loan Quote API");
    options.RoutePrefix = "docs";
});
app.MapControllers();
app.Run();
```

### `mvc/QuoteStore.cs`

```csharp
using System.Collections.Concurrent;

namespace LoanCalculator.Ch15.Mvc;

// One stored loan quote. The record can't be changed in place, so a change makes a new copy of it.
public sealed record Quote(string Id, decimal Amount, decimal AnnualRate, int TermMonths, decimal MonthlyPayment, string Status);

// The in-memory store for loan quotes. It lives as long as the server process does.
// Each operation is safe on its own, but two operations that depend on each other can still interleave.
public static class QuoteStore
{
    // The quote that is here when the server starts. The lessons use its Id, so each request has a quote to work on.
    public const string SeedId = "7c9e6679-7425-40de-944b-e07fc1f90ae7";
    // Twenty-four more quotes, generated from fixed terms, so a list has enough quotes to page through.
    private static readonly ConcurrentDictionary<string, Quote> quotes = new(new[]
    {
        new KeyValuePair<string, Quote>("7c9e6679-7425-40de-944b-e07fc1f90ae7", new Quote("7c9e6679-7425-40de-944b-e07fc1f90ae7", 10000m, 0.06m, 12, 860.66m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000001", new Quote("00000000-0000-4000-8000-000000000001", 5000m, 0.03m, 12, 423.47m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000002", new Quote("00000000-0000-4000-8000-000000000002", 7500m, 0.035m, 24, 324.02m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000003", new Quote("00000000-0000-4000-8000-000000000003", 10000m, 0.04m, 36, 295.24m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000004", new Quote("00000000-0000-4000-8000-000000000004", 12500m, 0.045m, 48, 285.04m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000005", new Quote("00000000-0000-4000-8000-000000000005", 15000m, 0.05m, 60, 283.07m, "Accepted")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000006", new Quote("00000000-0000-4000-8000-000000000006", 17500m, 0.055m, 12, 1502.14m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000007", new Quote("00000000-0000-4000-8000-000000000007", 20000m, 0.06m, 24, 886.41m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000008", new Quote("00000000-0000-4000-8000-000000000008", 22500m, 0.065m, 36, 689.6m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000009", new Quote("00000000-0000-4000-8000-000000000009", 25000m, 0.03m, 48, 553.36m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000010", new Quote("00000000-0000-4000-8000-000000000010", 27500m, 0.035m, 60, 500.27m, "Accepted")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000011", new Quote("00000000-0000-4000-8000-000000000011", 30000m, 0.04m, 12, 2554.5m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000012", new Quote("00000000-0000-4000-8000-000000000012", 32500m, 0.045m, 24, 1418.55m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000013", new Quote("00000000-0000-4000-8000-000000000013", 35000m, 0.05m, 36, 1048.98m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000014", new Quote("00000000-0000-4000-8000-000000000014", 37500m, 0.055m, 48, 872.12m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000015", new Quote("00000000-0000-4000-8000-000000000015", 40000m, 0.06m, 60, 773.31m, "Accepted")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000016", new Quote("00000000-0000-4000-8000-000000000016", 42500m, 0.065m, 12, 3667.6m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000017", new Quote("00000000-0000-4000-8000-000000000017", 45000m, 0.03m, 24, 1934.15m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000018", new Quote("00000000-0000-4000-8000-000000000018", 47500m, 0.035m, 36, 1391.85m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000019", new Quote("00000000-0000-4000-8000-000000000019", 50000m, 0.04m, 48, 1128.95m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000020", new Quote("00000000-0000-4000-8000-000000000020", 52500m, 0.045m, 60, 978.76m, "Accepted")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000021", new Quote("00000000-0000-4000-8000-000000000021", 55000m, 0.05m, 12, 4708.41m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000022", new Quote("00000000-0000-4000-8000-000000000022", 57500m, 0.055m, 24, 2535.5m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000023", new Quote("00000000-0000-4000-8000-000000000023", 60000m, 0.06m, 36, 1825.32m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000024", new Quote("00000000-0000-4000-8000-000000000024", 62500m, 0.065m, 48, 1482.18m, "Open")),
    });
    private static readonly ConcurrentDictionary<string, string> acceptances = new(new[]
    {
        new KeyValuePair<string, string>("00000000-0000-4000-8000-000000000005", "2026-11-30T15:00:00Z"),
        new KeyValuePair<string, string>("00000000-0000-4000-8000-000000000010", "2026-11-30T15:00:00Z"),
        new KeyValuePair<string, string>("00000000-0000-4000-8000-000000000015", "2026-11-30T15:00:00Z"),
        new KeyValuePair<string, string>("00000000-0000-4000-8000-000000000020", "2026-11-30T15:00:00Z"),
    });

    // Sorted by Id, so every request sees the same order. A dictionary doesn't keep an order of its own.
    public static IReadOnlyList<Quote> All() => quotes.Values.OrderBy(quote => quote.Id, StringComparer.Ordinal).ToList();

    public static Quote? Find(string quoteId) => quotes.TryGetValue(quoteId, out var quote) ? quote : null;

    public static Quote Add(decimal amount, decimal annualRate, int termMonths, decimal payment)
    {
        var quote = new Quote(Guid.NewGuid().ToString(), amount, annualRate, termMonths, payment, "Open");
        quotes[quote.Id] = quote;
        return quote;
    }

    public static Quote? Replace(string quoteId, decimal amount, decimal annualRate, int termMonths, decimal payment)
    {
        if (!quotes.TryGetValue(quoteId, out var existing))
        {
            return null;
        }
        var updated = existing with { Amount = amount, AnnualRate = annualRate, TermMonths = termMonths, MonthlyPayment = payment };
        quotes[quoteId] = updated;
        return updated;
    }

    public static bool Remove(string quoteId)
    {
        acceptances.TryRemove(quoteId, out _);
        return quotes.TryRemove(quoteId, out _);
    }

    public static void Accept(string quoteId, string acceptedAt)
    {
        if (quotes.TryGetValue(quoteId, out var quote))
        {
            quotes[quoteId] = quote with { Status = "Accepted" };
        }
        acceptances[quoteId] = acceptedAt;
    }

    public static string? AcceptedAt(string quoteId) => acceptances.TryGetValue(quoteId, out var stamp) ? stamp : null;
}
```

### `mvc/Requests.cs`

```csharp
using System.Text.Json;
using Microsoft.AspNetCore.Http;

namespace LoanCalculator.Ch15.Mvc;

// Checks on the request body and RequestId. Each check adds its messages to the errors list,
// so one response reports every problem.
public static class Requests
{
    public static bool IsJson(HttpRequest request) =>
        request.ContentType is not null
        && request.ContentType.StartsWith("application/json", StringComparison.OrdinalIgnoreCase);

    // Reads the body and parses it. Returns null when the body isn't a JSON object, and adds the reason to the errors.
    public static async Task<JsonElement?> ReadBodyAsync(HttpRequest request, List<string> errors)
    {
        using var reader = new StreamReader(request.Body, leaveOpen: true);
        string text = await reader.ReadToEndAsync();
        try
        {
            using var document = JsonDocument.Parse(text);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                errors.Add("The body must be a JSON object.");
                return null;
            }
            return document.RootElement.Clone();
        }
        catch (JsonException)
        {
            errors.Add("The body must be valid JSON.");
            return null;
        }
    }

    // RequestId must be a string that isn't empty or only spaces.
    public static string? ReadRequestId(JsonElement body, List<string> errors)
    {
        if (body.TryGetProperty("RequestId", out var element)
            && element.ValueKind == JsonValueKind.String
            && !string.IsNullOrWhiteSpace(element.GetString()))
        {
            return element.GetString();
        }
        errors.Add("RequestId is required.");
        return null;
    }
}
```

### `mvc/static/index.html`

```html
<!DOCTYPE html>
<html lang="en">
<head>
  <meta charset="utf-8">
  <title>Loan Calculator</title>
  <style>
    body { font-family: system-ui, -apple-system, "Segoe UI", sans-serif; max-width: 42rem; margin: 2.5rem auto; padding: 0 1.25rem; color: #1f2933; background: #f5f7fa; line-height: 1.5; }
    h1 { font-size: 1.75rem; margin: 0 0 1rem; }
    #status { background: #ffffff; border: 1px solid #d9e2ec; border-radius: 6px; padding: 1rem 1.25rem; }
    form { display: flex; flex-direction: column; gap: 1rem; max-width: 22rem; margin: 1.5rem 0; }
    label { display: flex; flex-direction: column; gap: 0.35rem; font-weight: 600; font-size: 0.95rem; }
    input { box-sizing: border-box; width: 100%; padding: 0.55rem 0.7rem; font: inherit; font-weight: 400; color: #1f2933; background: #ffffff; border: 1px solid #bcccdc; border-radius: 4px; }
    input:focus { outline: 2px solid #3b82f6; outline-offset: 1px; }
    button { align-self: flex-start; padding: 0.6rem 1.1rem; font: inherit; font-weight: 600; color: #ffffff; background: #1f5fbf; border: 0; border-radius: 4px; cursor: pointer; }
    button:hover { background: #184b99; }
    ul { padding-left: 1.25rem; }
    li { margin: 0.25rem 0; }
  </style>
</head>
<body>
  <h1>Loan Calculator</h1>
  <p id="status">The page is loaded. Your script has not run yet.</p>
  <script src="/static/main.js"></script>
</body>
</html>
```

### `minimal/Answers.cs`

```csharp
using LoanCalculator;

namespace LoanCalculator.Ch15.Minimal;

// The answers every route shares. Each error answer is a response base with Success set to false.
public static class Answers
{
    public static IResult Rejected(int status, string? requestId, List<string> errors) =>
        Results.Json(new ResponseBase { RequestId = requestId, Success = false, Errors = errors }, statusCode: status);

    public static IResult UnsupportedType() =>
        Rejected(415, null, new List<string> { "The Content-Type must be application/json." });

    // The answer for a quote: the response base first, then the quote's own fields, with TotalPaid.
    public static object ForQuote(string? requestId, Quote quote)
    {
        decimal totalPaid = Math.Round(quote.MonthlyPayment * quote.TermMonths, 2);
        return new
        {
            RequestId = requestId,
            Success = true,
            Errors = new List<string>(),
            quote.Id,
            quote.Amount,
            quote.AnnualRate,
            quote.TermMonths,
            quote.MonthlyPayment,
            quote.Status,
            TotalPaid = totalPaid,
        };
    }

    // The one answer both Test routes give: the same RequestId, back as a successful response.
    public static IResult Echo(string? requestId)
    {
        if (string.IsNullOrWhiteSpace(requestId))
        {
            return Rejected(400, null, new List<string> { "RequestId is required." });
        }
        return Results.Json(new ResponseBase { RequestId = requestId, Success = true });
    }
}
```

### `minimal/CreateBody.cs`

```csharp
namespace LoanCalculator.Ch15.Minimal;

// The terms and the RequestId a create body carries. The constructor's parameter names match the names in the JSON.
public sealed record CreateBody(string RequestId, decimal Amount, decimal AnnualRate, int TermMonths);
```

### `minimal/Program.cs`

```csharp
using System.Globalization;
using System.Text.Json;
using LoanCalculator;
using LoanCalculator.Ch15.Minimal;
using Microsoft.Extensions.FileProviders;
using Microsoft.OpenApi;

// The Minimal API host. A real server sets PORT and HOST. Without them, it listens on http://localhost:5000, the address the lessons use.
var builder = WebApplication.CreateBuilder(args);
string port = Environment.GetEnvironmentVariable("PORT") ?? "5000";
string host = Environment.GetEnvironmentVariable("HOST") ?? "localhost";
builder.WebHost.UseUrls($"http://{host}:{port}");

// Send property names exactly as they are written in C#, the same as the MVC host does.
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.PropertyNamingPolicy = null);

// The description names the API. Swashbuckle builds it from the routes the app maps, and the routes marked
// ExcludeFromDescription stay off the page.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("openapi", new OpenApiInfo { Title = "Loan Calculator", Version = "1.0", Description = "Quotes for loans. Each quote has an Id, and you use that Id in its address." });
});

// A page opened from a file calls this host from another origin, so the host allows any origin, method and header.
builder.Services.AddCors();

var app = builder.Build();

app.UseCors(policy => policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());

// The page in the static folder: index.html at / and its scripts under /static.
string staticFolder = Path.Combine(app.Environment.ContentRootPath, "static");
app.UseStaticFiles(new StaticFileOptions { FileProvider = new PhysicalFileProvider(staticFolder), RequestPath = "/static" });
app.MapGet("/", () => Results.File(Path.Combine(staticFolder, "index.html"), "text/html"));

app.UseSwagger(options => options.RouteTemplate = "{documentName}.json");
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi.json", "Loan Quote API");
    options.RoutePrefix = "docs";
});


app.MapGet("/ping", () =>
{
    string stamp = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
    return Results.Text($"{stamp} - Loan Calculator is online", "text/plain");
}).ExcludeFromDescription();

app.MapPost("/test", async (HttpRequest request) =>
{
    if (!Requests.IsJson(request))
    {
        return Answers.UnsupportedType();
    }
    var errors = new List<string>();
    var body = await Requests.ReadBodyAsync(request, errors);
    if (body is null)
    {
        return Answers.Rejected(400, null, errors);
    }
    string? requestId = Requests.ReadRequestId(body.Value, errors);
    if (errors.Count > 0)
    {
        return Answers.Rejected(400, requestId, errors);
    }
    return Answers.Echo(requestId);
}).ExcludeFromDescription();

app.MapGet("/test/{requestId}", (string requestId) => Answers.Echo(requestId)).ExcludeFromDescription();

// GET /loan-quotes/{id} answers with the quote and its TotalPaid, or 404 when no quote has that Id.
app.MapGet("/loan-quotes/{id}", (string id) =>
{
    Quote? quote = QuoteStore.Find(id);
    if (quote is null)
    {
        return Answers.Rejected(404, null, new List<string> { "No quote has that Id." });
    }
    return Results.Json(Answers.ForQuote(null, quote));
});

// POST /loan-quotes creates a quote. A bad body gets 415 or 400, and terms that break a loan rule get 422.
app.MapPost("/loan-quotes", async (HttpRequest request) =>
{
    if (!Requests.IsJson(request))
    {
        return Answers.UnsupportedType();
    }
    var errors = new List<string>();
    var body = await Requests.ReadBodyAsync(request, errors);
    if (body is null)
    {
        return Answers.Rejected(400, null, errors);
    }
    string? requestId = Requests.ReadRequestId(body.Value, errors);
    if (errors.Count > 0)
    {
        return Answers.Rejected(400, null, errors);
    }
    errors.AddRange(Requests.CheckTerms(body.Value));
    if (errors.Count > 0)
    {
        return Answers.Rejected(400, requestId, errors);
    }
    CreateBody loan = body.Value.Deserialize<CreateBody>()!;
    errors.AddRange(Validation.ValidateTerms(loan.Amount, loan.AnnualRate, loan.TermMonths));
    if (errors.Count > 0)
    {
        return Answers.Rejected(422, requestId, errors);
    }
    decimal payment = Payment.MonthlyPaymentFor(loan.Amount, loan.AnnualRate, loan.TermMonths);
    Quote quote = QuoteStore.Add(loan.Amount, loan.AnnualRate, loan.TermMonths, payment);
    return Results.Created($"/loan-quotes/{quote.Id}", Answers.ForQuote(requestId, quote));
});

app.Run();
```

### `minimal/QuoteStore.cs`

```csharp
using System.Collections.Concurrent;

namespace LoanCalculator.Ch15.Minimal;

// One stored loan quote. The record can't be changed in place, so a change makes a new copy of it.
public sealed record Quote(string Id, decimal Amount, decimal AnnualRate, int TermMonths, decimal MonthlyPayment, string Status);

// The in-memory store for loan quotes. It lives as long as the server process does.
// Each operation is safe on its own, but two operations that depend on each other can still interleave.
public static class QuoteStore
{
    // The quote that is here when the server starts. The lessons use its Id, so each request has a quote to work on.
    public const string SeedId = "7c9e6679-7425-40de-944b-e07fc1f90ae7";
    // Twenty-four more quotes, generated from fixed terms, so a list has enough quotes to page through.
    private static readonly ConcurrentDictionary<string, Quote> quotes = new(new[]
    {
        new KeyValuePair<string, Quote>("7c9e6679-7425-40de-944b-e07fc1f90ae7", new Quote("7c9e6679-7425-40de-944b-e07fc1f90ae7", 10000m, 0.06m, 12, 860.66m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000001", new Quote("00000000-0000-4000-8000-000000000001", 5000m, 0.03m, 12, 423.47m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000002", new Quote("00000000-0000-4000-8000-000000000002", 7500m, 0.035m, 24, 324.02m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000003", new Quote("00000000-0000-4000-8000-000000000003", 10000m, 0.04m, 36, 295.24m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000004", new Quote("00000000-0000-4000-8000-000000000004", 12500m, 0.045m, 48, 285.04m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000005", new Quote("00000000-0000-4000-8000-000000000005", 15000m, 0.05m, 60, 283.07m, "Accepted")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000006", new Quote("00000000-0000-4000-8000-000000000006", 17500m, 0.055m, 12, 1502.14m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000007", new Quote("00000000-0000-4000-8000-000000000007", 20000m, 0.06m, 24, 886.41m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000008", new Quote("00000000-0000-4000-8000-000000000008", 22500m, 0.065m, 36, 689.6m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000009", new Quote("00000000-0000-4000-8000-000000000009", 25000m, 0.03m, 48, 553.36m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000010", new Quote("00000000-0000-4000-8000-000000000010", 27500m, 0.035m, 60, 500.27m, "Accepted")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000011", new Quote("00000000-0000-4000-8000-000000000011", 30000m, 0.04m, 12, 2554.5m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000012", new Quote("00000000-0000-4000-8000-000000000012", 32500m, 0.045m, 24, 1418.55m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000013", new Quote("00000000-0000-4000-8000-000000000013", 35000m, 0.05m, 36, 1048.98m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000014", new Quote("00000000-0000-4000-8000-000000000014", 37500m, 0.055m, 48, 872.12m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000015", new Quote("00000000-0000-4000-8000-000000000015", 40000m, 0.06m, 60, 773.31m, "Accepted")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000016", new Quote("00000000-0000-4000-8000-000000000016", 42500m, 0.065m, 12, 3667.6m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000017", new Quote("00000000-0000-4000-8000-000000000017", 45000m, 0.03m, 24, 1934.15m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000018", new Quote("00000000-0000-4000-8000-000000000018", 47500m, 0.035m, 36, 1391.85m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000019", new Quote("00000000-0000-4000-8000-000000000019", 50000m, 0.04m, 48, 1128.95m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000020", new Quote("00000000-0000-4000-8000-000000000020", 52500m, 0.045m, 60, 978.76m, "Accepted")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000021", new Quote("00000000-0000-4000-8000-000000000021", 55000m, 0.05m, 12, 4708.41m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000022", new Quote("00000000-0000-4000-8000-000000000022", 57500m, 0.055m, 24, 2535.5m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000023", new Quote("00000000-0000-4000-8000-000000000023", 60000m, 0.06m, 36, 1825.32m, "Open")),
        new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000024", new Quote("00000000-0000-4000-8000-000000000024", 62500m, 0.065m, 48, 1482.18m, "Open")),
    });
    private static readonly ConcurrentDictionary<string, string> acceptances = new(new[]
    {
        new KeyValuePair<string, string>("00000000-0000-4000-8000-000000000005", "2026-11-30T15:00:00Z"),
        new KeyValuePair<string, string>("00000000-0000-4000-8000-000000000010", "2026-11-30T15:00:00Z"),
        new KeyValuePair<string, string>("00000000-0000-4000-8000-000000000015", "2026-11-30T15:00:00Z"),
        new KeyValuePair<string, string>("00000000-0000-4000-8000-000000000020", "2026-11-30T15:00:00Z"),
    });

    // Sorted by Id, so every request sees the same order. A dictionary doesn't keep an order of its own.
    public static IReadOnlyList<Quote> All() => quotes.Values.OrderBy(quote => quote.Id, StringComparer.Ordinal).ToList();

    public static Quote? Find(string quoteId) => quotes.TryGetValue(quoteId, out var quote) ? quote : null;

    public static Quote Add(decimal amount, decimal annualRate, int termMonths, decimal payment)
    {
        var quote = new Quote(Guid.NewGuid().ToString(), amount, annualRate, termMonths, payment, "Open");
        quotes[quote.Id] = quote;
        return quote;
    }

    public static Quote? Replace(string quoteId, decimal amount, decimal annualRate, int termMonths, decimal payment)
    {
        if (!quotes.TryGetValue(quoteId, out var existing))
        {
            return null;
        }
        var updated = existing with { Amount = amount, AnnualRate = annualRate, TermMonths = termMonths, MonthlyPayment = payment };
        quotes[quoteId] = updated;
        return updated;
    }

    public static bool Remove(string quoteId)
    {
        acceptances.TryRemove(quoteId, out _);
        return quotes.TryRemove(quoteId, out _);
    }

    public static void Accept(string quoteId, string acceptedAt)
    {
        if (quotes.TryGetValue(quoteId, out var quote))
        {
            quotes[quoteId] = quote with { Status = "Accepted" };
        }
        acceptances[quoteId] = acceptedAt;
    }

    public static string? AcceptedAt(string quoteId) => acceptances.TryGetValue(quoteId, out var stamp) ? stamp : null;
}
```

### `minimal/Requests.cs`

```csharp
using System.Text.Json;
using Microsoft.AspNetCore.Http;

namespace LoanCalculator.Ch15.Minimal;

// Checks on the request body and RequestId. Each check adds its messages to the errors list,
// so one response reports every problem.
public static class Requests
{
    // Checks that each loan term is present and a number. A missing term, or one of the wrong type, adds its message.
    public static List<string> CheckTerms(JsonElement body)
    {
        var errors = new List<string>();
        foreach (string name in new[] { "Amount", "AnnualRate", "TermMonths" })
        {
            if (!body.TryGetProperty(name, out var value))
            {
                errors.Add($"{name} is required.");
            }
            else if (value.ValueKind != JsonValueKind.Number)
            {
                errors.Add($"{name} must be a number.");
            }
            else if (name == "TermMonths" && !value.TryGetInt32(out _))
            {
                errors.Add("TermMonths must be a whole number.");
            }
        }
        return errors;
    }

    public static bool IsJson(HttpRequest request) =>
        request.ContentType is not null
        && request.ContentType.StartsWith("application/json", StringComparison.OrdinalIgnoreCase);

    // Reads the body and parses it. Returns null when the body isn't a JSON object, and adds the reason to the errors.
    public static async Task<JsonElement?> ReadBodyAsync(HttpRequest request, List<string> errors)
    {
        using var reader = new StreamReader(request.Body, leaveOpen: true);
        string text = await reader.ReadToEndAsync();
        try
        {
            using var document = JsonDocument.Parse(text);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                errors.Add("The body must be a JSON object.");
                return null;
            }
            return document.RootElement.Clone();
        }
        catch (JsonException)
        {
            errors.Add("The body must be valid JSON.");
            return null;
        }
    }

    // RequestId must be a string that isn't empty or only spaces.
    public static string? ReadRequestId(JsonElement body, List<string> errors)
    {
        if (body.TryGetProperty("RequestId", out var element)
            && element.ValueKind == JsonValueKind.String
            && !string.IsNullOrWhiteSpace(element.GetString()))
        {
            return element.GetString();
        }
        errors.Add("RequestId is required.");
        return null;
    }
}
```

### `minimal/static/index.html`

```html
<!DOCTYPE html>
<html lang="en">
<head>
  <meta charset="utf-8">
  <title>Loan Calculator</title>
  <style>
    body { font-family: system-ui, -apple-system, "Segoe UI", sans-serif; max-width: 42rem; margin: 2.5rem auto; padding: 0 1.25rem; color: #1f2933; background: #f5f7fa; line-height: 1.5; }
    h1 { font-size: 1.75rem; margin: 0 0 1rem; }
    #status { background: #ffffff; border: 1px solid #d9e2ec; border-radius: 6px; padding: 1rem 1.25rem; }
    form { display: flex; flex-direction: column; gap: 1rem; max-width: 22rem; margin: 1.5rem 0; }
    label { display: flex; flex-direction: column; gap: 0.35rem; font-weight: 600; font-size: 0.95rem; }
    input { box-sizing: border-box; width: 100%; padding: 0.55rem 0.7rem; font: inherit; font-weight: 400; color: #1f2933; background: #ffffff; border: 1px solid #bcccdc; border-radius: 4px; }
    input:focus { outline: 2px solid #3b82f6; outline-offset: 1px; }
    button { align-self: flex-start; padding: 0.6rem 1.1rem; font: inherit; font-weight: 600; color: #ffffff; background: #1f5fbf; border: 0; border-radius: 4px; cursor: pointer; }
    button:hover { background: #184b99; }
    ul { padding-left: 1.25rem; }
    li { margin: 0.25rem 0; }
  </style>
</head>
<body>
  <h1>Loan Calculator</h1>
  <p id="status">The page is loaded. Your script has not run yet.</p>
  <script src="/static/main.js"></script>
</body>
</html>
```
