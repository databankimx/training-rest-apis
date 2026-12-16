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

test("GET /v1/loan-quotes answers 200 with a Quotes list", async () => {
  const { status, answer } = await send("GET", "/v1/loan-quotes?pageSize=1");
  assert.equal(status, 200);
  assert.ok("Quotes" in answer);
});

test("POST /v1/loan-quotes answers 201", async () => {
  const { status, answer } = await send("POST", "/v1/loan-quotes", BODY);
  assert.equal(status, 201);
  assert.equal(answer.Amount, 10000);
});

test("GET /v1/loan-quotes/:id answers the seed quote", async () => {
  const { status, answer } = await send("GET", `/v1/loan-quotes/${SEED}`);
  assert.equal(status, 200);
  assert.equal(answer.Id, SEED);
});

test("GET /v1 with an unknown quote answers 404", async () => {
  const { status } = await send("GET", "/v1/loan-quotes/00000000-0000-4000-8000-0000000000ff");
  assert.equal(status, 404);
});
