// The saved API Gateway event for one request. The same content is in samples/events/calculate-payment.json.
const event = {
  resource: "/calculate-payment",
  path: "/calculate-payment",
  httpMethod: "POST",
  headers: { Accept: "application/json", "Content-Type": "application/json" },
  queryStringParameters: null,
  pathParameters: null,
  requestContext: { httpMethod: "POST", stage: "prod", requestId: "c6af9ac6-7b61-11e6-9a41-93e8deadbeef" },
  body: JSON.stringify({ RequestId: "lesson-1", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 }),
  isBase64Encoded: false,
};

console.log("Method:", event.httpMethod);
console.log("Path:", event.path);
console.log("Content type:", event.headers["Content-Type"]);
console.log("The body is a", typeof event.body);

const body = JSON.parse(event.body);
console.log("Body fields:", Object.keys(body).join(", "));
