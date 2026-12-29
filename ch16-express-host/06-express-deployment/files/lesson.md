# Complete Files for Deploying the Express Host

Copy the files below into your project. They are complete, so each one replaces the copy you have from an earlier step.

### `server.js`

```javascript
// The Express host for the loan calculator. This step reads its address from the environment, so it can run on a real server.
// Start it from your project folder with `node server.js`.
// It listens on http://localhost:5000.
import { readFileSync } from "node:fs";
import express from "express";
import swaggerUi from "swagger-ui-express";
import { parse } from "yaml";
import { monthlyPayment } from "./loancalculator/payment.js";
import { validateTerms } from "./loancalculator/validation.js";
import { findQuote, addQuote } from "./store.js";

const app = express();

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

app.get("/", (req, res) => {
  res.type("text/plain").send("Loan Calculator reference server. Try GET /ping.");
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

### `store.js`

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

### `openapi.yaml`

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
