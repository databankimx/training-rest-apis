// The request object the HTTP trigger receives. It is built in code, from the same terms as the saved event in the AWS Lambda chapter.
const requestText = JSON.stringify({ RequestId: "lesson-1", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 });
const req = {
  method: "POST",
  url: "http://localhost:7071/api/calculate-payment",
  headers: new Headers({ "Content-Type": "application/json" }),
  text: async () => requestText,
  json: async () => JSON.parse(requestText),
};

console.log("Method:", req.method);
console.log("URL:", req.url);
console.log("Content type:", req.headers.get("Content-Type"));
console.log("Body fields:", Object.keys(await req.json()).join(", "));
