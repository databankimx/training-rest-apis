// Automatic check for this step. The server must already be running on port 5000.
import { test } from "node:test";
import assert from "node:assert/strict";

const BASE = "http://localhost:5000";

async function send(method, path, body) {
  const init = { method, headers: {} };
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
    answer = null;
  }
  return { status: response.status, answer, text };
}

test("Ping answers with a time stamp and that the calculator is online", async () => {
  const { status, text } = await send("GET", "/ping");
  assert.equal(status, 200);
  assert.match(text, /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}Z - Loan Calculator is online$/);
});

test("Test echoes the RequestId from a JSON body", async () => {
  const { status, answer } = await send("POST", "/test", { RequestId: "step-1" });
  assert.equal(status, 200);
  assert.equal(answer.RequestId, "step-1");
  assert.equal(answer.Success, true);
});

test("Test answers 415 when the body isn't JSON", async () => {
  const response = await fetch(`${BASE}/test`, { method: "POST", body: "RequestId=step-1" });
  assert.equal(response.status, 415);
});

test("Test answers 400 when RequestId is missing", async () => {
  const { status, answer } = await send("POST", "/test", { Other: 1 });
  assert.equal(status, 400);
  assert.equal(answer.Success, false);
});

test("Test by URL echoes the RequestId in the address", async () => {
  const { status, answer } = await send("GET", "/test/abc123");
  assert.equal(status, 200);
  assert.equal(answer.RequestId, "abc123");
});
