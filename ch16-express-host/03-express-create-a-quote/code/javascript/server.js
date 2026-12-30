// The reference server for the loan calculator in JavaScript, built on Express.
// Start it from your project folder with `node server.js`.
// It listens on http://127.0.0.1:5000.

import express from "express";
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

// Step 4 adds the checks. For now the body is trusted, so a bad body is not yet answered with an error.
app.post("/loan-quotes", (req, res) => {
  const body = readBody(req, res);
  if (body === null) return;
  const payment = monthlyPayment(body.Amount, body.AnnualRate, body.TermMonths);
  const quote = addQuote(body.Amount, body.AnnualRate, body.TermMonths, Number(payment.toString()));
  res.status(201).set("Location", `/loan-quotes/${quote.Id}`).json(answer(body.RequestId ?? null, view(quote)));
});

app.listen(5000, "127.0.0.1", () => {
  console.log("Now listening on http://127.0.0.1:5000");
});
