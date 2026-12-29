// The reference server for the loan calculator in JavaScript, built on Express.
// Start it from your project folder with `node server.js`.
// It listens on http://localhost:5000.
import { readFileSync } from "node:fs";
import { createHash } from "node:crypto";
import swaggerUi from "swagger-ui-express";
import { parse } from "yaml";
import express from "express";
import { monthlyPayment } from "./loancalculator/payment.js";
import { validateTerms } from "./loancalculator/validation.js";
import { allQuotes, findQuote, addQuote, replaceQuote, removeQuote, acceptQuote, acceptedAt } from "./store.js";

const app = express();

// The description of the API, written by hand in openapi.yaml. It is served as JSON at /openapi.json.
const openapiDocument = parse(readFileSync(new URL("./openapi.yaml", import.meta.url), "utf8"));
app.get("/openapi.json", (req, res) => res.json(openapiDocument));
// The page has to answer each address a browser might use. Register those first, so /docs/index.html can't reach the stock page in swagger-ui-express, which points at the petstore sample.
app.get(["/docs", "/docs/", "/docs/index.html"], swaggerUi.setup(openapiDocument));
app.use("/docs", swaggerUi.serve, swaggerUi.setup(openapiDocument));

// Answers already given for an Idempotency-Key. A retried request gets the saved answer, not a second quote.
const idempotency = new Map();

// Creates are limited to 20 in any 60-second window. Retried requests with a saved answer don't count.
const CREATE_LIMIT = 20;
const CREATE_WINDOW_MS = 60000;
const createTimes = [];

function secondsUntilCreateAllowed() {
  const now = Date.now();
  while (createTimes.length > 0 && now - createTimes[0] >= CREATE_WINDOW_MS) createTimes.shift();
  if (createTimes.length < CREATE_LIMIT) return 0;
  return Math.max(1, Math.ceil((CREATE_WINDOW_MS - (now - createTimes[0])) / 1000));
}

// Express would add its own ETag to every answer. Turning that off lets this server make its own, so you can see how it works.
app.set("etag", false);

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
  const requestId = body.RequestId;
  if (typeof requestId !== "string" || requestId.trim() === "") {
    return rejected(res, 400, null, ["RequestId is required."]);
  }
  let errors = checkTermsPresent(body);
  if (errors.length === 0) errors = validateTerms(body.Amount, body.AnnualRate, body.TermMonths);
  if (errors.length > 0) return rejected(res, 400, requestId, errors);
  const payment = monthlyPayment(body.Amount, body.AnnualRate, body.TermMonths);
  res.json({ RequestId: requestId, Success: true, Errors: [], MonthlyPayment: Number(payment.toString()) });
});

// The versions this server answers. Version 1 is the only one so far.
const SUPPORTED_VERSIONS = ["1", "2"];

// Sends an error answer and returns true when the Api-Version header asks for a version this server doesn't have.
function badVersion(req, res) {
  const header = req.get("Api-Version");
  const urlVersion = req.path.startsWith("/v2/") ? "2" : req.path.startsWith("/v1/") ? "1" : undefined;
  if (header !== undefined && !SUPPORTED_VERSIONS.includes(header)) {
    rejected(res, 400, null, ["Api-Version must be 1 or 2."]);
    return true;
  }
  if (urlVersion !== undefined && header !== undefined && header !== urlVersion) {
    rejected(res, 400, null, ["The version in the URL and the Api-Version header must match."]);
    return true;
  }
  return false;
}

// Adds TotalPaid, the monthly payment times the number of months. A caller that doesn't read the field doesn't notice it.
function withTotal(quote) {
  return { ...quote, TotalPaid: Math.round(quote.MonthlyPayment * quote.TermMonths * 100) / 100 };
}

// The version a request asks for: the version in the URL, else the Api-Version header, else 1.
function versionOf(req) {
  if (req.path.startsWith("/v2/")) return "2";
  return req.get("Api-Version") ?? "1";
}

// Version 2 calls MonthlyPayment by the name Payment. Version 1 keeps the name it always had.
function forVersion(quote, version) {
  if (version !== "2" || !("MonthlyPayment" in quote)) return quote;
  const { MonthlyPayment, ...rest } = quote;
  return { ...rest, Payment: MonthlyPayment };
}

