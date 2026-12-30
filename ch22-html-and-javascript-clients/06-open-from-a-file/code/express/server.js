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
