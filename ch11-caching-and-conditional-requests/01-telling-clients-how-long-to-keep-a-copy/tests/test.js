// Automatic check for this step. The server must already be running on port 5000.
import { test } from "node:test";
import assert from "node:assert/strict";

const BASE = "http://localhost:5000";
const SEED = "7c9e6679-7425-40de-944b-e07fc1f90ae7";

async function send(method, path, body, headers = {}) {
  const init = { method, headers: { ...headers } };
  if (body !== undefined) {
    init.headers["Content-Type"] = "application/json";
    init.body = JSON.stringify(body);
  }
  const response = await fetch(`${BASE}${path}`, init);
  const text = await response.text();
  return { status: response.status, answer: text ? JSON.parse(text) : null, headers: response.headers };
}

async function makeQuote() {
  const { status, answer } = await send("POST", "/loan-quotes", { RequestId: "test", Amount: 5000, AnnualRate: 0.04, TermMonths: 12 });
  assert.equal(status, 201);
  return answer.Id;
}

function accept(quoteId, ifMatch) {
  return send("POST", `/loan-quotes/${quoteId}/acceptance`, { RequestId: "accept" }, ifMatch === undefined ? {} : { "If-Match": ifMatch });
}

async function etagOf(path) {
  const { headers } = await send("GET", path);
  return headers.get("ETag");
}


test("a quote says how long to keep a copy", async () => {
  const { status, headers } = await send("GET", `/loan-quotes/${SEED}`);
  assert.equal(status, 200);
  assert.equal(headers.get("Cache-Control"), "max-age=60");
});

test("the list says how long to keep a copy", async () => {
  const { status, headers } = await send("GET", "/loan-quotes");
  assert.equal(status, 200);
  assert.equal(headers.get("Cache-Control"), "max-age=60");
});
