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


test("filter by status keeps the accepted quotes", async () => {
  const { status, answer } = await get("/loan-quotes?Status=Accepted");
  assert.equal(status, 200);
  assert.deepEqual(ids(answer), [ID(5), ID(10), ID(15), ID(20)]);
});

test("filter by term keeps the twelve month quotes", async () => {
  const { answer } = await get("/loan-quotes?TermMonths=12");
  assert.deepEqual(ids(answer), [ID(1), ID(6), ID(11), ID(16), ID(21), SEED]);
});

test("a filter with no matches is an empty list, not an error", async () => {
  const { status, answer } = await get("/loan-quotes?Status=Closed");
  assert.equal(status, 200);
  assert.deepEqual(answer.Quotes, []);
});

test("filters combine with sort", async () => {
  const { answer } = await get("/loan-quotes?Status=Accepted&sort=-Amount");
  assert.deepEqual(ids(answer), [ID(20), ID(15), ID(10), ID(5)]);
});

test("an unknown query name answers 400", async () => {
  const { status, answer } = await get("/loan-quotes?Color=red");
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, ["Unknown query parameter: Color."]);
});

test("a term that is not a number answers 400", async () => {
  const { status, answer } = await get("/loan-quotes?TermMonths=abc");
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, ["TermMonths must be a whole number."]);
});
