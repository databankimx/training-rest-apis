import { readFileSync } from "node:fs";
import { parse } from "yaml";
import swaggerUi from "swagger-ui-express";
// The reference server for the loan calculator in JavaScript, built on Express.
// Start it from your project folder with `node server.js`.
// It listens on http://localhost:5000.
import { createHash } from "node:crypto";
import express from "express";
import { monthlyPayment } from "./loancalculator/payment.js";
import { validateTerms } from "./loancalculator/validation.js";
import { acceptQuote, addQuote, allQuotes, findQuote, removeQuote, replaceQuote } from "./store.js";

const app = express();
app.disable("x-powered-by");

// Express adds an ETag of its own unless told not to. This server writes its own, so Express's is turned off.
app.set("etag", false);

// How long a client may keep a copy of an answer. The routes that send copies set this header.
const CACHE_HEADERS = { "Cache-Control": "max-age=60" };

// Saved answers, by Idempotency-Key. A retry with a key that was used before gets the saved answer back.
const SAVED_ANSWERS = new Map();

// An accept's answer is saved under a key that also names the quote, so a key can't replay another quote's accept.
const acceptKey = (quoteId, key) => `acceptance ${quoteId} ${key}`;

// How many creates one client may make in each 60-second window. The CREATE_LIMIT environment variable sets it.
const CREATE_LIMIT = Number(process.env.CREATE_LIMIT ?? 20);
const CREATE_WINDOW_MS = 60_000;
// Each client's count and the start of its window. A client is named by its X-Client-Id header, or "anonymous".
const CREATE_COUNTS = new Map();

// A fingerprint of the quote's fields. It changes when any field changes.
function quoteEtag(quote, version = "1") {
  let text = [quote.Id, quote.Amount.toFixed(2), quote.AnnualRate.toFixed(4), String(quote.TermMonths), quote.MonthlyPayment.toFixed(2), quote.Status].join("|");
  if (version !== "1") text = `v${version}|${text}`;
  return `"${createHash("sha256").update(text).digest("hex").slice(0, 16)}"`;
}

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

// The version comes from the URL, such as /v1/loan-quotes. It is taken out of the path, so the routes never see it.
app.use((req, res, next) => {
  const match = /^\/v(\d+)(?=\/|$)/.exec(req.url);
  if (match) {
    // A version the server doesn't have is refused. The answer names the versions that exist.
    if (match[1] !== "1" && match[1] !== "2") {
      return rejected(res, 404, null, [`There is no version v${match[1]}. The supported versions are v1 and v2.`]);
    }
    res.locals.apiVersion = match[1];
    req.url = req.url.slice(match[0].length) || "/";
  } else {
    // With no version in the address, the API-Version header picks one. A header with any other value is refused.
    const header = req.get("API-Version");
    if (header && header !== "1" && header !== "2") {
      return rejected(res, 400, null, ["API-Version must be 1 or 2."]);
    }
    res.locals.apiVersion = header === "1" || header === "2" ? header : "1";
  }
  // Vary tells a cache that the answer depends on the API-Version header.
  res.set("Vary", "API-Version");
  next();
});

// The description of the API, written by hand in openapi.yaml. It is served as JSON at /openapi.json.
const openapiDocument = parse(readFileSync(new URL("./openapi.yaml", import.meta.url), "utf8"));
app.get("/openapi.json", (req, res) => res.json(openapiDocument));
// The page has to answer each address a browser might use. Register those first, so /docs/index.html can't reach the stock page in swagger-ui-express, which points at the petstore sample.
app.get(["/docs", "/docs/", "/docs/index.html"], swaggerUi.setup(openapiDocument));
app.use("/docs", swaggerUi.serve, swaggerUi.setup(openapiDocument));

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

// Checks that each loan term is present and a number. A missing term, or one of the wrong type, adds its message.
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

// POST /calculate-payment checks the body and the loan terms, and then works out the monthly payment.
app.post("/calculate-payment", (req, res) => {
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
  const requestErrors = [];
  const requestId = readRequestId(body, requestErrors);
  if (requestErrors.length > 0) return rejected(res, 400, null, requestErrors);
  let errors = checkTermsPresent(body);
  if (errors.length === 0) errors = validateTerms(body.Amount, body.AnnualRate, body.TermMonths);
  if (errors.length > 0) return rejected(res, 400, requestId, errors);
  const payment = monthlyPayment(body.Amount, body.AnnualRate, body.TermMonths);
  res.json({ ...answer(requestId, {}), MonthlyPayment: Number(payment.toString()) });
});

