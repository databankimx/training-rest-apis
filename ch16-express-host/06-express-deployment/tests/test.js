import { test } from "node:test";
import assert from "node:assert/strict";

// The server must already be running at this address.
const BASE = process.env.BASE_URL ?? "http://localhost:5000";

// Send one request and return the status, the content type and the body.
async function send(method, path, body, contentType = "application/json") {
  const options = { method, headers: {} };
  if (body !== undefined) {
    options.headers["Content-Type"] = contentType;
    options.body = typeof body === "string" ? body : JSON.stringify(body);
  }
  const response = await fetch(BASE + path, options);
  const text = await response.text();
  let json = null;
  try { json = JSON.parse(text); } catch { /* not JSON */ }
  return { status: response.status, type: response.headers.get("content-type") ?? "", text, json, headers: response.headers };
}

// The quote in the seed data, with the values Chapter 14 documented.
const SEED_ID = "7c9e6679-7425-40de-944b-e07fc1f90ae7";

test("GET /ping answers with plain text and the online message", async () => {
  const r = await send("GET", "/ping");
  assert.equal(r.status, 200);
  assert.match(r.type, /text\/plain/);
  assert.match(r.text, /^\d{4}-\d{2}-\d{2}T.* - Loan Calculator is online$/);
});

test("POST /test sends the RequestId back as a success", async () => {
  const r = await send("POST", "/test", { RequestId: "123ABC" });
  assert.equal(r.status, 200);
  assert.deepEqual(r.json, { RequestId: "123ABC", Success: true, Errors: [] });
});

test("POST /test refuses a body that is not JSON with 415", async () => {
  const r = await send("POST", "/test", "RequestId=123", "text/plain");
  assert.equal(r.status, 415);
  assert.equal(r.json.Success, false);
});

test("POST /test refuses a missing RequestId with 400", async () => {
  const r = await send("POST", "/test", {});
  assert.equal(r.status, 400);
  assert.deepEqual(r.json.Errors, ["RequestId is required."]);
});

test("GET /test/{RequestId} sends the RequestId back as a success", async () => {
  const r = await send("GET", "/test/xyz789");
  assert.equal(r.status, 200);
  assert.deepEqual(r.json, { RequestId: "xyz789", Success: true, Errors: [] });
});

test("GET /loan-quotes/{id} returns a seed quote with TotalPaid", async () => {
  const r = await send("GET", `/loan-quotes/${SEED_ID}`);
  assert.equal(r.status, 200);
  assert.equal(r.json.Id, SEED_ID);
  assert.equal(r.json.Amount, 10000);
  assert.equal(r.json.AnnualRate, 0.06);
  assert.equal(r.json.TermMonths, 12);
  assert.equal(r.json.MonthlyPayment, 860.66);
  assert.equal(r.json.Status, "Open");
  assert.equal(r.json.TotalPaid, 10327.92);
  assert.equal(r.json.Success, true);
  assert.deepEqual(r.json.Errors, []);
});

test("GET /loan-quotes/{id} echoes a RequestId from the query string", async () => {
  const r = await send("GET", `/loan-quotes/${SEED_ID}?RequestId=abc`);
  assert.equal(r.json.RequestId, "abc");
});

test("GET /loan-quotes/{id} refuses a blank RequestId with 400", async () => {
  const r = await send("GET", `/loan-quotes/${SEED_ID}?RequestId=%20`);
  assert.equal(r.status, 400);
  assert.deepEqual(r.json.Errors, ["RequestId must be text that isn't blank."]);
});

test("GET /loan-quotes/{id} answers 404 for an unknown Id", async () => {
  const r = await send("GET", "/loan-quotes/no-such-id");
  assert.equal(r.status, 404);
  assert.deepEqual(r.json.Errors, ["No quote has the Id no-such-id."]);
});

