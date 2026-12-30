# Complete Files for Open the Page from a File

Copy the files below into your project. They are complete, so each one replaces the copy you have from an earlier step. Each host has its own folder, and its files are named from that folder.

### `static/index.html (the same in every host folder)`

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

### `express/server.js`

```javascript
import { fileURLToPath } from "node:url";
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

// A page opened from a file calls this host from another origin, so the host says which methods and headers it accepts.
// Browsers ask first with an OPTIONS request, and this answers it.
app.use((req, res, next) => {
  res.set("Access-Control-Allow-Origin", "*");
  res.set("Access-Control-Allow-Methods", "GET, POST, OPTIONS");
  res.set("Access-Control-Allow-Headers", "Content-Type");
  if (req.method === "OPTIONS") return res.sendStatus(204);
  next();
});

// The page in the static folder: index.html at / and its scripts under /static.
const STATIC = fileURLToPath(new URL("./static", import.meta.url));
app.use("/static", express.static(STATIC));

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
  res.sendFile("index.html", { root: STATIC });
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

### `express/store.js`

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

### `express/seed-quotes.json`

```json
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

### `express/openapi.yaml`

```yaml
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

### `fastapi/ch15_reference_server/__init__.py`

```python
"""The reference server for the loan calculator in Python. It grows one chapter at a time."""
```

### `fastapi/ch15_reference_server/app.py`

```python
"""The FastAPI host for the loan calculator, in Python. This step adds Ping and Test.

Start it from your project folder with `python -m ch15_reference_server.app`.
It listens on http://localhost:5000.
"""
import json
import os
from datetime import datetime, timezone

import uvicorn
from fastapi import FastAPI, Request
from fastapi.responses import FileResponse
from fastapi.middleware.cors import CORSMiddleware
from fastapi.staticfiles import StaticFiles
from fastapi.responses import JSONResponse, PlainTextResponse

from fastapi.openapi.docs import get_swagger_ui_html
from loancalculator.payment import monthly_payment
from loancalculator.validation import validate_terms
from ch15_reference_server import store

app = FastAPI(title="Loan Calculator", version="1.0", description="Quotes for loans. Each quote has an Id, and you use that Id in its address.")

# A page opened from a file calls this host from another origin. These are the methods and headers the host accepts.
app.add_middleware(CORSMiddleware, allow_origins=["*"], allow_methods=["GET", "POST", "OPTIONS"], allow_headers=["Content-Type"])


def is_json(request: Request) -> bool:
    return request.headers.get("content-type", "").lower().startswith("application/json")


def rejected(status: int, request_id, errors: list) -> JSONResponse:
    body = {}
    if request_id is not None:
        body["RequestId"] = request_id
    body["Success"] = False
    body["Errors"] = errors
    return JSONResponse(body, status_code=status)


async def read_body(request: Request):
    """Reads a JSON object. Returns (body, None), or (None, the error answer)."""
    if not is_json(request):
        return None, rejected(415, None, ["The Content-Type must be application/json."])
    try:
        body = json.loads(await request.body())
    except ValueError:
        return None, rejected(400, None, ["The body must be valid JSON."])
    if not isinstance(body, dict):
        return None, rejected(400, None, ["The body must be a JSON object."])
    return body, None


def test_answer(request_id) -> JSONResponse:
    """The one answer both Test routes give: the same RequestId, back as a successful answer."""
    if not (isinstance(request_id, str) and request_id.strip()):
        return rejected(400, None, ["RequestId is required."])
    return JSONResponse({"RequestId": request_id, "Success": True, "Errors": []})


# The page in the static folder: index.html at / and its scripts under /static.
STATIC_DIR = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "static")
app.mount("/static", StaticFiles(directory=STATIC_DIR), name="static")


@app.get("/", include_in_schema=False)
def index():
    return FileResponse(os.path.join(STATIC_DIR, "index.html"))


@app.get("/ping")
def ping():
    stamp = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    return PlainTextResponse(f"{stamp} - Loan Calculator is online")


@app.post("/test")
async def test(request: Request):
    body, error = await read_body(request)
    if error is not None:
        return error
    return test_answer(body.get("RequestId"))


@app.get("/test/{request_id}")
def test_by_url(request_id: str):
    return test_answer(request_id)


def envelope(request_id, **data) -> dict:
    """The response base comes first, then the answer's own data. RequestId appears only when the request sent one."""
    answer = {} if request_id is None else {"RequestId": request_id}
    answer.update({"Success": True, "Errors": [], **data})
    return answer


def view(quote: dict) -> dict:
    """The quote as a caller sees it. TotalPaid is the monthly payment times the number of months, rounded to cents."""
    shown = dict(quote)
    shown["TotalPaid"] = round(float(quote["MonthlyPayment"]) * quote["TermMonths"], 2)
    return shown


def read_query_request_id(request: Request, errors: list) -> str | None:
    """A GET has no body, so RequestId comes from the query string. It's optional, but a blank one is refused."""
    if "RequestId" not in request.query_params:
        return None
    value = request.query_params["RequestId"]
    if value.strip():
        return value
    errors.append("RequestId must be text that isn't blank.")
    return None


