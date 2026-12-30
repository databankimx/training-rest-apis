// The reference server for the loan calculator in JavaScript, built on Express.
// Start it from your project folder with `node server.js`.
import express from "express";
import { monthlyPayment } from "./loancalculator/payment.js";
import { validateTerms } from "./loancalculator/validation.js";

const app = express();
app.disable("x-powered-by");

// Read every body as text. JSON.parse turns the text into an object when we need it.
app.use(express.text({ type: () => true, limit: "1mb" }));

// Every error answer goes through this helper, so every error has the same shape.
function rejected(res, status, requestId, errors) {
  const body = {};
  if (requestId !== null) body.RequestId = requestId;
  body.Success = false;
  body.Errors = errors;
  res.status(status).json(body);
}

// The one rule for RequestId: it must be text, and it can't be blank. The body and the URL both use it.
function isValidRequestId(value) {
  return typeof value === "string" && value.trim() !== "";
}

app.get("/", (req, res) => {
  res.type("text/plain").send("Loan Calculator reference server. Try GET /ping.");
});

app.get("/ping", (req, res) => {
  const stamp = new Date().toISOString().replace(/\.\d{3}Z$/, "Z");
  res.type("text/plain").send(`${stamp} - Loan Calculator is online`);
});

// POST /test checks the header, then the body, then RequestId before it uses them.
app.post("/test", (req, res) => {
  if (!req.is("application/json")) {
    return rejected(res, 415, null, ["The Content-Type must be application/json."]);
  }
  let body;
  try {
    body = JSON.parse(req.body);
  } catch {
    return rejected(res, 400, null, ["The body must be valid JSON."]);
  }
  if (body === null || typeof body !== "object" || Array.isArray(body)) {
    return rejected(res, 400, null, ["The body must be a JSON object."]);
  }
  const requestId = body.RequestId;
  if (!isValidRequestId(requestId)) {
    return rejected(res, 400, null, ["RequestId is required."]);
  }
  res.json({ RequestId: requestId, Success: true, Errors: [] });
});

// GET /test/:requestId takes RequestId from the address, and runs the same check.
app.get("/test/:requestId", (req, res) => {
  const requestId = req.params.requestId;
  if (!isValidRequestId(requestId)) {
    return rejected(res, 400, null, ["RequestId is required."]);
  }
  res.json({ RequestId: requestId, Success: true, Errors: [] });
});

// Checks that each term is present and is a number, and that TermMonths is a whole number.
// Returns one message for each problem found.
function checkTermsPresent(body) {
  const errors = [];
  for (const name of ["Amount", "AnnualRate", "TermMonths"]) {
    const value = body[name];
    if (value === undefined) {
      errors.push(`${name} is required.`);
    } else if (typeof value !== "number") {
      errors.push(`${name} must be a number.`);
    } else if (name === "TermMonths" && !Number.isInteger(value)) {
      errors.push("TermMonths must be a whole number.");
    }
  }
  return errors;
}

// POST /calculate-payment reads the loan terms from the body and works out the monthly payment.
app.post("/calculate-payment", (req, res) => {
  if (!req.is("application/json")) {
    return rejected(res, 415, null, ["The Content-Type must be application/json."]);
  }
  let body;
  try {
    body = JSON.parse(req.body);
  } catch {
    return rejected(res, 400, null, ["The body must be valid JSON."]);
  }
  if (body === null || typeof body !== "object" || Array.isArray(body)) {
    return rejected(res, 400, null, ["The body must be a JSON object."]);
  }
  if (body.RequestId !== undefined && !isValidRequestId(body.RequestId)) {
    return rejected(res, 400, null, ["RequestId must be text that isn't blank."]);
  }
  const termErrors = checkTermsPresent(body);
  if (termErrors.length > 0) {
    return rejected(res, 400, body.RequestId, termErrors);
  }
  const limitErrors = validateTerms(body.Amount, body.AnnualRate, body.TermMonths);
  if (limitErrors.length > 0) {
    return rejected(res, 400, body.RequestId, limitErrors);
  }
  const payment = monthlyPayment(body.Amount, body.AnnualRate, body.TermMonths);
  res.json({ RequestId: body.RequestId, Success: true, Errors: [], MonthlyPayment: Number(payment.toString()) });
});

app.listen(5000, "localhost", () => {
  console.log("Now listening on http://localhost:5000");
});
