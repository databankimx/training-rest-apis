// Automatic check for this step. The server must already be running on port 5000.
import { test } from "node:test";
import assert from "node:assert/strict";

const BASE = "http://localhost:5000";
const SEED = "7c9e6679-7425-40de-944b-e07fc1f90ae7";

async function send(method, path) {
  const response = await fetch(`${BASE}${path}`, { method });
  const text = await response.text();
  let answer = null;
  try {
    answer = text ? JSON.parse(text) : null;
  } catch {
    answer = null;
  }
  return { status: response.status, answer };
}

test("Read one quote returns the seed quote with its total", async () => {
  const { status, answer } = await send("GET", `/loan-quotes/${SEED}`);
  assert.equal(status, 200);
  assert.equal(answer.Id, SEED);
  assert.equal(answer.Amount, 10000);
  assert.equal(answer.AnnualRate, 0.06);
  assert.equal(answer.TermMonths, 12);
  assert.equal(answer.MonthlyPayment, 860.66);
  assert.equal(answer.TotalPaid, 10327.92);
  assert.equal(answer.Status, "Open");
});

test("Read one quote keeps the envelope on success", async () => {
  const { answer } = await send("GET", `/loan-quotes/${SEED}`);
  assert.equal(answer.Success, true);
  assert.deepEqual(answer.Errors, []);
  assert.equal(answer.RequestId, null);
});

test("Read one quote answers 404 for an Id that isn't there", async () => {
  const { status, answer } = await send("GET", "/loan-quotes/00000000-0000-4000-8000-000000000099");
  assert.equal(status, 404);
  assert.equal(answer.Success, false);
  assert.deepEqual(answer.Errors, ["No quote has that Id."]);
});