@app.get("/loan-quotes/{quote_id}")
def get_quote(quote_id: str, request: Request):
    errors = []
    request_id = read_query_request_id(request, errors)
    if errors:
        return rejected(400, None, errors)
    quote = store.find(quote_id)
    if quote is None:
        return rejected(404, request_id, [f"No quote has the Id {quote_id}."])
    return JSONResponse(envelope(request_id, **view(quote)))


def read_request_id(body: dict, errors: list) -> str | None:
    """RequestId is optional in a body. When the body has one, it must be text that isn't blank."""
    if "RequestId" not in body:
        return None
    value = body["RequestId"]
    if isinstance(value, str) and value.strip():
        return value
    errors.append("RequestId must be text that isn't blank.")
    return None


def check_terms(body: dict, required: bool) -> list:
    """Checks that each term that's present is a number. When required is True, a missing term also adds its message."""
    errors = []
    for name in ("Amount", "AnnualRate", "TermMonths"):
        if name not in body:
            if required:
                errors.append(f"{name} is required.")
            continue
        value = body[name]
        if isinstance(value, bool) or not isinstance(value, (int, float)):
            errors.append(f"{name} must be a number.")
        elif name == "TermMonths" and not isinstance(value, int):
            errors.append("TermMonths must be a whole number.")
    return errors


@app.post("/loan-quotes")
async def create_quote(request: Request):
    body, error = await read_body(request)
    if error is not None:
        return error
    errors = []
    request_id = read_request_id(body, errors)
    if errors:
        return rejected(400, None, errors)
    errors = check_terms(body, required=True)
    if not errors:
        errors = validate_terms(body["Amount"], body["AnnualRate"], body["TermMonths"])
    if errors:
        return rejected(400, request_id, errors)
    payment = monthly_payment(body["Amount"], body["AnnualRate"], body["TermMonths"])
    quote = store.add(body["Amount"], body["AnnualRate"], body["TermMonths"], float(payment))
    headers = {"Location": f"/loan-quotes/{quote['Id']}"}
    return JSONResponse(envelope(request_id, **view(quote)), status_code=201, headers=headers)


# FastAPI serves its Swagger page at /docs and the description at /openapi.json. These two addresses answer the page too, so a browser that asks for them gets the same page.
@app.get("/docs/", include_in_schema=False)
@app.get("/docs/index.html", include_in_schema=False)
def docs_with_slash():
    return get_swagger_ui_html(openapi_url="/openapi.json", title="Loan Calculator")


if __name__ == "__main__":
    # PORT and HOST come from the environment on a real server. Without them, the host uses localhost and port 5000.
    port = int(os.environ.get("PORT", "5000"))
    host = os.environ.get("HOST", "localhost")
    uvicorn.run(app, host=host, port=port)
```

### `fastapi/ch15_reference_server/store.py`

```python
"""The in-memory store for loan quotes. It lives as long as the server process does."""
import json
import uuid
from pathlib import Path

# The quote that is here when the server starts. The lessons use its Id, so each request has a quote to work on.
SEED_ID = "7c9e6679-7425-40de-944b-e07fc1f90ae7"
# The quotes the store holds when the server starts. They come from seed-quotes.json, so every lesson starts from the same data.
SEED_FILE = Path(__file__).parent / "seed-quotes.json"
_quotes: dict[str, dict] = {quote["Id"]: quote for quote in json.loads(SEED_FILE.read_text(encoding="utf-8"))}


def all_quotes() -> list[dict]:
    return list(_quotes.values())


def find(quote_id: str) -> dict | None:
    return _quotes.get(quote_id)


def replace(quote_id: str, amount, annual_rate, term_months, payment: float) -> dict:
    quote = {
        "Id": quote_id,
        "Amount": amount,
        "AnnualRate": annual_rate,
        "TermMonths": term_months,
        "MonthlyPayment": payment,
        "Status": _quotes[quote_id]["Status"],
    }
    _quotes[quote_id] = quote
    return quote


def remove(quote_id: str) -> bool:
    return _quotes.pop(quote_id, None) is not None


def accept(quote_id: str) -> dict:
    quote = {**_quotes[quote_id], "Status": "Accepted"}
    _quotes[quote_id] = quote
    return quote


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
```

### `fastapi/ch15_reference_server/seed-quotes.json`

```json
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

### `flask/ch15_reference_server/__init__.py`

```python

```

### `flask/ch15_reference_server/app.py`