// The loan quote endpoints. The quotes live in the store, so they last only as long as the server runs.
// The response base comes first, then the answer's own data. RequestId appears only when the request sent one.
function answer(requestId, data) {
  const base = requestId === null ? {} : { RequestId: requestId };
  return { ...base, Success: true, Errors: [], ...data };
}

// RequestId is optional in a body. When the body has one, it must be text that isn't blank.
function readRequestId(body, errors) {
  if (!("RequestId" in body)) return null;
  const value = body.RequestId;
  if (typeof value === "string" && value.trim() !== "") return value;
  errors.push("RequestId must be text that isn't blank.");
  return null;
}

// A GET has no body, so RequestId comes from the query string. It's optional, with the same rule.
function readQueryRequestId(req, errors) {
  if (!("RequestId" in req.query)) return null;
  const value = req.query.RequestId;
  if (typeof value === "string" && value.trim() !== "") return value;
  errors.push("RequestId must be text that isn't blank.");
  return null;
}

// Checks each term that's present is a number. When required is true, a missing term also adds its message.
function checkTerms(body, required) {
  const errors = [];
  for (const name of ["Amount", "AnnualRate", "TermMonths"]) {
    if (!(name in body)) {
      if (required) errors.push(`${name} is required.`);
      continue;
    }
    const value = body[name];
    if (typeof value !== "number") errors.push(`${name} must be a number.`);
    else if (name === "TermMonths" && !Number.isInteger(value)) errors.push("TermMonths must be a whole number.");
  }
  return errors;
}

// Reads a JSON object. Returns the object, or null after it has written the error answer.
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

app.post("/loan-quotes", (req, res) => {
  // Read the body. readBody sends the error answer itself when the content type or the JSON is wrong.
  const body = readBody(req, res);
  if (body === null) return;
  // Check the optional RequestId. If it's present, it must be text that isn't blank.
  const errors = [];
  const requestId = readRequestId(body, errors);
  if (errors.length > 0) return rejected(res, 400, null, errors);
  // Check that each term is present and is a number. Then check the rules, but only when the shapes are right.
  let problems = checkTerms(body, true);
  if (problems.length === 0) problems = validateTerms(body.Amount, body.AnnualRate, body.TermMonths);
  if (problems.length > 0) return rejected(res, 400, requestId, problems);
  // The Idempotency-Key is read after the body is checked, so an invalid request is never saved.
  // The fingerprint stands for the request: the amount, the rate, and the term. Two requests with the same values match.
  const fingerprint = [Number(body.Amount).toFixed(2), Number(body.AnnualRate).toFixed(4), Number(body.TermMonths)].join("|");
  const key = req.get("Idempotency-Key");
  if (key !== undefined) {
    if (key.trim() === "") return rejected(res, 400, requestId, ["Idempotency-Key must be text that isn't blank."]);
    const saved = SAVED_ANSWERS.get(key);
    // The same key with a different request is a mistake, so refuse it. Nothing is replayed or created.
    if (saved && saved.fingerprint !== fingerprint) return rejected(res, 422, requestId, ["This Idempotency-Key was already used for a different request."]);
    // This key was used before for the same request, so send back the saved answer. Nothing new is created.
    if (saved) return res.status(saved.status).set(saved.headers).json(saved.body);
  }
  // Count this create against the client's window. A full window answers 429 with Retry-After and creates nothing.
  const client = req.get("X-Client-Id") ?? "anonymous";
  const now = Date.now();
  let windowState = CREATE_COUNTS.get(client);
  if (!windowState || now - windowState.started >= CREATE_WINDOW_MS) windowState = { count: 0, started: now };
  if (windowState.count >= CREATE_LIMIT) {
    res.set("Retry-After", String(Math.ceil((windowState.started + CREATE_WINDOW_MS - now) / 1000)));
    return rejected(res, 429, requestId, ["Too many quotes were created in a short time. Wait, then try again."]);
  }
  windowState.count += 1;
  CREATE_COUNTS.set(client, windowState);
  // Work out the payment, then store the new quote. Its status starts as Open.
  const payment = monthlyPayment(body.Amount, body.AnnualRate, body.TermMonths);
  const quote = addQuote(body.Amount, body.AnnualRate, body.TermMonths, Number(payment.toString()));
  // Answer 201 Created, and point the Location header at the new quote.
  // Save the answer under the key, if there is one, then answer 201 Created.
  const headers = { Location: `/loan-quotes/${quote.Id}` };
  const answerBody = answer(requestId, view(quote, res.locals.apiVersion));
  if (key !== undefined) SAVED_ANSWERS.set(key, { status: 201, headers, body: answerBody, fingerprint });
  res.status(201).set(headers).json(answerBody);
});

