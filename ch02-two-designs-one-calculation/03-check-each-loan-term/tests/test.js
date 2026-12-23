// Automatic check for the term checks. The server must already be running on port 5000.
import { test } from "node:test";
import assert from "node:assert/strict";

const BASE = "http://localhost:5000";

test("missing amount is reported", async () => {
  const response = await fetch(`${BASE}/calculate-payment`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ RequestId: "123ABC", AnnualRate: 0.06, TermMonths: 12 }),
  });
  assert.equal(response.status, 400);
  const answer = await response.json();
  assert.ok(answer.Errors.includes("Amount is required."));
});
