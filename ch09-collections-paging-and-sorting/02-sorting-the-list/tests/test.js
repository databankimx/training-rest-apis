// Automatic check for this step. The server must already be running on port 5000.
import { test } from "node:test";
import assert from "node:assert/strict";

const BASE = "http://localhost:5000";
const SEED = "7c9e6679-7425-40de-944b-e07fc1f90ae7";
const ID = (n) => `00000000-0000-4000-8000-${String(n).padStart(12, "0")}`;

async function get(path) {
  const response = await fetch(`${BASE}${path}`);
  return { status: response.status, answer: await response.json(), headers: response.headers };
}

const ids = (answer) => answer.Quotes.map((quote) => quote.Id);
const range = (from, to) => Array.from({ length: to - from + 1 }, (_, i) => from + i);


test("sort by amount puts the smallest first", async () => {
  const { status, answer } = await get("/loan-quotes?sort=Amount");
  assert.equal(status, 200);
  assert.equal(ids(answer)[0], ID(1));
  assert.equal(answer.Quotes.length, 25);
});

test("a minus sign reverses the order", async () => {
  const { answer } = await get("/loan-quotes?sort=-Amount");
  assert.equal(ids(answer)[0], ID(24));
});

test("quotes with the same value keep their Id order", async () => {
  const { answer } = await get("/loan-quotes?sort=TermMonths");
  assert.deepEqual(ids(answer).slice(0, 6), [ID(1), ID(6), ID(11), ID(16), ID(21), SEED]);
});

test("an unknown field answers 400", async () => {
  const { status, answer } = await get("/loan-quotes?sort=Status");
  assert.equal(status, 400);
  assert.equal(answer.Success, false);
});