const SORT_FIELDS = ["Id", "Amount", "AnnualRate", "TermMonths", "MonthlyPayment"];
const SORT_MESSAGE = "sort must be Id, Amount, AnnualRate, TermMonths, or MonthlyPayment, with an optional leading -.";
const LIST_QUERY_NAMES = ["sort", "page", "pageSize", "after", "Status", "TermMonths", "AmountMin", "AmountMax", "fields", "RequestId"];
const QUOTE_FIELDS = ["Id", "Amount", "AnnualRate", "TermMonths", "MonthlyPayment", "Status", "TotalPaid"];
const FIELDS_BLANK_MESSAGE = "fields must name at least one field.";

// The quote as a caller sees it. Every version adds TotalPaid, the monthly payment times the number of months.
function view(quote, version) {
  const shown = { ...quote, TotalPaid: Number((quote.MonthlyPayment * quote.TermMonths).toFixed(2)) };
  // Version 2 calls the payment PaymentAmount. The stored quote keeps its own name.
  if (version === "2") {
    shown.PaymentAmount = shown.MonthlyPayment;
    delete shown.MonthlyPayment;
  }
  return shown;
}

// The field names a version shows, for the fields query. Version 2 calls MonthlyPayment PaymentAmount.
function fieldNames(version) {
  return QUOTE_FIELDS.map((name) => (version === "2" && name === "MonthlyPayment" ? "PaymentAmount" : name));
}

// The fields to show for one quote. With no fields asked for (null), the whole quote shows.
function pick(quote, names) {
  if (names === null) return quote;
  return Object.fromEntries(names.map((name) => [name, quote[name]]));
}
const AMOUNT_MIN_MESSAGE = "AmountMin must be a number.";
const AMOUNT_MAX_MESSAGE = "AmountMax must be a number.";
const RANGE_MESSAGE = "AmountMin can't be more than AmountMax.";

// Return the number the caller sent, or null when the text isn't a finite number.
function parseAmount(text) {
  const value = String(text).trim() === "" ? NaN : Number(text);
  return Number.isFinite(value) ? value : null;
}

const STATUS_MESSAGE = "Status must be Open or Accepted.";
const TERM_MESSAGE = "TermMonths must be a whole number.";

// Build the address of the next page. It keeps every query value the caller sent, except the paging values, which change.
function nextAddress(query, changes) {
  const params = new URLSearchParams();
  for (const [name, value] of Object.entries(query)) {
    if (!["page", "after", "pageSize"].includes(name)) params.set(name, String(value));
  }
  for (const [name, value] of Object.entries(changes)) params.set(name, String(value));
  return `/loan-quotes?${params}`;
}
const PAGE_MESSAGE = "page must be a whole number of 1 or more.";
const PAGE_SIZE_MESSAGE = "pageSize must be a whole number from 1 to 100.";
const AFTER_BLANK_MESSAGE = "after must be the Id of a quote, not blank.";
const AFTER_PAGE_MESSAGE = "after can't be used with page. Send only the Next address to move through the list.";
const AFTER_SORT_MESSAGE = "after works only in Id order. Leave out sort, or use sort=Id.";

function compareValues(a, b) {
  return a < b ? -1 : a > b ? 1 : 0;
}

// The list's own ETag is a fingerprint of the whole answer. A matching If-None-Match gets 304 with no body.
function cachedAnswer(req, res, payload) {
  const text = JSON.stringify(payload);
  const tag = `"${createHash("sha256").update(text).digest("hex").slice(0, 16)}"`;
  res.set({ ...CACHE_HEADERS, ETag: tag });
  if (req.get("If-None-Match") === tag) return res.status(304).end();
  return res.type("application/json").send(text);
}

