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

// Run the handler with the saved event, the same request the calculation action received.
const event = {
  httpMethod: "POST",
  path: "/calculate-payment",
  body: JSON.stringify({ RequestId: "lesson-1", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 }),
};
const response = await handler(event);
console.log(response.statusCode);
console.log(response.body);
