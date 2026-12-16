// Automatic check for this step. The server must already be running on port 5000.
import { test } from "node:test";
import assert from "node:assert/strict";

const BASE = "http://localhost:5000";
const SEED = "7c9e6679-7425-40de-944b-e07fc1f90ae7";

async function send(method, path, body, headers = {}) {
  const init = { method, headers: { ...headers } };
  if (body !== undefined) {
    init.headers["Content-Type"] = "application/json";
    init.body = JSON.stringify(body);
  }
  const response = await fetch(`${BASE}${path}`, init);
  const text = await response.text();
  return { status: response.status, answer: text ? JSON.parse(text) : null, headers: response.headers };
}

async function makeQuote() {
  const { status, answer } = await send("POST", "/loan-quotes", { RequestId: "test", Amount: 5000, AnnualRate: 0.04, TermMonths: 12 });
  assert.equal(status, 201);
  return answer.Id;
}

function accept(quoteId, ifMatch) {
  return send("POST", `/loan-quotes/${quoteId}/acceptance`, { RequestId: "accept" }, ifMatch === undefined ? {} : { "If-Match": ifMatch });
}

async function etagOf(path) {
  const { headers } = await send("GET", path);
  return headers.get("ETag");
}


test("accept with the current etag works", async () => {
  const quoteId = await makeQuote();
  const { status } = await accept(quoteId, await etagOf(`/loan-quotes/${quoteId}`));
  assert.equal(status, 201);
});

test("accept with a stale etag gets 412 and the quote stays accepted", async () => {
  const quoteId = await makeQuote();
  const tag = await etagOf(`/loan-quotes/${quoteId}`);
  await accept(quoteId);
  const { status, answer } = await accept(quoteId, tag);
  assert.equal(status, 412);
  assert.deepEqual(answer.Errors, ["The quote has changed since you last read it."]);
});

test("accept with a wrong etag leaves an open quote open", async () => {
  const quoteId = await makeQuote();
  const { status } = await accept(quoteId, '"not-this-one"');
  assert.equal(status, 412);
  const { answer } = await send("GET", `/loan-quotes/${quoteId}`);
  assert.equal(answer.Status, "Open");
});

test("accept without if-match still works", async () => {
  const quoteId = await makeQuote();
  const { status } = await accept(quoteId);
  assert.equal(status, 201);
});

test("a second accept without if-match is 409", async () => {
  const quoteId = await makeQuote();
  await accept(quoteId);
  const { status } = await accept(quoteId);
  assert.equal(status, 409);
});