app.get("/loan-quotes", (req, res) => {
  // The RequestId comes from the query string. It's optional.
  const errors = [];
  const requestId = readQueryRequestId(req, errors);
  if (errors.length > 0) return rejected(res, 400, null, errors);
  // sort names the field to order by. A leading - sorts descending. The default is Id.
  const sortValue = req.query.sort ?? "Id";
  const descending = typeof sortValue === "string" && sortValue.startsWith("-");
  const field = descending ? sortValue.slice(1) : sortValue;
  if (typeof sortValue !== "string" || !SORT_FIELDS.includes(field)) return rejected(res, 400, requestId, [SORT_MESSAGE]);
  // Order by Id first, so ties keep the Id order. Array.sort is stable, so the second sort keeps that order.
  // Each query name must be one the list takes. A name it doesn't know is refused, so a typo can't pass silently.
  for (const name of Object.keys(req.query)) {
    if (!LIST_QUERY_NAMES.includes(name)) return rejected(res, 400, requestId, [`${name} is not a query name the list takes.`]);
  }
  // fields picks which fields each quote shows. Id always comes first, even when the caller leaves it out.
  let wanted = null;
  if (req.query.fields !== undefined) {
    const fieldsText = String(req.query.fields);
    if (fieldsText.trim() === "") return rejected(res, 400, requestId, [FIELDS_BLANK_MESSAGE]);
    wanted = ["Id"];
    for (const fieldName of fieldsText.split(",")) {
      if (!fieldNames(res.locals.apiVersion).includes(fieldName)) return rejected(res, 400, requestId, [`${fieldName} is not a field a quote has.`]);
      if (!wanted.includes(fieldName)) wanted.push(fieldName);
    }
  }
  // Filters keep only the quotes that match. They run before sorting and paging, so TotalCount counts matches only.
  let matching = [...allQuotes()];
  if (req.query.Status !== undefined) {
    if (req.query.Status !== "Open" && req.query.Status !== "Accepted") return rejected(res, 400, requestId, [STATUS_MESSAGE]);
    matching = matching.filter((quote) => quote.Status === req.query.Status);
  }
  if (req.query.TermMonths !== undefined) {
    const termText = String(req.query.TermMonths);
    if (!/^\d+$/.test(termText)) return rejected(res, 400, requestId, [TERM_MESSAGE]);
    matching = matching.filter((quote) => quote.TermMonths === Number(termText));
  }
  // AmountMin and AmountMax keep the quotes between two amounts, both included. Either one can be left out.
  const minimum = req.query.AmountMin === undefined ? null : parseAmount(req.query.AmountMin);
  if (req.query.AmountMin !== undefined && minimum === null) return rejected(res, 400, requestId, [AMOUNT_MIN_MESSAGE]);
  const maximum = req.query.AmountMax === undefined ? null : parseAmount(req.query.AmountMax);
  if (req.query.AmountMax !== undefined && maximum === null) return rejected(res, 400, requestId, [AMOUNT_MAX_MESSAGE]);
  if (minimum !== null && maximum !== null && minimum > maximum) return rejected(res, 400, requestId, [RANGE_MESSAGE]);
  if (minimum !== null) matching = matching.filter((quote) => quote.Amount >= minimum);
  if (maximum !== null) matching = matching.filter((quote) => quote.Amount <= maximum);
  const byId = matching.sort((a, b) => compareValues(a.Id, b.Id));
  const direction = descending ? -1 : 1;
  const ordered = byId.sort((a, b) => direction * compareValues(a[field], b[field]));
  // page picks which slice of the sorted list to answer, counting from 1. pageSize says how many quotes a slice holds.
  const pageText = String(req.query.page ?? "1");
  const pageSizeText = String(req.query.pageSize ?? "10");
  if (!/^\d+$/.test(pageText) || Number(pageText) < 1) return rejected(res, 400, requestId, [PAGE_MESSAGE]);
  if (!/^\d+$/.test(pageSizeText) || Number(pageSizeText) < 1 || Number(pageSizeText) > 100) return rejected(res, 400, requestId, [PAGE_SIZE_MESSAGE]);
  const page = Number(pageText);
  const pageSize = Number(pageSizeText);
  // after is a cursor: the Id of the last quote the caller saw. It works only in Id order, and it replaces page.
  if (req.query.after !== undefined) {
    const after = String(req.query.after);
    if (after.trim() === "") return rejected(res, 400, requestId, [AFTER_BLANK_MESSAGE]);
    if (req.query.page !== undefined) return rejected(res, 400, requestId, [AFTER_PAGE_MESSAGE]);
    if (req.query.sort !== undefined && sortValue !== "Id") return rejected(res, 400, requestId, [AFTER_SORT_MESSAGE]);
    // Ids are compared as text, which keeps the same order as the Id sort above.
    const remaining = byId.filter((quote) => quote.Id > after);
    const items = remaining.slice(0, pageSize);
    const next = remaining.length > pageSize ? nextAddress(req.query, { after: items[items.length - 1].Id, pageSize }) : null;
    return cachedAnswer(req, res, answer(requestId, { Quotes: items.map((quote) => pick(view(quote, res.locals.apiVersion), wanted)), Page: null, PageSize: pageSize, TotalCount: ordered.length, Next: next }));
  }
  // Skip the quotes on the earlier pages, then take one page's worth. A page past the end is empty.
  const start = (page - 1) * pageSize;
  const items = ordered.slice(start, start + pageSize);
  // Next is the address of the page after this one, or null on the last page. It keeps the sort and the page size.
  let next = null;
  if (start + pageSize < ordered.length) {
    next = nextAddress(req.query, { page: page + 1, pageSize });
  }
  cachedAnswer(req, res, answer(requestId, { Quotes: items.map((quote) => pick(view(quote, res.locals.apiVersion), wanted)), Page: page, PageSize: pageSize, TotalCount: ordered.length, Next: next }));
});

