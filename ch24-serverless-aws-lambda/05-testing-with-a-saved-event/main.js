import { monthlyPayment } from "./loancalculator/payment.js";
import { validateTerms } from "./loancalculator/validation.js";

// Every answer has the same shape as the calculation action: the request id, whether it worked, the errors, and the payment.
function respond(status, requestId, errors, payment) {
  const answer = { RequestId: requestId, Success: status === 200, Errors: errors };
  if (payment !== undefined) answer.MonthlyPayment = payment;
  return { statusCode: status, headers: { "Content-Type": "application/json" }, body: JSON.stringify(answer) };
}

export async function handler(event) {
  let body;
  try {
    body = JSON.parse(event.body ?? "{}");
  } catch {
    return respond(400, null, ["The body must be JSON."]);
  }
  if (typeof body !== "object" || body === null || Array.isArray(body)) {
    return respond(400, null, ["The body must be a JSON object."]);
  }

  const requestId = body.RequestId ?? null;
  const missing = ["Amount", "AnnualRate", "TermMonths"].filter((name) => !(name in body));
  if (missing.length > 0) {
    return respond(400, requestId, missing.map((name) => `${name} is required.`));
  }

  const errors = validateTerms(body.Amount, body.AnnualRate, body.TermMonths);
  if (errors.length > 0) return respond(400, requestId, errors);

  const payment = Number(monthlyPayment(body.Amount, body.AnnualRate, body.TermMonths));
  return respond(200, requestId, [], payment);
}

// Checks: each line is one behavior of the handler. Each prints PASS or FAIL.
const saved = { RequestId: "lesson-1", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 };
const results = [];
function check(name, passed) {
  console.log(passed ? "PASS" : "FAIL", name);
  results.push(passed);
}

const okResponse = await handler({ body: JSON.stringify(saved) });
check("saved terms answer 200", okResponse.statusCode === 200);
check("the payment is 860.66", Math.abs(JSON.parse(okResponse.body).MonthlyPayment - 860.66) < 0.005);
check("a loan rule answers 400", (await handler({ body: JSON.stringify({ Amount: -5, AnnualRate: 0.06, TermMonths: 12 }) })).statusCode === 400);
check("a missing term answers 400", (await handler({ body: JSON.stringify({ Amount: 10000, AnnualRate: 0.06 }) })).statusCode === 400);
check("text that is not JSON answers 400", (await handler({ body: "not json" })).statusCode === 400);
console.log(`${results.filter(Boolean).length} of ${results.length} checks passed`);
process.exitCode = results.every(Boolean) ? 0 : 1;
