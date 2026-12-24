// Automatic checks for the loan quote stage. The server must already be running on port 5000.
import { test } from "node:test";
import assert from "node:assert/strict";

const BASE = "http://localhost:5000";

async function call(method, path, body) {
  const response = await fetch(`${BASE}${path}`, {
    method,
    headers: { "Content-Type": "application/json" },
    body: body === undefined ? undefined : JSON.stringify(body),
  });
  const text = await response.text();
  return { status: response.status, location: response.headers.get("Location"), answer: text ? JSON.parse(text) : null };
}

async function createQuote() {
  const { status, answer } = await call("POST", "/loan-quotes", { RequestId: "123ABC", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 });
  assert.equal(status, 201);
  return answer.Id;
}

test("calculation answers the payment", async () => {
  const { status, answer } = await call("POST", "/calculate-payment", { RequestId: "123ABC", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 });
  assert.equal(status, 200);
  assert.equal(answer.MonthlyPayment, 860.66);
  assert.equal(answer.RequestId, "123ABC");
});

test("calculation has no location header", async () => {
  const { location } = await call("POST", "/calculate-payment", { Amount: 10000, AnnualRate: 0.06, TermMonths: 12 });
  assert.equal(location, null);
});

test("calculation stores nothing", async () => {
  const before = await call("GET", "/loan-quotes");
  await call("POST", "/calculate-payment", { Amount: 10000, AnnualRate: 0.06, TermMonths: 12 });
  const after = await call("GET", "/loan-quotes");
  assert.equal(after.answer.Quotes.length, before.answer.Quotes.length);
});
