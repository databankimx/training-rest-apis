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

const STATUS_MESSAGE = "Status must be Open or Accepted.";
const TERM_MESSAGE = "TermMonths must be a whole number.";

async function createQuoteWithTerm(term) {
  const { status, answer } = await call("POST", "/loan-quotes", { Amount: 10000, AnnualRate: 0.06, TermMonths: term });
  assert.equal(status, 201);
  return answer.Id;
}

test("status accepted keeps only accepted quotes", async () => {
  const { status, answer } = await call("GET", "/loan-quotes?Status=Accepted&pageSize=100");
  assert.equal(status, 200);
  assert.ok(answer.Quotes.length >= 5);
  assert.ok(answer.Quotes.every((quote) => quote.Status === "Accepted"));
});

test("status open keeps only open quotes", async () => {
  const { answer } = await call("GET", "/loan-quotes?Status=Open&pageSize=100");
  assert.ok(answer.Quotes.length >= 1);
  assert.ok(answer.Quotes.every((quote) => quote.Status === "Open"));
});

test("term filter keeps quotes with that term", async () => {
  const id = await createQuoteWithTerm(37);
  const { answer } = await call("GET", "/loan-quotes?TermMonths=37&pageSize=100");
  assert.ok(answer.Quotes.some((quote) => quote.Id === id));
  assert.ok(answer.Quotes.every((quote) => quote.TermMonths === 37));
});

test("an unknown query name answers 400", async () => {
  const { status, answer } = await call("GET", "/loan-quotes?Color=red");
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, ["Color is not a query name the list takes."]);
});

test("an unknown status answers 400", async () => {
  const { status, answer } = await call("GET", "/loan-quotes?Status=Closed");
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, [STATUS_MESSAGE]);
});

test("a term that is not a number answers 400", async () => {
  const { status, answer } = await call("GET", "/loan-quotes?TermMonths=abc");
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, [TERM_MESSAGE]);
});
