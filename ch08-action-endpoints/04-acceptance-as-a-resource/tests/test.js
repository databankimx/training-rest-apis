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

test("list answers with the quotes it holds", async () => {
  const { status, answer } = await call("GET", "/loan-quotes");
  assert.equal(status, 200);
  assert.equal(answer.Success, true);
  assert.ok(Array.isArray(answer.Quotes));
});

test("create answers 201 with a Location and the payment", async () => {
  const { status, location, answer } = await call("POST", "/loan-quotes", { RequestId: "123ABC", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 });
  assert.equal(status, 201);
  assert.ok(location.startsWith("/loan-quotes/"));
  assert.equal(answer.MonthlyPayment, 860.66);
  assert.equal(answer.Status, "Open");
});

test("read answers the quote and an unknown id gets 404", async () => {
  const quoteId = await createQuote();
  const { status, answer } = await call("GET", `/loan-quotes/${quoteId}`);
  assert.equal(status, 200);
  assert.equal(answer.Id, quoteId);
  const missing = await call("GET", "/loan-quotes/does-not-exist");
  assert.equal(missing.status, 404);
});

test("patch changes only the rate and put replaces the terms", async () => {
  const quoteId = await createQuote();
  const patched = await call("PATCH", `/loan-quotes/${quoteId}`, { RequestId: "123ABC", AnnualRate: 0.05 });
  assert.equal(patched.status, 200);
  assert.equal(patched.answer.MonthlyPayment, 856.07);
  assert.equal(patched.answer.TermMonths, 12);
  const replaced = await call("PUT", `/loan-quotes/${quoteId}`, { RequestId: "123ABC", Amount: 10000, AnnualRate: 0.06, TermMonths: 24 });
  assert.equal(replaced.status, 200);
  assert.equal(replaced.answer.MonthlyPayment, 443.21);
});

test("delete answers 204, and a second delete answers 404", async () => {
  const quoteId = await createQuote();
  const first = await call("DELETE", `/loan-quotes/${quoteId}`);
  assert.equal(first.status, 204);
  const read = await call("GET", `/loan-quotes/${quoteId}`);
  assert.equal(read.status, 404);
  const second = await call("DELETE", `/loan-quotes/${quoteId}`);
  assert.equal(second.status, 404);
});

test("accepting a quote blocks a second accept and any change", async () => {
  const quoteId = await createQuote();
  const accepted = await call("POST", `/loan-quotes/${quoteId}/acceptance`, { RequestId: "123ABC" });
  assert.equal(accepted.status, 201);
  assert.equal(accepted.location, `/loan-quotes/${quoteId}/acceptance`);
  const again = await call("POST", `/loan-quotes/${quoteId}/acceptance`, { RequestId: "123ABC" });
  assert.equal(again.status, 409);
  const changed = await call("PATCH", `/loan-quotes/${quoteId}`, { RequestId: "123ABC", AnnualRate: 0.05 });
  assert.equal(changed.status, 409);
  const read = await call("GET", `/loan-quotes/${quoteId}`);
  assert.equal(read.answer.Status, "Accepted");
});
