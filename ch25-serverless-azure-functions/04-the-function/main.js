import { app } from "@azure/functions";
import { monthlyPayment } from "./loancalculator/payment.js";
import { validateTerms } from "./loancalculator/validation.js";

// Every answer has the same shape as the calculation action: the request id, whether it worked, the errors, and the payment.
function respond(status, requestId, errors, payment) {
  const answer = { RequestId: requestId, Success: status === 200, Errors: errors };
  if (payment !== undefined) answer.MonthlyPayment = payment;
  return { status, headers: { "Content-Type": "application/json" }, body: JSON.stringify(answer) };
}

export async function calculatePayment(request) {
  let body;
  try {
    body = await request.json();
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

// The HTTP trigger: the route, the method, and who may call it.
app.http("calculate-payment", {
  methods: ["POST"],
  authLevel: "anonymous",
  route: "calculate-payment",
  handler: calculatePayment,
});

// Call the function with a request built in code, the same request the calculation action received.
const requestText = JSON.stringify({ RequestId: "lesson-1", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 });
const req = {
  method: "POST",
  url: "http://localhost:7071/api/calculate-payment",
  headers: new Headers({ "Content-Type": "application/json" }),
  text: async () => requestText,
  json: async () => JSON.parse(requestText),
};
const response = await calculatePayment(req);
console.log(response.status);
console.log(response.body);
