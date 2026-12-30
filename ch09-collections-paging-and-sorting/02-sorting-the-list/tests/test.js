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

test("list answers with an array of quotes", async () => {
  const { status, answer } = await call("GET", "/loan-quotes");
  assert.equal(status, 200);
  assert.ok(Array.isArray(answer.Quotes));
});

test("a new quote appears in the list", async () => {
  const id = await createQuote();
  const { answer } = await call("GET", "/loan-quotes");
  assert.ok(answer.Quotes.some((quote) => quote.Id === id));
});

test("the list returns every quote in one answer", async () => {
  const ids = [];
  for (let i = 0; i < 25; i++) ids.push(await createQuote());
  const { answer } = await call("GET", "/loan-quotes");
  const listed = new Set(answer.Quotes.map((quote) => quote.Id));
  for (const id of ids) assert.ok(listed.has(id));
});

const SORT_MESSAGE = "sort must be Id, Amount, AnnualRate, TermMonths, or MonthlyPayment, with an optional leading -.";

test("sort by amount puts the smallest first", async () => {
  const { answer } = await call("GET", "/loan-quotes?sort=Amount");
  const amounts = answer.Quotes.map((quote) => quote.Amount);
  assert.deepEqual(amounts, [...amounts].sort((a, b) => a - b));
});

test("sort by negative amount puts the largest first", async () => {
  const { answer } = await call("GET", "/loan-quotes?sort=-Amount");
  const amounts = answer.Quotes.map((quote) => quote.Amount);
  assert.deepEqual(amounts, [...amounts].sort((a, b) => b - a));
});

test("ties are broken by id", async () => {
  await call("POST", "/loan-quotes", { Amount: 55555, AnnualRate: 0.06, TermMonths: 12 });
  await call("POST", "/loan-quotes", { Amount: 55555, AnnualRate: 0.06, TermMonths: 12 });
  const { answer } = await call("GET", "/loan-quotes?sort=Amount");
  const ids = answer.Quotes.filter((quote) => quote.Amount === 55555).map((quote) => quote.Id);
  assert.ok(ids.length >= 2);
  assert.deepEqual(ids, [...ids].sort((a, b) => a.localeCompare(b)));
});

test("an unknown sort answers 400", async () => {
  const { status, answer } = await call("GET", "/loan-quotes?sort=Nope");
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, [SORT_MESSAGE]);
});
