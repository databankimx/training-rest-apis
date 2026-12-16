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


test("a page size above the maximum answers 400", async () => {
  const { status, answer } = await get("/loan-quotes?pageSize=500");
  assert.equal(status, 400);
  assert.equal(answer.Success, false);
  assert.deepEqual(answer.Errors, ["pageSize must be 100 or less."]);
});

test("a page size of zero answers 400", async () => {
  const { status } = await get("/loan-quotes?pageSize=0");
  assert.equal(status, 400);
});

test("a page that is not a number answers 400", async () => {
  const { status } = await get("/loan-quotes?page=abc");
  assert.equal(status, 400);
});

test("the maximum page size is allowed", async () => {
  const { status, answer } = await get("/loan-quotes?pageSize=100");
  assert.equal(status, 200);
  assert.equal(answer.Quotes.length, 25);
});
