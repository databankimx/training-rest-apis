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


test("a minimum amount keeps quotes at or above it", async () => {
  const { status, answer } = await get("/loan-quotes?minAmount=60000");
  assert.equal(status, 200);
  assert.deepEqual(ids(answer), [ID(23), ID(24)]);
});

test("a maximum amount keeps quotes at or below it", async () => {
  const { answer } = await get("/loan-quotes?maxAmount=7500");
  assert.deepEqual(ids(answer), [ID(1), ID(2)]);
});

test("a minimum and maximum together keep the quotes between them", async () => {
  const { answer } = await get("/loan-quotes?minAmount=20000&maxAmount=30000");
  assert.deepEqual(ids(answer), range(7, 11).map(ID));
});

test("a minimum above the maximum answers 400", async () => {
  const { status, answer } = await get("/loan-quotes?minAmount=60000&maxAmount=5000");
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, ["minAmount can't be more than maxAmount."]);
});

test("a range value that is not a number answers 400", async () => {
  const { status, answer } = await get("/loan-quotes?minAmount=abc");
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, ["minAmount must be a number."]);
});