// The loan quote endpoints. The quotes live in the store, so they last only as long as the server runs.
// The response base comes first, then the answer's own data.
function answer(requestId, data) {
  return { RequestId: requestId, Success: true, Errors: [], ...data };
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

const SORTABLE = ["Id", "Amount", "AnnualRate", "TermMonths", "MonthlyPayment"];
const SORT_MESSAGE = "sort must be Id, Amount, AnnualRate, TermMonths or MonthlyPayment, with a - in front to reverse the order.";
const DEFAULT_PAGE_SIZE = 10;
const MAX_PAGE_SIZE = 100;

function parsePositive(text, name, fallback, maximum) {
  if (text === undefined || text === "") return { value: fallback, errors: [] };
  if (typeof text !== "string" || !/^\d+$/.test(text) || Number(text) < 1) {
    return { value: null, errors: [`${name} must be a whole number of 1 or more.`] };
  }
  if (maximum !== undefined && Number(text) > maximum) {
    return { value: null, errors: [`${name} must be ${maximum} or less.`] };
  }
  return { value: Number(text), errors: [] };
}

function compareValues(a, b) {
  return a < b ? -1 : a > b ? 1 : 0;
}

// Returns the quotes in the order asked for, or null when the field isn't one we can sort by.
// Sorting by Id first means quotes with the same value keep their Id order.
function sortQuotes(quotes, text) {
  if (text === undefined || text === "") return quotes;
  if (typeof text !== "string") return null;
  const descending = text.startsWith("-");
  const field = descending ? text.slice(1) : text;
  if (!SORTABLE.includes(field)) return null;
  const direction = descending ? -1 : 1;
  const byId = [...quotes].sort((a, b) => compareValues(a.Id, b.Id));
  return byId.sort((a, b) => direction * compareValues(a[field], b[field]));
}

const ALLOWED_QUERY = ["page", "pageSize", "sort", "after", "fields", "Status", "TermMonths", "minAmount", "maxAmount", "minMonthlyPayment", "maxMonthlyPayment"];

function parseNumber(text, name, errors) {
  const value = Number(text);
  if (text === "" || Number.isNaN(value)) {
    errors.push(`${name} must be a number.`);
    return null;
  }
  return value;
}

function rangeFilter(quotes, query, field, lowName, highName, errors) {
  const low = query[lowName] === undefined ? null : parseNumber(query[lowName], lowName, errors);
  const high = query[highName] === undefined ? null : parseNumber(query[highName], highName, errors);
  if (low !== null && high !== null && low > high) errors.push(`${lowName} can't be more than ${highName}.`);
  let result = quotes;
  if (low !== null) result = result.filter((quote) => quote[field] >= low);
  if (high !== null) result = result.filter((quote) => quote[field] <= high);
  return result;
}

// Each filter keeps only the quotes that match it. A filter with a value that breaks its rule adds an error.
function filterQuotes(quotes, query) {
  const errors = [];
  let result = quotes;
  if (query.Status !== undefined) result = result.filter((quote) => quote.Status === query.Status);
  if (query.TermMonths !== undefined) {
    if (/^\d+$/.test(query.TermMonths)) result = result.filter((quote) => quote.TermMonths === Number(query.TermMonths));
    else errors.push("TermMonths must be a whole number.");
  }
  result = rangeFilter(result, query, "Amount", "minAmount", "maxAmount", errors);
  result = rangeFilter(result, query, "MonthlyPayment", "minMonthlyPayment", "maxMonthlyPayment", errors);
  return { quotes: result, errors };
}

// The next page keeps every other query value the caller sent, and sets page last.
function nextPageLink(query, page) {
  const params = new URLSearchParams();
  for (const [name, value] of Object.entries(query)) {
    if (name !== "page") params.set(name, String(value));
  }
  params.set("page", String(page));
  return `/loan-quotes?${params.toString()}`;
}

const FIELDS = ["Id", "Amount", "AnnualRate", "TermMonths", "MonthlyPayment", "Status"];

// Each quote with only the requested fields. Id is always included.
function shapeQuotes(quotes, requested) {
  if (requested.length === 0) return quotes;
  const names = ["Id", ...requested.filter((name) => name !== "Id")];
  return quotes.map((quote) => Object.fromEntries(names.map((name) => [name, quote[name]])));
}

// The ETag is a fingerprint of the whole answer, so any change to the list changes it.
function cachedAnswer(req, res, payload) {
  const tag = `"${createHash("sha256").update(JSON.stringify(payload)).digest("hex").slice(0, 16)}"`;
  res.set({ "Cache-Control": "max-age=60", ETag: tag });
  if (req.get("If-None-Match") === tag) return res.status(304).end();
  return res.json(payload);
}

app.get(["/loan-quotes", "/v1/loan-quotes", "/v2/loan-quotes"], (req, res) => {
  if (badVersion(req, res)) return;
  const version = versionOf(req);
  const unknown = Object.keys(req.query).filter((name) => !ALLOWED_QUERY.includes(name));
  if (unknown.length > 0) return rejected(res, 400, null, unknown.map((name) => `Unknown query parameter: ${name}.`));
  const size = parsePositive(req.query.pageSize, "pageSize", DEFAULT_PAGE_SIZE, MAX_PAGE_SIZE);
  const filtered = filterQuotes(allQuotes(), req.query);
  const sorted = sortQuotes(filtered.quotes, req.query.sort);
  const requested = typeof req.query.fields === "string" ? req.query.fields.split(",").filter((name) => name !== "") : [];
  const fieldErrors = requested.filter((name) => !FIELDS.includes(name)).map((name) => `fields has an unknown name: ${name}.`);
  const errors = [...size.errors, ...filtered.errors, ...fieldErrors, ...(sorted === null ? [SORT_MESSAGE] : [])];
  if (errors.length > 0) return rejected(res, 400, null, errors);
  if ("after" in req.query) {
    if ("page" in req.query) return rejected(res, 400, null, ["Send either page or after, not both."]);
    const after = req.query.after;
    let start = 0;
    if (after !== "") {
      const index = sorted.findIndex((quote) => quote.Id === after);
      if (index < 0) return rejected(res, 400, null, ["after must be the Id of a quote on the list."]);
      start = index + 1;
    }
    const items = sorted.slice(start, start + size.value);
    const nextCursor = start + size.value < sorted.length && items.length > 0 ? items[items.length - 1].Id : null;
    return cachedAnswer(req, res, answer(null, { Quotes: shapeQuotes(items, requested).map((quote) => forVersion(quote, version)), PageSize: size.value, TotalCount: sorted.length, NextCursor: nextCursor }));
  }
  const page = parsePositive(req.query.page, "page", 1);
  if (page.errors.length > 0) return rejected(res, 400, null, page.errors);
  const start = (page.value - 1) * size.value;
  const lastPage = Math.max(1, Math.ceil(sorted.length / size.value));
  const next = page.value < lastPage ? nextPageLink(req.query, page.value + 1) : null;
  if (next !== null) res.set("Link", `<${next}>; rel="next"`);
  return cachedAnswer(req, res, answer(null, { Quotes: shapeQuotes(sorted.slice(start, start + size.value), requested).map((quote) => forVersion(quote, version)), Page: page.value, PageSize: size.value, TotalCount: sorted.length, Next: next }));
});

app.post(["/loan-quotes", "/v1/loan-quotes", "/v2/loan-quotes"], (req, res) => {
  if (badVersion(req, res)) return;
  const version = versionOf(req);
  const body = readBody(req, res);
  if (body === null) return;
  const requestId = body.RequestId;
  let errors = checkTerms(body, true);
  if (errors.length > 0) return rejected(res, 400, requestId, errors);
  errors = validateTerms(body.Amount, body.AnnualRate, body.TermMonths);
  if (errors.length > 0) return rejected(res, 422, requestId, errors);
  const key = req.get("Idempotency-Key");
  const fingerprint = JSON.stringify([body.Amount, body.AnnualRate, body.TermMonths, version]);
  if (key !== undefined && idempotency.has(key)) {
    const replay = idempotency.get(key);
    if (replay.fingerprint !== fingerprint) return rejected(res, 422, requestId, ["This Idempotency-Key was used with a different request."]);
    return res.status(replay.status).set(replay.headers).json(replay.answer);
  }
  const wait = secondsUntilCreateAllowed();
  if (wait > 0) {
    res.set("Retry-After", String(wait));
    return rejected(res, 429, requestId, ["Too many quotes were created recently. Wait for the Retry-After time, then try again."]);
  }
  const payment = Number(monthlyPayment(body.Amount, body.AnnualRate, body.TermMonths).toString());
  const quote = addQuote(body.Amount, body.AnnualRate, body.TermMonths, payment);
  createTimes.push(Date.now());
  const saved = { answer: answer(requestId, forVersion(withTotal(quote), version)), status: 201, headers: { Location: `/loan-quotes/${quote.Id}` }, fingerprint };
  if (key !== undefined) idempotency.set(key, saved);
  return res.status(saved.status).set(saved.headers).json(saved.answer);
});

// The ETag is a short fingerprint of the quote's fields, written the same way in every language.
function quoteEtag(quote) {
  const text = [quote.Id, quote.Amount.toFixed(2), quote.AnnualRate.toFixed(4), String(quote.TermMonths), quote.MonthlyPayment.toFixed(2), quote.Status].join("|");
  return `"${createHash("sha256").update(text).digest("hex").slice(0, 16)}"`;
}

app.get(["/loan-quotes/:quoteId", "/v1/loan-quotes/:quoteId", "/v2/loan-quotes/:quoteId"], (req, res) => {
  if (badVersion(req, res)) return;
  const version = versionOf(req);
  const quote = findQuote(req.params.quoteId);
  if (quote === null) return rejected(res, 404, null, ["No quote has that Id."]);
  const tag = quoteEtag(quote);
  res.set({ "Cache-Control": "max-age=60", ETag: tag, Vary: "Api-Version" });
  if (req.get("If-None-Match") === tag) return res.status(304).end();
  res.json(answer(null, forVersion(withTotal(quote), version)));
});

function changeQuote(req, res, quoteId, replacing) {
  const body = readBody(req, res);
  if (body === null) return;
  const requestId = body.RequestId;
  const quote = findQuote(quoteId);
  if (quote === null) return rejected(res, 404, requestId, ["No quote has that Id."]);
  if (quote.Status === "Accepted") {
    return rejected(res, 409, requestId, ["The quote has been accepted, so its terms can't change."]);
  }
  const errors = checkTerms(body, replacing);
  if (errors.length > 0) return rejected(res, 400, requestId, errors);
  const amount = body.Amount ?? quote.Amount;
  const annualRate = body.AnnualRate ?? quote.AnnualRate;
  const termMonths = body.TermMonths ?? quote.TermMonths;
  const rules = validateTerms(amount, annualRate, termMonths);
  if (rules.length > 0) return rejected(res, 422, requestId, rules);
  const payment = Number(monthlyPayment(amount, annualRate, termMonths).toString());
  const updated = replaceQuote(quoteId, amount, annualRate, termMonths, payment);
  res.json(answer(requestId, forVersion(withTotal(updated), versionOf(req))));
}

app.put("/loan-quotes/:quoteId", (req, res) => changeQuote(req, res, req.params.quoteId, true));
app.patch("/loan-quotes/:quoteId", (req, res) => changeQuote(req, res, req.params.quoteId, false));

app.delete("/loan-quotes/:quoteId", (req, res) => {
  if (!removeQuote(req.params.quoteId)) return rejected(res, 404, null, ["No quote has that Id."]);
  res.status(204).end();
});

app.post("/loan-quotes/:quoteId/acceptance", (req, res) => {
  const body = readBody(req, res);
  if (body === null) return;
  const requestId = body.RequestId;
  const quoteId = req.params.quoteId;
  const key = req.get("Idempotency-Key");
  const fingerprint = `accept:${quoteId}`;
  if (key !== undefined && idempotency.has(key)) {
    const replay = idempotency.get(key);
    if (replay.fingerprint !== fingerprint) return rejected(res, 422, requestId, ["This Idempotency-Key was used with a different request."]);
    return res.status(replay.status).set(replay.headers).json(replay.answer);
  }
  const quote = findQuote(quoteId);
  if (quote === null) return rejected(res, 404, requestId, ["No quote has that Id."]);
  const tag = req.get("If-Match");
  if (tag !== undefined && tag !== quoteEtag(quote)) return rejected(res, 412, requestId, ["The quote has changed since you last read it."]);
  if (acceptedAt(quoteId) !== null) return rejected(res, 409, requestId, ["The quote has already been accepted."]);
  const stamp = new Date().toISOString().replace(/\.\d{3}Z$/, "Z");
  acceptQuote(quoteId, stamp);
  const saved = {
    answer: answer(requestId, { QuoteId: quoteId, AcceptedAt: stamp }),
    status: 201,
    headers: { Location: `/loan-quotes/${quoteId}/acceptance` },
    fingerprint,
  };
  if (key !== undefined) idempotency.set(key, saved);
  return res.status(saved.status).set(saved.headers).json(saved.answer);
});

app.get("/loan-quotes/:quoteId/acceptance", (req, res) => {
  const stamp = acceptedAt(req.params.quoteId);
  if (stamp === null) return rejected(res, 404, null, ["No quote has been accepted with that Id."]);
  res.json(answer(null, { QuoteId: req.params.quoteId, AcceptedAt: stamp }));
});

app.listen(5000, "localhost", () => {
  console.log("Now listening on http://localhost:5000");
});
