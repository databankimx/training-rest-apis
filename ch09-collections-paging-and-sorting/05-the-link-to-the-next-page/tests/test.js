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


test("page two names page three as next", async () => {
  const { status, answer, headers } = await get("/loan-quotes?page=2&pageSize=10");
  assert.equal(status, 200);
  assert.equal(answer.Next, "/loan-quotes?page=3&pageSize=10");
  assert.equal(headers.get("link"), '</loan-quotes?page=3&pageSize=10>; rel="next"');
});

test("the last page has no next", async () => {
  const { status, answer, headers } = await get("/loan-quotes?page=3&pageSize=10");
  assert.equal(status, 200);
  assert.equal(answer.Quotes.length, 5);
  assert.equal(answer.Next, null);
  assert.equal(headers.get("link"), null);
});
