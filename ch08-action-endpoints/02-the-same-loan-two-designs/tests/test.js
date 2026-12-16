// Automatic check for the calculation as an action. The server must already be running on port 5000.
import { test } from "node:test";
import assert from "node:assert/strict";

const BASE = "http://localhost:5000";

async function call(method, path, body) {
  const response = await fetch(`${BASE}${path}`, {
    method,
    headers: body === undefined ? {} : { "Content-Type": "application/json" },
    body: body === undefined ? undefined : JSON.stringify(body),
  });
  return { status: response.status, answer: await response.json() };
}

test("the calculation answers the payment and stores nothing", async () => {
  const before = await call("GET", "/loan-quotes");
  const { status, answer } = await call("POST", "/calculate-payment", { RequestId: "123ABC", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 });
  assert.equal(status, 200);
  assert.equal(answer.MonthlyPayment, 860.66);
  const after = await call("GET", "/loan-quotes");
  assert.equal(after.answer.Quotes.length, before.answer.Quotes.length);
});

test("the action and the resource give the same payment", async () => {
  const terms = { RequestId: "123ABC", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 };
  const action = await call("POST", "/calculate-payment", terms);
  const resource = await call("POST", "/loan-quotes", terms);
  assert.equal(action.answer.MonthlyPayment, 860.66);
  assert.equal(resource.answer.MonthlyPayment, 860.66);
});
