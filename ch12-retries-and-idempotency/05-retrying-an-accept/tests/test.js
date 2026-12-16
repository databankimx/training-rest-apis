// Automatic check for this step. The server must already be running on port 5000.
import { test } from "node:test";
import assert from "node:assert/strict";

const BASE = "http://localhost:5000";
const SEED = "7c9e6679-7425-40de-944b-e07fc1f90ae7";
const BODY = { RequestId: "test", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 };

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

function create(key, body = BODY) {
  return send("POST", "/loan-quotes", body, key === undefined ? {} : { "Idempotency-Key": key });
}

function accept(quoteId, key, ifMatch) {
  const headers = {};
  if (key !== undefined) headers["Idempotency-Key"] = key;
  if (ifMatch !== undefined) headers["If-Match"] = ifMatch;
  return send("POST", `/loan-quotes/${quoteId}/acceptance`, { RequestId: "accept" }, headers);
}

async function total() {
  const { answer } = await send("GET", "/loan-quotes?pageSize=1");
  return answer.TotalCount;
}


test("a retried accept gets the saved answer", async () => {
  const quoteId = (await create(undefined)).answer.Id;
  const first = await accept(quoteId, "accept-key-1");
  const second = await accept(quoteId, "accept-key-1");
  assert.equal(first.status, 201);
  assert.equal(second.status, 201);
  assert.equal(second.answer.AcceptedAt, first.answer.AcceptedAt);
});

test("a retried accept after the etag changed still gets 201", async () => {
  const quoteId = (await create(undefined)).answer.Id;
  const { headers } = await send("GET", `/loan-quotes/${quoteId}`);
  const tag = headers.get("ETag");
  const first = await accept(quoteId, "accept-key-2", tag);
  const second = await accept(quoteId, "accept-key-2", tag);
  assert.equal(first.status, 201);
  assert.equal(second.status, 201);
});

test("a key used for another quote gets 422", async () => {
  const firstQuote = (await create(undefined)).answer.Id;
  const secondQuote = (await create(undefined)).answer.Id;
  assert.equal((await accept(firstQuote, "accept-key-3")).status, 201);
  assert.equal((await accept(secondQuote, "accept-key-3")).status, 422);
});

test("an accept without a key still gets 409 when repeated", async () => {
  const quoteId = (await create(undefined)).answer.Id;
  assert.equal((await accept(quoteId)).status, 201);
  assert.equal((await accept(quoteId)).status, 409);
});

test("a create key reused on an accept gets 422", async () => {
  const created = await create("shared-key-1");
  const { status } = await accept(created.answer.Id, "shared-key-1");
  assert.equal(status, 422);
});
