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