app.get("/loan-quotes/:id", (req, res) => {
  // A GET has no body, so the RequestId comes from the query string. It's optional.
  const errors = [];
  const requestId = readQueryRequestId(req, errors);
  if (errors.length > 0) return rejected(res, 400, null, errors);
  // Look up the quote by its Id. An undefined result means the store doesn't hold it.
  const quote = findQuote(req.params.id);
  if (!quote) return rejected(res, 404, requestId, [`No quote has the Id ${req.params.id}.`]);
  // Answer 200 OK with the quote. The header tells the client how long it may keep this copy.
  const tag = quoteEtag(quote, res.locals.apiVersion);
  res.set({ ...CACHE_HEADERS, ETag: tag });
  // If the client's copy has this ETag, nothing has changed. Answer 304 with no body.
  if (req.get("If-None-Match") === tag) return res.status(304).end();
  res.json(answer(requestId, view(quote, res.locals.apiVersion)));
});

// The accept time of each accepted quote, kept apart from the quote so the quote answer keeps its fields.
const ACCEPTED_AT = new Map();

app.put("/loan-quotes/:id", (req, res) => {
  // Read the body, as the create route does.
  const body = readBody(req, res);
  if (body === null) return;
  // Check the optional RequestId.
  const errors = [];
  const requestId = readRequestId(body, errors);
  if (errors.length > 0) return rejected(res, 400, null, errors);
  // The quote must exist before it can be changed.
  const quote = findQuote(req.params.id);
  if (!quote) return rejected(res, 404, requestId, [`No quote has the Id ${req.params.id}.`]);
  // An accepted quote can't be changed.
  if (quote.Status === "Accepted") return rejected(res, 409, requestId, ["An accepted quote can't be changed."]);
  // A PUT replaces all three terms, so check each one, then check the rules.
  let problems = checkTerms(body, true);
  if (problems.length === 0) problems = validateTerms(body.Amount, body.AnnualRate, body.TermMonths);
  if (problems.length > 0) return rejected(res, 400, requestId, problems);
  // Work out the payment for the new terms, and replace the quote. The status is kept.
  const payment = monthlyPayment(body.Amount, body.AnnualRate, body.TermMonths);
  const changed = replaceQuote(req.params.id, body.Amount, body.AnnualRate, body.TermMonths, Number(payment.toString()));
  // Answer 200 OK with the changed quote.
  res.json(answer(requestId, view(changed, res.locals.apiVersion)));
});

