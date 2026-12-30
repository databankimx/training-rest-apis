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

const TERMS = { Amount: 10000, AnnualRate: 0.06, TermMonths: 12 };

test("both designs give the same payment", async () => {
  const calc = await call("POST", "/calculate-payment", TERMS);
  const quote = await call("POST", "/loan-quotes", TERMS);
  assert.equal(calc.answer.MonthlyPayment, 860.66);
  assert.equal(quote.answer.MonthlyPayment, 860.66);
});

test("the action answers 200 and the resource answers 201", async () => {
  const calc = await call("POST", "/calculate-payment", TERMS);
  assert.equal(calc.status, 200);
  assert.equal(calc.location, null);
  const quote = await call("POST", "/loan-quotes", TERMS);
  assert.equal(quote.status, 201);
  assert.ok(quote.location.startsWith("/loan-quotes/"));
});

test("only the resource design keeps a quote", async () => {
  const before = await call("GET", "/loan-quotes");
  await call("POST", "/calculate-payment", TERMS);
  const afterCalc = await call("GET", "/loan-quotes");
  assert.equal(afterCalc.answer.Quotes.length, before.answer.Quotes.length);
  await call("POST", "/loan-quotes", TERMS);
  const afterQuote = await call("GET", "/loan-quotes");
  assert.equal(afterQuote.answer.Quotes.length, before.answer.Quotes.length + 1);
});
