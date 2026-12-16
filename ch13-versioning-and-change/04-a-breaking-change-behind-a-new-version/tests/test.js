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
  let answer = null;
  try {
    answer = text ? JSON.parse(text) : null;
  } catch {
    answer = null; // A page that isn't JSON, such as Express's 404 page, has no answer to read.
  }
  return { status: response.status, answer, headers: response.headers };
}

test("GET /v2/loan-quotes/:id renames MonthlyPayment to Payment", async () => {
  const { status, answer } = await send("GET", `/v2/loan-quotes/${SEED}`);
  assert.equal(status, 200);
  assert.equal(answer.Payment, 860.66);
  assert.equal("MonthlyPayment" in answer, false);
});

test("GET /loan-quotes/:id keeps MonthlyPayment", async () => {
  const { answer } = await send("GET", `/loan-quotes/${SEED}`);
  assert.equal(answer.MonthlyPayment, 860.66);
  assert.equal("Payment" in answer, false);
});

test("Api-Version: 2 renames on the list", async () => {
  const { status, answer } = await send("GET", "/loan-quotes?pageSize=1", undefined, { "Api-Version": "2" });
  assert.equal(status, 200);
  assert.ok("Payment" in answer.Quotes[0]);
});

test("POST /v2/loan-quotes answers Payment", async () => {
  const { status, answer } = await send("POST", "/v2/loan-quotes", BODY);
  assert.equal(status, 201);
  assert.equal(answer.Payment, 860.66);
});

test("Api-Version: 3 answers 400 and names both versions", async () => {
  const { status, answer } = await send("GET", "/loan-quotes?pageSize=1", undefined, { "Api-Version": "3" });
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, ["Api-Version must be 1 or 2."]);
});
