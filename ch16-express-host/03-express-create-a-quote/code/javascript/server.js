// The Express host for the loan calculator. This step adds the create route to Ping, Test and read-one.
// Start it from your project folder with `node server.js`.
// It listens on http://localhost:5000.
import express from "express";
import { monthlyPayment } from "./loancalculator/payment.js";
import { findQuote, addQuote } from "./store.js";

const app = express();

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

// Creates a quote from the terms in the body. The error answers come in the next step.
app.post("/loan-quotes", (req, res) => {
  const body = JSON.parse(req.body);
  const requestId = body.RequestId;
  const payment = Number(monthlyPayment(body.Amount, body.AnnualRate, body.TermMonths).toString());
  const quote = addQuote(body.Amount, body.AnnualRate, body.TermMonths, payment);
  res.status(201).set("Location", `/loan-quotes/${quote.Id}`).json(answer(requestId, withTotal(quote)));
});

app.listen(5000, "localhost", () => {
  console.log("Now listening on http://localhost:5000");
});
