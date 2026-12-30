// Automatic check for this step. The server must already be running on port 5000.
import { test } from "node:test";
import assert from "node:assert/strict";

const BASE = "http://localhost:5000";

async function send(method, path, body, headers = {}) {
  const init = { method, headers: { ...headers } };
  if (body !== undefined) {
    if (!("Content-Type" in headers)) init.headers["Content-Type"] = "application/json";
    init.body = typeof body === "string" ? body : JSON.stringify(body);
  }
  const response = await fetch(`${BASE}${path}`, init);
  const text = await response.text();
  let answer = null;
  try {
    answer = text ? JSON.parse(text) : null;
  } catch {
    answer = null;
  }
  return { status: response.status, answer, headers: response.headers };
}

const GOOD = { RequestId: "create-1", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 };

test("Create answers 201 with a Location header and the new quote", async () => {
  const { status, answer, headers } = await send("POST", "/loan-quotes", GOOD);
  assert.equal(status, 201);
  assert.match(headers.get("Location"), /^\/loan-quotes\/[0-9a-f-]{36}$/);
  assert.equal(answer.RequestId, "create-1");
  assert.equal(answer.Success, true);
  assert.equal(answer.Status, "Open");
  assert.equal(answer.MonthlyPayment, 860.66);
  assert.equal(answer.TotalPaid, 10327.92);
});

test("Create answers 415 when the body isn't JSON", async () => {
  const { status, answer } = await send("POST", "/loan-quotes", "RequestId=create-1", { "Content-Type": "text/plain" });
  assert.equal(status, 415);
  assert.equal(answer.Success, false);
});

test("Create answers 400 when a term isn't a number", async () => {
  const { status, answer } = await send("POST", "/loan-quotes", { ...GOOD, Amount: "ten thousand" });
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, ["Amount must be a number."]);
  assert.equal(answer.RequestId, "create-1");
});

test("Create answers 400 when RequestId is missing", async () => {
  const { status, answer } = await send("POST", "/loan-quotes", { Amount: 10000, AnnualRate: 0.06, TermMonths: 12 });
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, ["RequestId is required."]);
});

test("Create answers 422 when the terms break a loan rule", async () => {
  const { status, answer } = await send("POST", "/loan-quotes", { ...GOOD, Amount: -1 });
  assert.equal(status, 422);
  assert.equal(answer.Success, false);
  assert.equal(answer.RequestId, "create-1");
  assert.ok(answer.Errors.length > 0);
});
