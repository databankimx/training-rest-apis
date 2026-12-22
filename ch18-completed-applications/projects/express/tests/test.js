// Automatic check for this step. The server must already be running on port 5000.
import { test } from "node:test";
import assert from "node:assert/strict";

const BASE = "http://localhost:5000";
const SEED = "7c9e6679-7425-40de-944b-e07fc1f90ae7";

async function get(path) {
  const response = await fetch(`${BASE}${path}`);
  return { status: response.status, text: await response.text() };
}

test("The description is served at /openapi.json", async () => {
  const { status, text } = await get("/openapi.json");
  assert.equal(status, 200);
  const document = JSON.parse(text);
  assert.equal(document.info.title, "Loan Calculator");
  assert.ok("/loan-quotes/{quoteId}" in document.paths);
  assert.ok("/loan-quotes" in document.paths);
});

test("The Swagger page is served at /docs and loads the description", async () => {
  for (const path of ["/docs", "/docs/", "/docs/index.html"]) {
    const { status, text } = await get(path);
    assert.equal(status, 200, path);
    assert.match(text, /swagger-ui-init\.js/, path);
  }
  const init = (await get("/docs/swagger-ui-init.js")).text;
  assert.match(init, /Loan Calculator/);
  assert.doesNotMatch(init, /petstore/);
});

test("The documented answers for read one are the answers the server gives", async () => {
  const document = JSON.parse((await get("/openapi.json")).text);
  const documented = Object.keys(document.paths["/loan-quotes/{quoteId}"].get.responses).sort();
  assert.deepEqual(documented, ["200", "404"]);
  const real = await fetch(`${BASE}/loan-quotes/${SEED}`);
  assert.equal(real.status, 200);
  const missing = await fetch(`${BASE}/loan-quotes/00000000-0000-4000-8000-000000000099`);
  assert.equal(missing.status, 404);
});

test("The documented create example gets 201 from the server", async () => {
  const document = JSON.parse((await get("/openapi.json")).text);
  const example = document.paths["/loan-quotes"].post.requestBody.content["application/json"].example;
  const response = await fetch(`${BASE}/loan-quotes`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(example),
  });
  assert.equal(response.status, 201);
  assert.ok(document.paths["/loan-quotes"].post.responses["201"]);
});
