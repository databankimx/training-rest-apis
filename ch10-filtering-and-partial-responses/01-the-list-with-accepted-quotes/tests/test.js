// Automatic checks for the loan quote stage. The server must already be running on port 5000.
import { test } from "node:test";
import assert from "node:assert/strict";

const BASE = "http://localhost:5000";
const CURSOR_START = "00000000-0000-0000-0000-000000000000";

async function call(method, path, body) {
  const response = await fetch(`${BASE}${path}`, {
    method,
    headers: { "Content-Type": "application/json" },
    body: body === undefined ? undefined : JSON.stringify(body),
  });
  const text = await response.text();
  return { status: response.status, answer: text ? JSON.parse(text) : null };
}

async function createQuote(amount = 10000) {
  const { status, answer } = await call("POST", "/loan-quotes", { RequestId: "123ABC", Amount: amount, AnnualRate: 0.06, TermMonths: 12 });
  assert.equal(status, 201);
  return answer.Id;
}

// Walk the whole list with the cursor, so the check doesn't depend on how many quotes exist.
async function allQuotes() {
  const quotes = [];
  let path = `/loan-quotes?after=${CURSOR_START}&pageSize=100`;
  while (path) {
    const { answer } = await call("GET", path);
    quotes.push(...answer.Quotes);
    path = answer.Next;
  }
  return quotes;
}

test("list answers with an array of quotes", async () => {
  const { status, answer } = await call("GET", "/loan-quotes");
  assert.equal(status, 200);
  assert.ok(Array.isArray(answer.Quotes));
});

test("the list holds the accepted quotes", async () => {
  const accepted = (await allQuotes()).filter((quote) => quote.Status === "Accepted");
  assert.ok(accepted.length >= 5);
});

test("an accepted quote shows Accepted in the list", async () => {
  const id = await createQuote();
  assert.equal((await call("POST", `/loan-quotes/${id}/acceptance`)).status, 200);
  const listed = (await allQuotes()).find((quote) => quote.Id === id);
  assert.equal(listed.Status, "Accepted");
});

test("a second accept answers 409", async () => {
  const id = await createQuote();
  assert.equal((await call("POST", `/loan-quotes/${id}/acceptance`)).status, 200);
  assert.equal((await call("POST", `/loan-quotes/${id}/acceptance`)).status, 409);
});
