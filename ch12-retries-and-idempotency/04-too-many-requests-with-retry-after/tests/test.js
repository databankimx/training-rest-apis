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


test("a create under the limit works", async () => {
  const { status, headers } = await create(undefined);
  assert.equal(status, 201);
  assert.equal(headers.get("Retry-After"), null);
});

test("the limit answers 429 with Retry-After, and a replay still works", async () => {
  const first = await create("retry-key-20");
  assert.equal(first.status, 201);
  let last = null;
  for (let i = 0; i < 25; i += 1) {
    last = await create(undefined);
    if (last.status === 429) break;
  }
  assert.equal(last.status, 429);
  assert.ok(Number(last.headers.get("Retry-After")) >= 1);
  const replay = await create("retry-key-20");
  assert.equal(replay.status, 201);
  assert.equal(replay.answer.Id, first.answer.Id);
});
