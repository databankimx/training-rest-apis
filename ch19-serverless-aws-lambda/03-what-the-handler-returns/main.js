// A handler returns an object. API Gateway reads three keys: statusCode, headers and body.
export function handler(event) {
  const answer = { RequestId: "lesson-1", Success: true, Errors: [], MonthlyPayment: 860.66 };
  return {
    statusCode: 200,
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(answer),
  };
}

const response = handler({});
console.log("statusCode:", response.statusCode);
console.log("headers:", response.headers);
console.log("body:", response.body);
console.log("The body is a", typeof response.body);
