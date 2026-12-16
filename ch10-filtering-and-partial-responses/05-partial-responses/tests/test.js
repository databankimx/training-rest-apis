// Automatic check for this step. The server must already be running on port 5000.
import { test } from "node:test";
import assert from "node:assert/strict";

const BASE = "http://localhost:5000";
const SEED = "7c9e6679-7425-40de-944b-e07fc1f90ae7";
const ID = (n) => `00000000-0000-4000-8000-${String(n).padStart(12, "0")}`;
const range = (from, to) => Array.from({ length: to - from + 1 }, (_, i) => from + i);

async function get(path) {
  const response = await fetch(`${BASE}${path}`);
  return { status: response.status, answer: await response.json(), headers: response.headers };
}

async function post(path, body) {
  const response = await fetch(`${BASE}${path}`, { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify(body) });
  return response.status;
}

const ids = (answer) => answer.Quotes.map((quote) => quote.Id);
const keys = (quote) => Object.keys(quote).sort();


test("without fields every field comes back", async () => {
  const { answer } = await get("/loan-quotes");
  assert.deepEqual(keys(answer.Quotes[0]), ["AnnualRate", "Amount", "Id", "MonthlyPayment", "Status", "TermMonths"].sort());
});

test("fields keep only the named fields and always the id", async () => {
  const { status, answer } = await get("/loan-quotes?fields=Amount,Status");
  assert.equal(status, 200);
  assert.deepEqual(keys(answer.Quotes[0]), ["Amount", "Id", "Status"]);
});

test("a fields list with only status still has the id", async () => {
  const { answer } = await get("/loan-quotes?fields=Status");
  assert.deepEqual(keys(answer.Quotes[0]), ["Id", "Status"]);
});

test("fields works with a filter", async () => {
  const { answer } = await get("/loan-quotes?Status=Accepted&fields=Amount");
  assert.equal(answer.Quotes.length, 4);
  assert.ok(answer.Quotes.every((quote) => JSON.stringify(keys(quote)) === JSON.stringify(["Amount", "Id"])));
});

test("an unknown field name answers 400", async () => {
  const { status, answer } = await get("/loan-quotes?fields=Color");
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, ["fields has an unknown name: Color."]);
});
