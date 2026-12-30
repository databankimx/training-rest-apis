// Automatic check for the calculate-payment stage. The server must already be running on port 5000.
import { test } from "node:test";
import assert from "node:assert/strict";

const BASE = "http://localhost:5000";

test("calculate-payment answers with the monthly payment", async () => {
  const response = await fetch(`${BASE}/calculate-payment`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ RequestId: "123ABC", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 }),
  });
  assert.equal(response.status, 200);
  const answer = await response.json();
  assert.equal(answer.MonthlyPayment, 860.66);
});
