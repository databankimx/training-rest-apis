# Complete Files for Express Console Harness

~~~paths
@all
Copy the files below into your project. Each file is complete, so it replaces the copy you have from an earlier lesson.

### `harness.js`

```javascript
// The console harness for the Express host. It sends the requests, checks each answer, and prints a PASS or a FAIL for each check.
// Start the Express host first, from the Express host project: node server.js. Then run this file: node harness.js
const BASE = process.env.BASE_URL ?? "http://127.0.0.1:5000";
const SEED = "7c9e6679-7425-40de-944b-e07fc1f90ae7";
const MISSING = "00000000-0000-4000-8000-0000000000ff";

// Sends one request. A body that is an object is sent as JSON, and a string is sent as it is.
async function send(method, path, body, contentType = "application/json") {
  const headers = {};
  let payload;
  if (body !== undefined) {
    headers["Content-Type"] = contentType;
    payload = typeof body === "string" ? body : JSON.stringify(body);
  }
  const response = await fetch(`${BASE}${path}`, { method, headers, body: payload });
  const text = await response.text();
  return { status: response.status, text, location: response.headers.get("location") };
}

// Each check returns null when it passes, and a message saying what was wrong when it fails.
function expectStatus(actual, wanted) {
  return actual === wanted ? null : `expected ${wanted}, got ${actual}`;
}

async function checkPing() {
  const r = await send("GET", "/ping");
  return expectStatus(r.status, 200) ?? (r.text.includes("Loan Calculator is online") ? null : "the text does not say the server is online");
}

async function checkTestEchoes() {
  const r = await send("POST", "/test", { RequestId: "harness-test" });
  return expectStatus(r.status, 200) ?? (JSON.parse(r.text).RequestId === "harness-test" ? null : "RequestId was not echoed");
}

async function checkTestByUrl() {
  const r = await send("GET", "/test/harness-test");
  return expectStatus(r.status, 200) ?? (JSON.parse(r.text).RequestId === "harness-test" ? null : "RequestId was not echoed");
}

async function checkTestRejectsText() {
  return expectStatus((await send("POST", "/test", "RequestId=x", "text/plain")).status, 415);
}

async function checkTestRejectsBadJson() {
  return expectStatus((await send("POST", "/test", '{"RequestId": ')).status, 400);
}

async function checkReadOneSeed() {
  const r = await send("GET", `/loan-quotes/${SEED}`);
  if (r.status !== 200) return expectStatus(r.status, 200);
  return Math.abs(JSON.parse(r.text).TotalPaid - 10327.92) < 0.005 ? null : "TotalPaid was not 10327.92";
}

async function checkReadOneMissing() {
  return expectStatus((await send("GET", `/loan-quotes/${MISSING}`)).status, 404);
}

async function checkCreateGoodBody() {
  const r = await send("POST", "/loan-quotes", { RequestId: "harness-create", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 });
  if (r.status !== 201) return expectStatus(r.status, 201);
  return r.location?.startsWith("/loan-quotes/") ? null : "the Location header was missing";
}

async function checkCreateRejectsText() {
  return expectStatus((await send("POST", "/loan-quotes", "RequestId=x", "text/plain")).status, 415);
}

async function checkCreateRejectsTextAmount() {
  const r = await send("POST", "/loan-quotes", { RequestId: "harness-create", Amount: "ten thousand", AnnualRate: 0.06, TermMonths: 12 });
  if (r.status !== 400) return expectStatus(r.status, 400);
  return r.text.includes("Amount must be a number.") ? null : "the message for Amount was missing";
}

async function checkCreateRejectsRule() {
  return expectStatus((await send("POST", "/loan-quotes", { RequestId: "harness-create", Amount: -1, AnnualRate: 0.06, TermMonths: 12 })).status, 400);
}

async function checkDescription() {
  const r = await send("GET", "/openapi.json");
  if (r.status !== 200) return expectStatus(r.status, 200);
  return JSON.parse(r.text).info.title === "Loan Calculator" ? null : "the title was not Loan Calculator";
}

const checks = [
  ["ping answers with the online text", checkPing],
  ["test echoes the RequestId", checkTestEchoes],
  ["test by URL echoes the RequestId", checkTestByUrl],
  ["test answers 415 for text", checkTestRejectsText],
  ["test answers 400 for bad JSON", checkTestRejectsBadJson],
  ["read one answers the seed quote with its total", checkReadOneSeed],
  ["read one answers 404 for a missing Id", checkReadOneMissing],
  ["create answers 201 with a Location header", checkCreateGoodBody],
  ["create answers 415 for text", checkCreateRejectsText],
  ["create answers 400 for an amount that is text", checkCreateRejectsTextAmount],
  ["create answers 400 for a loan rule", checkCreateRejectsRule],
  ["the description is served at /openapi.json", checkDescription],
];

let failed = 0;
for (const [name, check] of checks) {
  let problem;
  try {
    problem = await check();
  } catch (error) {
    problem = `could not reach the host (${error.cause?.code ?? error.message})`;
  }
  if (problem === null) {
    console.log(`PASS  ${name}`);
  } else {
    failed++;
    console.log(`FAIL  ${name}: ${problem}`);
  }
}
console.log(`${checks.length - failed} passed, ${failed} failed.`);
process.exitCode = failed === 0 ? 0 : 1;
```

~~~
