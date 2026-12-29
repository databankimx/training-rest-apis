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
  return { status: response.status, answer, headers: response.headers };
}

test("Create answers 201 with a Location header and the new quote", async () => {
  const { status, answer, headers } = await send("POST", "/loan-quotes",
    { RequestId: "create-1", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 });
  assert.equal(status, 201);
  assert.match(headers.get("Location"), /^\/loan-quotes\/[0-9a-f-]{36}$/);
  assert.equal(answer.RequestId, "create-1");
  assert.equal(answer.Success, true);
  assert.equal(answer.Status, "Open");
  assert.equal(answer.MonthlyPayment, 860.66);
  assert.equal(answer.TotalPaid, 10327.92);
});