```python
"""The Flask host for the loan calculator, in Python. This step reads the address from the environment.

Start it from your project folder with `python -m ch15_reference_server.app`.
It listens on http://localhost:5000.
"""
import json
import os
from datetime import datetime, timezone

from flask import Flask, Response, redirect, request
from flask_smorest import Api, Blueprint

from loancalculator.payment import monthly_payment
from loancalculator.validation import validate_terms

from ch15_reference_server import store

import os
from flask import send_from_directory

app = Flask(__name__, static_folder=None)

# A page opened from a file calls this host from another origin. Every answer says which methods and headers are accepted,
# and Flask's own answer to an OPTIONS request gets the same headers.
@app.after_request
def allow_page_from_file(response):
    response.headers["Access-Control-Allow-Origin"] = "*"
    response.headers["Access-Control-Allow-Methods"] = "GET, POST, OPTIONS"
    response.headers["Access-Control-Allow-Headers"] = "Content-Type"
    return response

# The page in the static folder: index.html at / and its scripts under /static.
STATIC_DIR = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "static")


@app.get("/static/<path:filename>")
def static_file(filename):
    return send_from_directory(STATIC_DIR, filename)

# The title, version and description become the top of the page at /docs.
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

# flask-smorest describes only the routes on blueprints, so every route in this host lives on one of these two.
host = Blueprint("host", __name__, description="Ping, Test, and the start page.")
loan_quotes = Blueprint("loan-quotes", __name__, description="Read and create loan quotes.")

# A response that is text is 200 with this content type. The example bodies below are what the Swagger page shows.
TEST_BODY = {"requestBody": {"required": True, "content": {"application/json": {"example": {"RequestId": "lesson-1"}}}}}
ERROR_SCHEMA = {"application/json": {"example": {"Success": False, "Errors": ["RequestId is required."]}}}
QUOTE_EXAMPLE = {"Success": True, "Errors": [], "Id": "7c9e6679-7425-40de-944b-e07fc1f90ae7", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12, "MonthlyPayment": 860.66, "TotalPaid": 10327.92, "Status": "Open"}
CREATE_EXAMPLE = {"RequestId": "lesson-1", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}


def is_json() -> bool:
    return request.headers.get("Content-Type", "").lower().startswith("application/json")


def json_response(body: dict, status: int = 200) -> Response:
    return Response(json.dumps(body), status=status, mimetype="application/json")


def rejected(status: int, request_id, errors: list) -> Response:
    body = {}
    if request_id is not None:
        body["RequestId"] = request_id
    body["Success"] = False
    body["Errors"] = errors
    return json_response(body, status)


def read_body():
    """Reads a JSON object. Returns (body, None), or (None, the error answer)."""
    if not is_json():
        return None, rejected(415, None, ["The Content-Type must be application/json."])
    try:
        body = json.loads(request.get_data())
    except ValueError:
        return None, rejected(400, None, ["The body must be valid JSON."])
    if not isinstance(body, dict):
        return None, rejected(400, None, ["The body must be a JSON object."])
    return body, None


def test_answer(request_id) -> Response:
    """The one answer both Test routes give: the same RequestId, back as a successful response."""
    if not (isinstance(request_id, str) and request_id.strip()):
        return rejected(400, None, ["RequestId is required."])
    return json_response({"RequestId": request_id, "Success": True, "Errors": []})


@host.route("/", methods=["GET"])
@host.doc(summary="The start page", responses={200: {"description": "A line of text that says to try the ping address."}})
def start_page():
    return send_from_directory(STATIC_DIR, "index.html")




@host.route("/ping", methods=["GET"])
@host.doc(summary="Check that the calculator is online", responses={200: {"description": "One line of text with the time and the name of the API.", "content": {"text/plain": {"schema": {"type": "string"}}}}})
def ping():
    stamp = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    return Response(f"{stamp} - Loan Calculator is online", mimetype="text/plain")


@host.route("/test", methods=["POST"])
@host.doc(summary="Send a RequestId in a JSON body and get it back", **TEST_BODY, responses={200: {"description": "The same RequestId, as a successful answer."}, 400: {"description": "The body isn't a JSON object, or the RequestId is missing.", "content": ERROR_SCHEMA}, 415: {"description": "The Content-Type isn't application/json.", "content": ERROR_SCHEMA}})
def test():
    body, error = read_body()
    if error is not None:
        return error
    return test_answer(body.get("RequestId"))


@host.route("/test/<request_id>", methods=["GET"])
@host.doc(summary="Send a RequestId in the address and get it back", responses={200: {"description": "The same RequestId, as a successful answer."}, 400: {"description": "The RequestId is blank.", "content": ERROR_SCHEMA}})
def test_by_url(request_id: str):
    return test_answer(request_id)


def envelope(request_id, **data) -> dict:
    """The response base comes first, then the answer's own data. RequestId appears only when the request sent one."""
    answer = {} if request_id is None else {"RequestId": request_id}
    answer.update({"Success": True, "Errors": [], **data})
    return answer


def view(quote: dict) -> dict:
    """The quote as a caller sees it. TotalPaid is the monthly payment times the number of months, rounded to cents."""
    shown = dict(quote)
    shown["TotalPaid"] = round(float(quote["MonthlyPayment"]) * quote["TermMonths"], 2)
    return shown


def read_query_request_id(errors: list) -> str | None:
    """A GET has no body, so RequestId comes from the query string. It's optional, but a blank one is refused."""
    if "RequestId" not in request.args:
        return None
    value = request.args["RequestId"]
    if value.strip():
        return value
    errors.append("RequestId must be text that isn't blank.")
    return None


def read_request_id(body: dict, errors: list) -> str | None:
    """RequestId is optional in a body. When the body has one, it must be text that isn't blank."""
    if "RequestId" not in body:
        return None
    value = body["RequestId"]
    if isinstance(value, str) and value.strip():
        return value
    errors.append("RequestId must be text that isn't blank.")
    return None


def check_terms(body: dict, required: bool) -> list:
    """Checks that each term that's present is a number. When required is True, a missing term also adds its message."""
    errors = []
    for name in ("Amount", "AnnualRate", "TermMonths"):
        if name not in body:
            if required:
                errors.append(f"{name} is required.")
            continue
        value = body[name]
        if isinstance(value, bool) or not isinstance(value, (int, float)):
            errors.append(f"{name} must be a number.")
        elif name == "TermMonths" and not isinstance(value, int):
            errors.append("TermMonths must be a whole number.")
    return errors


@loan_quotes.route("/loan-quotes/<quote_id>", methods=["GET"])
@loan_quotes.doc(summary="Read one loan quote", responses={200: {"description": "The quote.", "content": {"application/json": {"example": QUOTE_EXAMPLE}}}, 400: {"description": "The RequestId in the query string is blank.", "content": ERROR_SCHEMA}, 404: {"description": "No quote has that Id.", "content": ERROR_SCHEMA}})
def get_quote(quote_id: str):
    errors = []
    request_id = read_query_request_id(errors)
    if errors:
        return rejected(400, None, errors)
    quote = store.find(quote_id)
    if quote is None:
        return rejected(404, request_id, [f"No quote has the Id {quote_id}."])
    return json_response(envelope(request_id, **view(quote)))


@loan_quotes.route("/loan-quotes", methods=["POST"])
@loan_quotes.doc(summary="Create a loan quote", requestBody={"required": True, "content": {"application/json": {"example": CREATE_EXAMPLE}}}, responses={201: {"description": "The new quote. The Location header holds its address.", "content": {"application/json": {"example": QUOTE_EXAMPLE}}}, 400: {"description": "A loan term is missing or outside its limits. Each problem is listed in Errors.", "content": ERROR_SCHEMA}, 415: {"description": "The Content-Type isn't application/json.", "content": ERROR_SCHEMA}})
def create_quote():
    body, error = read_body()
    if error is not None:
        return error
    errors = []
    request_id = read_request_id(body, errors)
    if errors:
        return rejected(400, None, errors)
    errors = check_terms(body, required=True)
    if not errors:
        errors = validate_terms(body["Amount"], body["AnnualRate"], body["TermMonths"])
    if errors:
        return rejected(400, request_id, errors)
    payment = monthly_payment(body["Amount"], body["AnnualRate"], body["TermMonths"])
    quote = store.add(body["Amount"], body["AnnualRate"], body["TermMonths"], float(payment))
    headers = {"Location": f"/loan-quotes/{quote['Id']}"}
    return Response(json.dumps(envelope(request_id, **view(quote))), status=201, mimetype="application/json", headers=headers)


# The blueprints join the app after their routes are defined, so the description sees all of them.
api.register_blueprint(host)
api.register_blueprint(loan_quotes)


# flask-smorest serves the page at /docs. The other two addresses send a browser on to it, so there is one page to keep.
@app.get("/docs/")
@app.get("/docs/index.html")
def docs_redirect():
    return redirect("/docs", code=301)


# PORT and HOST come from the environment on a real server. Without them, the host uses localhost and port 5000.
if __name__ == "__main__":
    app.run(host=os.environ.get("HOST", "localhost"), port=int(os.environ.get("PORT", "5000")))
```

