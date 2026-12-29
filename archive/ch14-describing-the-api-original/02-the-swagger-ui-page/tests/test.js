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

test("the description still loads", async () => {
  const { status, answer } = await send("GET", "/openapi.json");
  assert.equal(status, 200);
  assert.ok("paths" in answer);
});

test("the Swagger page loads this API's description", async () => {
  for (const path of ["/docs", "/docs/", "/docs/index.html"]) {
    const response = await fetch(`${BASE}${path}`);
    assert.equal(response.status, 200, path);
    assert.match(await response.text(), /swagger-ui-init\.js/, path);
  }
  const init = await (await fetch(`${BASE}/docs/swagger-ui-init.js`)).text();
  assert.match(init, /Loan Calculator/);
  assert.doesNotMatch(init, /petstore/);
});
