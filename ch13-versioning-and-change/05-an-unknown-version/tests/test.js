// Automatic check for this step. The server must already be running on port 5000.
import { test } from "node:test";
import assert from "node:assert/strict";

const BASE = "http://localhost:5000";
const SEED = "7c9e6679-7425-40de-944b-e07fc1f90ae7";
const BODY = { RequestId: "test", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 };

async function send(method, path, body, headers = {}) {
  const init = { method, headers: { ...headers } };
  if (body !== undefined) {
    init.headers["Content-Type"] = "application/json";
    init.body = JSON.stringify(body);
  }
  const response = await fetch(`${BASE}${path}`, init);
  const text = await response.text();
  let answer = null;
  try {
    answer = text ? JSON.parse(text) : null;
  } catch {
    answer = null; // A page that isn't JSON, such as Express's 404 page, has no answer to read.
  }
  return { status: response.status, answer, headers: response.headers };
}

test("Api-Version: 3 answers 400", async () => {
  const { status, answer } = await send("GET", "/loan-quotes?pageSize=1", undefined, { "Api-Version": "3" });
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, ["Api-Version must be 1 or 2."]);
});

test("a URL version and a different header answer 400", async () => {
  const { status, answer } = await send("GET", `/v2/loan-quotes/${SEED}`, undefined, { "Api-Version": "1" });
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, ["The version in the URL and the Api-Version header must match."]);
});

test("a matching URL version and header answer 200", async () => {
  assert.equal((await send("GET", `/v1/loan-quotes/${SEED}`, undefined, { "Api-Version": "1" })).status, 200);
});

test("an unknown URL version answers 404", async () => {
  assert.equal((await send("GET", `/v3/loan-quotes/${SEED}`)).status, 404);
});