### `flask/ch15_reference_server/store.py`

```python
"""The in-memory store for loan quotes. It lives as long as the server process does."""
import json
import uuid
from pathlib import Path

# The quote that is here when the server starts. The lessons use its Id, so each request has a quote to work on.
SEED_ID = "7c9e6679-7425-40de-944b-e07fc1f90ae7"
# The quotes the store holds when the server starts. They come from seed-quotes.json, so every lesson starts from the same data.
SEED_FILE = Path(__file__).parent / "seed-quotes.json"
_quotes: dict[str, dict] = {quote["Id"]: quote for quote in json.loads(SEED_FILE.read_text(encoding="utf-8"))}


def all_quotes() -> list[dict]:
    return list(_quotes.values())


def find(quote_id: str) -> dict | None:
    return _quotes.get(quote_id)


def replace(quote_id: str, amount, annual_rate, term_months, payment: float) -> dict:
    quote = {
        "Id": quote_id,
        "Amount": amount,
        "AnnualRate": annual_rate,
        "TermMonths": term_months,
        "MonthlyPayment": payment,
        "Status": _quotes[quote_id]["Status"],
    }
    _quotes[quote_id] = quote
    return quote


def remove(quote_id: str) -> bool:
    return _quotes.pop(quote_id, None) is not None


def accept(quote_id: str) -> dict:
    quote = {**_quotes[quote_id], "Status": "Accepted"}
    _quotes[quote_id] = quote
    return quote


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
```

