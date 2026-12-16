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

test("create answers TotalPaid", async () => {
  const { status, answer } = await send("POST", "/loan-quotes", BODY);
  assert.equal(status, 201);
  assert.equal(answer.TotalPaid, 10327.92);
});

test("GET keeps the old fields and adds TotalPaid", async () => {
  const { status, answer } = await send("GET", `/loan-quotes/${SEED}`);
  assert.equal(status, 200);
  assert.equal(answer.Id, SEED);
  assert.equal(answer.MonthlyPayment, 860.66);
  assert.equal(answer.TotalPaid, 10327.92);
});