app.patch("/loan-quotes/:id", (req, res) => {
  // A PATCH changes only the terms it names. The terms it leaves out keep their current values.
  const body = readBody(req, res);
  if (body === null) return;
  const errors = [];
  const requestId = readRequestId(body, errors);
  if (errors.length > 0) return rejected(res, 400, null, errors);
  const quote = findQuote(req.params.id);
  if (!quote) return rejected(res, 404, requestId, [`No quote has the Id ${req.params.id}.`]);
  if (quote.Status === "Accepted") return rejected(res, 409, requestId, ["An accepted quote can't be changed."]);
  const problems = checkTerms(body, false);
  if (problems.length > 0) return rejected(res, 400, requestId, problems);
  const amount = body.Amount ?? quote.Amount;
  const annualRate = body.AnnualRate ?? quote.AnnualRate;
  const termMonths = body.TermMonths ?? quote.TermMonths;
  const rules = validateTerms(amount, annualRate, termMonths);
  if (rules.length > 0) return rejected(res, 400, requestId, rules);
  const payment = monthlyPayment(amount, annualRate, termMonths);
  const changed = replaceQuote(req.params.id, amount, annualRate, termMonths, Number(payment.toString()));
  res.json(answer(requestId, view(changed, res.locals.apiVersion)));
});

app.get("/loan-quotes/:id/acceptance", (req, res) => {
  // Answers with the accept time. A quote that was never accepted has no acceptance to read, so it answers 404.
  const errors = [];
  const requestId = readQueryRequestId(req, errors);
  if (errors.length > 0) return rejected(res, 400, null, errors);
  const stamp = ACCEPTED_AT.get(req.params.id);
  if (!findQuote(req.params.id) || stamp === undefined) return rejected(res, 404, requestId, ["No quote has been accepted with that Id."]);
  res.json(answer(requestId, { QuoteId: req.params.id, AcceptedAt: stamp }));
});

app.delete("/loan-quotes/:id", (req, res) => {
  // A DELETE has no body, so the RequestId comes from the query string. It's optional.
  const errors = [];
  const requestId = readQueryRequestId(req, errors);
  if (errors.length > 0) return rejected(res, 400, null, errors);
  // Remove the quote. removeQuote returns false when the store didn't hold it.
  if (!removeQuote(req.params.id)) return rejected(res, 404, requestId, [`No quote has the Id ${req.params.id}.`]);
  // A 204 has no body, so the RequestId goes in a header, and only when the request sent one.
  if (requestId !== null) res.set("RequestId", requestId);
  // Answer 204 No Content.
  res.status(204).end();
});

app.post("/loan-quotes/:id/acceptance", (req, res) => {
  // The body is optional. Read it only when the request sent one.
  let body = {};
  if (typeof req.body === "string" && req.body.trim() !== "") {
    body = readBody(req, res);
    if (body === null) return;
  }
  // Check the optional RequestId.
  const errors = [];
  const requestId = readRequestId(body, errors);
  if (errors.length > 0) return rejected(res, 400, null, errors);
  // An Idempotency-Key that was used for this accept before gets the saved answer back. This runs before the checks below, so a retry never fails them.
  const key = req.get("Idempotency-Key");
  if (key !== undefined) {
    if (key.trim() === "") return rejected(res, 400, requestId, ["Idempotency-Key must be text that isn't blank."]);
    const saved = SAVED_ANSWERS.get(acceptKey(req.params.id, key));
    if (saved) return res.status(saved.status).set(saved.headers).json(saved.body);
  }
  // The quote must exist.
  const quote = findQuote(req.params.id);
  if (!quote) return rejected(res, 404, requestId, [`No quote has the Id ${req.params.id}.`]);
  // If the client sent If-Match, it must hold the quote's current ETag. A changed quote answers 412 and accepts nothing.
  const tag = req.get("If-Match");
  if (tag !== undefined && tag !== quoteEtag(quote, res.locals.apiVersion)) return rejected(res, 412, requestId, ["The quote has changed since you last read it."]);
  // A quote can only be accepted once.
  if (quote.Status === "Accepted") return rejected(res, 409, requestId, ["This quote has already been accepted."]);
  // Accept the quote, and answer 200 OK with the accepted quote.
  // An accept changes the quote, so its answer must not be reused from a cache.
  res.set("Cache-Control", "no-cache");
  ACCEPTED_AT.set(req.params.id, new Date().toISOString().replace(/\.\d{3}Z$/, "Z"));
  const answerBody = answer(requestId, view(acceptQuote(req.params.id), res.locals.apiVersion));
  if (key !== undefined) SAVED_ANSWERS.set(acceptKey(req.params.id, key), { status: 200, headers: { "Cache-Control": "no-cache" }, body: answerBody });
  res.json(answerBody);
});

app.listen(5000, "localhost", () => {
  console.log("Now listening on http://localhost:5000");
});