### `flask/ch15_reference_server/seed-quotes.json`

```json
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

### `mvc/Program.cs`

```csharp
using Microsoft.Extensions.FileProviders;
using Microsoft.OpenApi;

// The reference server for the loan calculator on ASP.NET Core MVC, with controllers.
// Start it with `dotnet run` from the project folder. It listens on http://127.0.0.1:5000 unless PORT or HOST is set.
var builder = WebApplication.CreateBuilder(args);
// PORT and HOST come from the environment on a real server. Without them, the host uses 127.0.0.1 and port 5000.
string host = Environment.GetEnvironmentVariable("HOST") ?? "127.0.0.1";
string port = Environment.GetEnvironmentVariable("PORT") ?? "5000";
builder.WebHost.UseUrls($"http://{host}:{port}");

builder.Services.AddControllers().AddJsonOptions(options =>
{
    // Send property names exactly as they are written in C#.
    options.JsonSerializerOptions.PropertyNamingPolicy = null;
});

// Swagger writes the description from the routes and the ProducesResponseType attributes on them.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("openapi", new OpenApiInfo
    {
        Title = "Loan Calculator",
        Version = "1.0",
        Description = "Quotes for loans. Each quote has an Id, and you use that Id in its address.",
    });
});

builder.Services.AddCors();

var app = builder.Build();

// A page opened from a file calls this host from another origin, so the host allows any origin, method and header.
app.UseCors(policy => policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());

// The page in the static folder: index.html at / and its scripts under /static.
string staticFolder = Path.Combine(app.Environment.ContentRootPath, "static");
app.UseStaticFiles(new StaticFileOptions { FileProvider = new PhysicalFileProvider(staticFolder), RequestPath = "/static" });
app.MapGet("/", () => Results.File(Path.Combine(staticFolder, "index.html"), "text/html"));
app.MapControllers();
// Serve the description as JSON at /openapi.json.
app.UseSwagger(options => options.RouteTemplate = "{documentName}.json");
// Swagger UI reads the description and shows it at /docs.
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi.json", "Loan Calculator");
    options.RoutePrefix = "docs";
});
app.Run();
```

### `mvc/QuoteStore.cs`

```csharp
using System.Collections.Concurrent;
using System.IO;
using System.Text.Json;

namespace LoanCalculator.Ch15.Mvc;

// One stored loan quote. The record can't be changed in place, so a change makes a new copy of it.
public sealed record Quote(string Id, decimal Amount, decimal AnnualRate, int TermMonths, decimal MonthlyPayment, string Status);

// The in-memory store for loan quotes. It lives as long as the server process does.
// Each operation is safe on its own, but two operations that depend on each other can still interleave.
public static class QuoteStore
{
    // The quote that is here when the server starts. The lessons use its Id, so each request has a quote to work on.
    public const string SeedId = "7c9e6679-7425-40de-944b-e07fc1f90ae7";
    private static readonly ConcurrentDictionary<string, Quote> quotes = new(
        LoadSeed().Select(quote => new KeyValuePair<string, Quote>(quote.Id, quote)));

    // The quotes the store holds when the program starts. They come from seed-quotes.json, which is copied next to the program.
    private static List<Quote> LoadSeed()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "seed-quotes.json");
        return JsonSerializer.Deserialize<List<Quote>>(File.ReadAllText(path))!;
    }
    // The time each accepted quote was accepted, in UTC, keyed by quote Id. The acceptance read answers with it.
    public static readonly ConcurrentDictionary<string, string> AcceptedAt = new();

    public static IReadOnlyList<Quote> All() => quotes.Values.ToList();

    public static Quote? Find(string id) => quotes.TryGetValue(id, out var quote) ? quote : null;

    public static Quote Replace(string id, decimal amount, decimal annualRate, int termMonths, decimal payment)
    {
        var existing = quotes[id];
        var quote = new Quote(id, amount, annualRate, termMonths, payment, existing.Status);
        quotes[id] = quote;
        return quote;
    }

    public static bool Remove(string id) => quotes.TryRemove(id, out _);

    public static Quote Accept(string id)
    {
        var accepted = quotes[id] with { Status = "Accepted" };
        quotes[id] = accepted;
        AcceptedAt[id] = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", System.Globalization.CultureInfo.InvariantCulture);
        return accepted;
    }

    public static Quote Add(decimal amount, decimal annualRate, int termMonths, decimal payment)
    {
        var quote = new Quote(Guid.NewGuid().ToString(), amount, annualRate, termMonths, payment, "Open");
        quotes[quote.Id] = quote;
        return quote;
    }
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

    // RequestId is optional in a body. When the body has one, it must be a string that isn't empty or only spaces.
    // Returns null when there is none, or when it fails, and adds the message in the second case.
    public static string? ReadOptionalRequestId(JsonElement body, List<string> errors)
    {
        if (!body.TryGetProperty("RequestId", out var element))
        {
            return null;
        }
        if (element.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(element.GetString()))
        {
            return element.GetString();
        }
        errors.Add("RequestId must be text that isn't blank.");
        return null;
    }

    // The Test endpoints require RequestId: it must be a string that isn't empty or only spaces.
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

