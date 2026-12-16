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


test("after quote ten holds quotes eleven to twenty", async () => {
  const { status, answer } = await get(`/loan-quotes?after=${ID(10)}`);
  assert.equal(status, 200);
  assert.deepEqual(ids(answer), range(11, 20).map(ID));
  assert.equal(answer.NextCursor, ID(20));
});

test("the last cursor page has no next cursor", async () => {
  const { status, answer } = await get(`/loan-quotes?after=${ID(20)}`);
  assert.equal(status, 200);
  assert.deepEqual(ids(answer), [...range(21, 24).map(ID), SEED]);
  assert.equal(answer.NextCursor, null);
});

test("an unknown cursor answers 400", async () => {
  const { status } = await get("/loan-quotes?after=not-a-quote");
  assert.equal(status, 400);
});

test("page and after together answer 400", async () => {
  const { status } = await get(`/loan-quotes?page=2&after=${ID(10)}`);
  assert.equal(status, 400);
});
