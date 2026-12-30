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

test("accept answers 200 with the accepted quote", async () => {
  const id = await createQuote();
  const { status, answer } = await call("POST", `/loan-quotes/${id}/acceptance`);
  assert.equal(status, 200);
  assert.equal(answer.Id, id);
  assert.equal(answer.Status, "Accepted");
});

test("a second accept answers 409", async () => {
  const id = await createQuote();
  await call("POST", `/loan-quotes/${id}/acceptance`);
  const { status, answer } = await call("POST", `/loan-quotes/${id}/acceptance`);
  assert.equal(status, 409);
  assert.deepEqual(answer.Errors, ["This quote has already been accepted."]);
});

test("the list shows the quote as accepted", async () => {
  const id = await createQuote();
  await call("POST", `/loan-quotes/${id}/acceptance`);
  const listing = await call("GET", "/loan-quotes");
  const quote = listing.answer.Quotes.find((q) => q.Id === id);
  assert.equal(quote.Status, "Accepted");
});