### `mvc/seed-quotes.json`

```json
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

### `mvc/Controllers/ApiControllerBase.cs`

```csharp
using LoanCalculator;
using Microsoft.AspNetCore.Mvc;

namespace LoanCalculator.Ch15.Mvc.Controllers;

// The shared answers for every controller. Each error answer is a response base with Success set to false.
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

// Ping, and the two Test routes. Both Test routes give the same answer.
public sealed class CoreController : ApiControllerBase
{

    [HttpGet("ping")]
    [ProducesResponseType(200)]
    public ContentResult Ping()
    {
        string stamp = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        return Content($"{stamp} - Loan Calculator is online", "text/plain");
    }

    [HttpPost("test")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(415)]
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
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    public IActionResult TestByUrl(string requestId) => Answer(requestId);

    // The one answer both Test routes give: the same RequestId, back as a successful response.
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

// The loan quote routes. The quotes live in the store, so they last only as long as the server runs.
public sealed class QuotesController : ApiControllerBase
{
    // The answer every quote route sends: the RequestId when there is one, then Success and Errors, then the quote's fields.
    private static Dictionary<string, object?> Answer(string? requestId, Quote quote)
    {
        var answer = new Dictionary<string, object?>();
        if (requestId is not null)
        {
            answer["RequestId"] = requestId;
        }
        answer["Success"] = true;
        answer["Errors"] = new List<string>();
        answer["Id"] = quote.Id;
        answer["Amount"] = quote.Amount;
        answer["AnnualRate"] = quote.AnnualRate;
        answer["TermMonths"] = quote.TermMonths;
        answer["MonthlyPayment"] = quote.MonthlyPayment;
        answer["Status"] = quote.Status;
        // TotalPaid is the monthly payment times the number of months, rounded to the cent.
        answer["TotalPaid"] = Math.Round(quote.MonthlyPayment * quote.TermMonths, 2);
        return answer;
    }

    [HttpGet("loan-quotes/{id}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public IActionResult GetQuote(string id)
    {
        string? requestId = null;
        if (Request.Query.TryGetValue("RequestId", out var values))
        {
            requestId = values.ToString();
            if (string.IsNullOrWhiteSpace(requestId))
            {
                return Rejected(400, null, new List<string> { "RequestId must be text that isn't blank." });
            }
        }
        Quote? quote = QuoteStore.Find(id);
        if (quote is null)
        {
            return Rejected(404, requestId, new List<string> { $"No quote has the Id {id}." });
        }
        return StatusCode(200, Answer(requestId, quote));
    }

    // Checks that each term is present and is a number. A missing term, or one of the wrong type, adds its message.
    private static List<string> CheckTerms(JsonElement body)
    {
        var errors = new List<string>();
        foreach (string name in new[] { "Amount", "AnnualRate", "TermMonths" })
        {
            if (!body.TryGetProperty(name, out var value))
            {
                errors.Add($"{name} is required.");
                continue;
            }
            if (value.ValueKind != JsonValueKind.Number)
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

    // Reads the body and the optional RequestId. Returns the error answer itself when something is wrong.
    private async Task<(JsonElement? Body, string? RequestId, IActionResult? Error)> ReadRequest()
    {
        if (!Requests.IsJson(Request))
        {
            return (null, null, RejectUnsupportedType());
        }
        var errors = new List<string>();
        var body = await Requests.ReadBodyAsync(Request, errors);
        if (body is null)
        {
            return (null, null, Rejected(400, null, errors));
        }
        string? requestId = Requests.ReadOptionalRequestId(body.Value, errors);
        if (errors.Count > 0)
        {
            return (null, null, Rejected(400, null, errors));
        }
        return (body, requestId, null);
    }

    [HttpPost("loan-quotes")]
    [ProducesResponseType(201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(415)]
    public async Task<IActionResult> CreateQuote()
    {
        var (body, requestId, error) = await ReadRequest();
        if (error is not null)
        {
            return error;
        }
        // Check that each term is present and is a number. Then check the rules, but only when the shapes are right.
        var errors = CheckTerms(body!.Value);
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        JsonElement terms = body.Value;
        decimal amount = terms.GetProperty("Amount").GetDecimal();
        decimal annualRate = terms.GetProperty("AnnualRate").GetDecimal();
        int termMonths = terms.GetProperty("TermMonths").GetInt32();
        errors = Validation.ValidateTerms(amount, annualRate, termMonths);
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        decimal payment = Payment.MonthlyPaymentFor(amount, annualRate, termMonths);
        Quote quote = QuoteStore.Add(amount, annualRate, termMonths, payment);
        Response.Headers.Location = $"/loan-quotes/{quote.Id}";
        return StatusCode(201, Answer(requestId, quote));
    }
}
```

### `minimal/Program.cs`

```csharp
using Microsoft.Extensions.FileProviders;
using System.Globalization;
using Microsoft.OpenApi;
using LoanCalculator;
using LoanCalculator.Ch15.Minimal;

// The Minimal API host, with its description. It listens on http://127.0.0.1:5000 unless PORT or HOST is set.
var builder = WebApplication.CreateBuilder(args);
// PORT and HOST come from the environment on a real server. Without them, the host uses 127.0.0.1 and port 5000.
string host = Environment.GetEnvironmentVariable("HOST") ?? "127.0.0.1";
string port = Environment.GetEnvironmentVariable("PORT") ?? "5000";
builder.WebHost.UseUrls($"http://{host}:{port}");

builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.PropertyNamingPolicy = null);

// Swashbuckle reads each route's metadata to build the description and the Swagger page.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("openapi", new OpenApiInfo
    {
        Title = "Loan Calculator",
        Version = "1.0",
        Description = "Quotes for loans. Each quote has an Id, and you use that Id in its address.",
    });
});

builder.Services.AddCors();

var app = builder.Build();

// A page opened from a file calls this host from another origin, so the host allows any origin, method and header.
app.UseCors(policy => policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());

// The page in the static folder: index.html at / and its scripts under /static.
string staticFolder = Path.Combine(app.Environment.ContentRootPath, "static");
app.UseStaticFiles(new StaticFileOptions { FileProvider = new PhysicalFileProvider(staticFolder), RequestPath = "/static" });
app.MapGet("/", () => Results.File(Path.Combine(staticFolder, "index.html"), "text/html"));

app.MapGet("/ping", () =>
{
    string stamp = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
    return Results.Text($"{stamp} - Loan Calculator is online", "text/plain");
})
    .WithSummary("Check that the calculator is online")
    .Produces(200);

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
})
    .WithSummary("Send a RequestId in a JSON body and get it back")
    .Produces(200)
    .Produces(400)
    .Produces(415);