test("POST /loan-quotes creates a quote with 201 and a Location", async () => {
  const r = await send("POST", "/loan-quotes", { RequestId: "make-1", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 });
  assert.equal(r.status, 201);
  assert.match(r.headers.get("location"), /^\/loan-quotes\/.+/);
  assert.equal(r.json.RequestId, "make-1");
  assert.equal(r.json.Status, "Open");
  assert.equal(r.json.MonthlyPayment, 860.66);
  assert.equal(r.json.TotalPaid, 10327.92);
});

test("the quote from POST can be read back with GET", async () => {
  const created = await send("POST", "/loan-quotes", { Amount: 5000, AnnualRate: 0.05, TermMonths: 24 });
  const id = created.json.Id;
  const read = await send("GET", `/loan-quotes/${id}`);
  assert.equal(read.status, 200);
  assert.equal(read.json.Id, id);
  assert.equal(read.json.Amount, 5000);
});

test("POST /loan-quotes refuses a body that is not JSON with 415", async () => {
  const r = await send("POST", "/loan-quotes", "Amount=1", "text/plain");
  assert.equal(r.status, 415);
});

test("POST /loan-quotes refuses broken JSON with 400", async () => {
  const r = await send("POST", "/loan-quotes", "{ broken");
  assert.equal(r.status, 400);
  assert.deepEqual(r.json.Errors, ["The body must be valid JSON."]);
});

test("POST /loan-quotes refuses a JSON array with 400", async () => {
  const r = await send("POST", "/loan-quotes", [1, 2]);
  assert.equal(r.status, 400);
  assert.deepEqual(r.json.Errors, ["The body must be a JSON object."]);
});

test("POST /loan-quotes reports a missing term with 400", async () => {
  const r = await send("POST", "/loan-quotes", { Amount: 1000, AnnualRate: 0.05 });
  assert.equal(r.status, 400);
  assert.deepEqual(r.json.Errors, ["TermMonths is required."]);
});

test("POST /loan-quotes reports a term that is not a whole number", async () => {
  const r = await send("POST", "/loan-quotes", { Amount: 1000, AnnualRate: 0.05, TermMonths: 1.5 });
  assert.equal(r.status, 400);
  assert.ok(r.json.Errors.includes("TermMonths must be a whole number."));
});

test("POST /loan-quotes reports every rule that fails", async () => {
  const r = await send("POST", "/loan-quotes", { RequestId: "bad-1", Amount: 0, AnnualRate: 2, TermMonths: 1000 });
  assert.equal(r.status, 400);
  assert.equal(r.json.RequestId, "bad-1");
  assert.ok(r.json.Errors.includes("Amount must be greater than 0."));
  assert.ok(r.json.Errors.includes("AnnualRate must be between 0 and 1."));
  assert.ok(r.json.Errors.includes("TermMonths must be between 1 and 600."));
});

test("POST /loan-quotes refuses a blank RequestId with 400", async () => {
  const r = await send("POST", "/loan-quotes", { RequestId: "  ", Amount: 1000, AnnualRate: 0.05, TermMonths: 12 });
  assert.equal(r.status, 400);
  assert.deepEqual(r.json.Errors, ["RequestId must be text that isn't blank."]);
});

test("GET /openapi.json serves the description as JSON", async () => {
  const r = await send("GET", "/openapi.json");
  assert.equal(r.status, 200);
  assert.equal(r.json.openapi, "3.1.0");
  for (const path of ["/ping", "/test", "/test/{requestId}", "/loan-quotes", "/loan-quotes/{id}"]) {
    assert.ok(r.json.paths[path], `missing ${path}`);
  }
});

test("GET /docs serves the Swagger page for this API", async () => {
  const r = await send("GET", "/docs/");
  assert.equal(r.status, 200);
  assert.match(r.type, /text\/html/);
  assert.match(r.text, /swagger/i);
  assert.doesNotMatch(r.text, /petstore/i);
});

test("the deployed host still answers /ping", async () => {
  const r = await send("GET", "/ping");
  assert.equal(r.status, 200);
  assert.match(r.text, /Loan Calculator is online/);
});
