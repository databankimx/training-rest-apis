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

test("list repeats the request id when one is sent", async () => {
  const { status, answer } = await call("GET", "/loan-quotes?RequestId=123ABC");
  assert.equal(status, 200);
  assert.equal(answer.RequestId, "123ABC");
});

test("create answers 201 with a location and the quote", async () => {
  const { status, location, answer } = await call("POST", "/loan-quotes", { RequestId: "123ABC", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 });
  assert.equal(status, 201);
  assert.equal(location, `/loan-quotes/${answer.Id}`);
  assert.equal(answer.RequestId, "123ABC");
  assert.equal(answer.MonthlyPayment, 860.66);
  assert.equal(answer.Status, "Open");
});

test("create without a request id still creates the quote", async () => {
  const { status, answer } = await call("POST", "/loan-quotes", { Amount: 10000, AnnualRate: 0.06, TermMonths: 12 });
  assert.equal(status, 201);
  assert.equal("RequestId" in answer, false);
});

test("create with a term outside its limit answers 400", async () => {
  const { status, answer } = await call("POST", "/loan-quotes", { RequestId: "123ABC", Amount: 10000, AnnualRate: 0.06, TermMonths: 0 });
  assert.equal(status, 400);
  assert.ok(answer.Errors.includes("TermMonths must be between 1 and 600."));
});