app.MapGet("/test/{requestId}", (string requestId) => Answers.Echo(requestId))
    .WithSummary("Send a RequestId in the address and get it back")
    .Produces(200)
    .Produces(400);

app.MapGet("/loan-quotes/{id}", (string id, HttpRequest request) =>
{
    string? requestId = null;
    if (request.Query.TryGetValue("RequestId", out var values))
    {
        requestId = values.ToString();
        if (string.IsNullOrWhiteSpace(requestId))
        {
            return Answers.Rejected(400, null, new List<string> { "RequestId must be text that isn't blank." });
        }
    }
    Quote? quote = QuoteStore.Find(id);
    if (quote is null)
    {
        return Answers.Rejected(404, requestId, new List<string> { $"No quote has the Id {id}." });
    }
    return Results.Ok(Answers.QuoteBody(requestId, quote));
})
    .WithSummary("Read one loan quote by its Id")
    .Produces(200)
    .Produces(400)
    .Produces(404);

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
    string? requestId = Requests.ReadOptionalRequestId(body.Value, errors);
    if (errors.Count > 0)
    {
        return Answers.Rejected(400, null, errors);
    }
    errors = Checks.CheckTerms(body.Value);
    if (errors.Count > 0)
    {
        return Answers.Rejected(400, requestId, errors);
    }
    System.Text.Json.JsonElement terms = body.Value;
    decimal amount = terms.GetProperty("Amount").GetDecimal();
    decimal annualRate = terms.GetProperty("AnnualRate").GetDecimal();
    int termMonths = terms.GetProperty("TermMonths").GetInt32();
    errors = Validation.ValidateTerms(amount, annualRate, termMonths);
    if (errors.Count > 0)
    {
        return Answers.Rejected(400, requestId, errors);
    }
    decimal payment = Payment.MonthlyPaymentFor(amount, annualRate, termMonths);
    Quote quote = QuoteStore.Add(amount, annualRate, termMonths, payment);
    return Results.Created($"/loan-quotes/{quote.Id}", Answers.QuoteBody(requestId, quote));
})
    .WithSummary("Create a loan quote from its terms")
    .Produces(201)
    .Produces(400)
    .Produces(415);

app.UseSwagger(options => options.RouteTemplate = "{documentName}.json");
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi.json", "Loan Calculator");
    options.RoutePrefix = "docs";
});
app.Run();
```

### `minimal/Answers.cs`

```csharp
using LoanCalculator;

namespace LoanCalculator.Ch15.Minimal;

// The answers every route shares. Each error is built here, so its shape never changes.
public static class Answers
{
    public static IResult Rejected(int status, string? requestId, List<string> errors) =>
        Results.Json(new ResponseBase { RequestId = requestId, Success = false, Errors = errors }, statusCode: status);

    public static IResult UnsupportedType() =>
        Rejected(415, null, new List<string> { "The Content-Type must be application/json." });

