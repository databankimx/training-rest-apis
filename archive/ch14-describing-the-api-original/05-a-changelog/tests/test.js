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

function readOnePath(document) {
  return Object.keys(document.paths).find((key) => /^\/loan-quotes\/\{[^}]+\}$/.test(key));
}

test("the read-one answer has an example", async () => {
  const { answer } = await send("GET", "/openapi.json");
  assert.ok("example" in answer.paths[readOnePath(answer)].get.responses["200"].content["application/json"]);
});

test("the create route has a request example", async () => {
  const { answer } = await send("GET", "/openapi.json");
  assert.equal(answer.paths["/loan-quotes"].post.requestBody.content["application/json"].example.Amount, 10000);
});

test("the documented read-one codes match the real answers", async () => {
  const { answer: document } = await send("GET", "/openapi.json");
  const documented = Object.keys(document.paths[readOnePath(document)].get.responses);
  const seen = [
    (await send("GET", `/loan-quotes/${SEED}`)).status,
    (await send("GET", "/loan-quotes/00000000-0000-4000-8000-0000000000ff")).status,
  ];
  assert.ok(documented.includes("200") && documented.includes("404"));
  assert.deepEqual(seen.sort(), [200, 404]);
});

test("the read-one example fields are in the real answer", async () => {
  const { answer: document } = await send("GET", "/openapi.json");
  const example = document.paths[readOnePath(document)].get.responses["200"].content["application/json"].example;
  const { answer } = await send("GET", `/loan-quotes/${SEED}`);
  for (const key of Object.keys(example)) assert.ok(key in answer, `real answer is missing ${key}`);
});

test("the create example gets 201", async () => {
  const { answer: document } = await send("GET", "/openapi.json");
  const example = document.paths["/loan-quotes"].post.requestBody.content["application/json"].example;
  assert.equal((await send("POST", "/loan-quotes", example)).status, 201);
});
