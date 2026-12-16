// Automatic check for the calculate-payment stage. The server must already be running on port 5000.
import { test } from "node:test";
import assert from "node:assert/strict";

const BASE = "http://localhost:5000";

async function post(body) {
  const response = await fetch(`${BASE}/calculate-payment`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body),
  });
  return { status: response.status, answer: await response.json() };
}

test("a negative amount answers 422 with the problem", async () => {
  const { status, answer } = await post({ RequestId: "123ABC", Amount: -5, AnnualRate: 0.06, TermMonths: 12 });
  assert.equal(status, 422);
  assert.ok(answer.Errors.includes("Amount must be greater than 0."));
});

test("a missing term answers 400 with the problem", async () => {
  const { status, answer } = await post({ RequestId: "123ABC", Amount: 10000, TermMonths: 12 });
  assert.equal(status, 400);
  assert.ok(answer.Errors.includes("AnnualRate is required."));
});
