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


test("a reused key with a different body gets 422", async () => {
  await create("retry-key-10");
  const { status, answer } = await create("retry-key-10", { ...BODY, Amount: 20000 });
  assert.equal(status, 422);
  assert.deepEqual(answer.Errors, ["This Idempotency-Key was used with a different request."]);
});

test("a reused key with the same body is still a replay", async () => {
  const first = await create("retry-key-11");
  const second = await create("retry-key-11");
  assert.equal(second.status, 201);
  assert.equal(first.answer.Id, second.answer.Id);
});

test("a new key with a different body makes a new quote", async () => {
  const { status, answer } = await create("retry-key-12", { ...BODY, Amount: 20000 });
  assert.equal(status, 201);
  assert.equal(answer.Amount, 20000);
});