    // The one answer both Test routes give: the same RequestId, back as a successful response.
    public static IResult Echo(string? requestId)
    {
        if (string.IsNullOrWhiteSpace(requestId))
        {
            return Rejected(400, null, new List<string> { "RequestId is required." });
        }
        return Results.Ok(new ResponseBase { RequestId = requestId, Success = true });
    }

    // The fields of a quote, with the RequestId first when there is one. Every quote route uses this shape.
    public static Dictionary<string, object?> QuoteBody(string? requestId, Quote quote)
    {
        var answer = new Dictionary<string, object?>();
        if (requestId is not null)
        {
            answer["RequestId"] = requestId;
        }
        answer["Success"] = true;
        answer["Errors"] = new List<string>();
        answer["Id"] = quote.Id;
        answer["Amount"] = quote.Amount;
        answer["AnnualRate"] = quote.AnnualRate;
        answer["TermMonths"] = quote.TermMonths;
        answer["MonthlyPayment"] = quote.MonthlyPayment;
        answer["Status"] = quote.Status;
        // TotalPaid is the monthly payment times the number of months, rounded to the cent.
        answer["TotalPaid"] = Math.Round(quote.MonthlyPayment * quote.TermMonths, 2);
        return answer;
    }
}
```

### `minimal/Checks.cs`

```csharp
using System.Text.Json;

namespace LoanCalculator.Ch15.Minimal;

// Checks that the body's terms are present and are numbers. A missing term, or one of the wrong type, adds its message.
public static class Checks
{
    public static List<string> CheckTerms(JsonElement body)
    {
        var errors = new List<string>();
        foreach (string name in new[] { "Amount", "AnnualRate", "TermMonths" })
        {
            if (!body.TryGetProperty(name, out var value))
            {
                errors.Add($"{name} is required.");
                continue;
            }
            if (value.ValueKind != JsonValueKind.Number)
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

    // RequestId is optional in a body. When the body has one, it must be a string that isn't empty or only spaces.
    // Returns null when there is none, or when it fails, and adds the message in the second case.
    public static string? ReadOptionalRequestId(JsonElement body, List<string> errors)
    {
        if (!body.TryGetProperty("RequestId", out var element))
        {
            return null;
        }
        if (element.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(element.GetString()))
        {
            return element.GetString();
        }
        errors.Add("RequestId must be text that isn't blank.");
        return null;
    }

    // The Test endpoints require RequestId: it must be a string that isn't empty or only spaces.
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

### `minimal/QuoteStore.cs`

```csharp
using System.Collections.Concurrent;
using System.IO;
using System.Text.Json;

namespace LoanCalculator.Ch15.Minimal;

// One stored loan quote. The record can't be changed in place, so a change makes a new copy of it.
public sealed record Quote(string Id, decimal Amount, decimal AnnualRate, int TermMonths, decimal MonthlyPayment, string Status);

// The in-memory store for loan quotes. It lives as long as the server process does.
// Each operation is safe on its own, but two operations that depend on each other can still interleave.
public static class QuoteStore
{
    // The quote that is here when the server starts. The lessons use its Id, so each request has a quote to work on.
    public const string SeedId = "7c9e6679-7425-40de-944b-e07fc1f90ae7";
    private static readonly ConcurrentDictionary<string, Quote> quotes = new(
        LoadSeed().Select(quote => new KeyValuePair<string, Quote>(quote.Id, quote)));

    // The quotes the store holds when the program starts. They come from seed-quotes.json, which is copied next to the program.
    private static List<Quote> LoadSeed()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "seed-quotes.json");
        return JsonSerializer.Deserialize<List<Quote>>(File.ReadAllText(path))!;
    }
    // The time each accepted quote was accepted, in UTC, keyed by quote Id. The acceptance read answers with it.
    public static readonly ConcurrentDictionary<string, string> AcceptedAt = new();

    public static IReadOnlyList<Quote> All() => quotes.Values.ToList();

    public static Quote? Find(string id) => quotes.TryGetValue(id, out var quote) ? quote : null;

    public static Quote Replace(string id, decimal amount, decimal annualRate, int termMonths, decimal payment)
    {
        var existing = quotes[id];
        var quote = new Quote(id, amount, annualRate, termMonths, payment, existing.Status);
        quotes[id] = quote;
        return quote;
    }

    public static bool Remove(string id) => quotes.TryRemove(id, out _);

    public static Quote Accept(string id)
    {
        var accepted = quotes[id] with { Status = "Accepted" };
        quotes[id] = accepted;
        AcceptedAt[id] = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", System.Globalization.CultureInfo.InvariantCulture);
        return accepted;
    }

    public static Quote Add(decimal amount, decimal annualRate, int termMonths, decimal payment)
    {
        var quote = new Quote(Guid.NewGuid().ToString(), amount, annualRate, termMonths, payment, "Open");
        quotes[quote.Id] = quote;
        return quote;
    }
}
```

### `minimal/seed-quotes.json`

```json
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

