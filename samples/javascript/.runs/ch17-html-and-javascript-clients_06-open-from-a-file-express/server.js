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
