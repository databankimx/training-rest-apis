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
