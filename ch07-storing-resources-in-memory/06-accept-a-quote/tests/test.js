// Automatic checks for the loan quote stage. The server must already be running on port 5000.
import { test } from "node:test";
import assert from "node:assert/strict";

const BASE = "http://localhost:5000";

async function call(method, path, body) {
  const response = await fetch(`${BASE}${path}`, {
    method,
    headers: { "Content-Type": "application/json" },
    body: body === undefined ? undefined : JSON.stringify(body),
  });
  const text = await response.text();
  return { status: response.status, location: response.headers.get("Location"), answer: text ? JSON.parse(text) : null };
}

async function createQuote() {
  const { status, answer } = await call("POST", "/loan-quotes", { RequestId: "123ABC", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 });
  assert.equal(status, 201);
  return answer.Id;
}

test("list answers with the quotes it holds", async () => {
  const { status, answer } = await call("GET", "/loan-quotes");
  assert.equal(status, 200);
  assert.equal(answer.Success, true);
  assert.ok(Array.isArray(answer.Quotes));
});

test("list repeats the request id when one is sent", async () => {
  const { status, answer } = await call("GET", "/loan-quotes?RequestId=123ABC");
  assert.equal(status, 200);
  assert.equal(answer.RequestId, "123ABC");
});

test("create answers 201 with a location and the quote", async () => {
  const { status, location, answer } = await call("POST", "/loan-quotes", { RequestId: "123ABC", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 });
  assert.equal(status, 201);
  assert.equal(location, `/loan-quotes/${answer.Id}`);
  assert.equal(answer.RequestId, "123ABC");
  assert.equal(answer.MonthlyPayment, 860.66);
  assert.equal(answer.Status, "Open");
});

test("create without a request id still creates the quote", async () => {
  const { status, answer } = await call("POST", "/loan-quotes", { Amount: 10000, AnnualRate: 0.06, TermMonths: 12 });
  assert.equal(status, 201);
  assert.equal("RequestId" in answer, false);
});

test("create with a term outside its limit answers 400", async () => {
  const { status, answer } = await call("POST", "/loan-quotes", { RequestId: "123ABC", Amount: 10000, AnnualRate: 0.06, TermMonths: 0 });
  assert.equal(status, 400);
  assert.ok(answer.Errors.includes("TermMonths must be between 1 and 600."));
});

const READ_SEED_ID = "7c9e6679-7425-40de-944b-e07fc1f90ae7";

test("read answers the quote with its id", async () => {
  const { status, answer } = await call("GET", `/loan-quotes/${READ_SEED_ID}`);
  assert.equal(status, 200);
  assert.equal(answer.Id, READ_SEED_ID);
  assert.equal(answer.Status, "Open");
  assert.equal("RequestId" in answer, false);
});

test("read repeats the request id when one is sent", async () => {
  const { status, answer } = await call("GET", `/loan-quotes/${READ_SEED_ID}?RequestId=123ABC`);
  assert.equal(status, 200);
  assert.equal(answer.RequestId, "123ABC");
});

test("read of an unknown id answers 404", async () => {
  const { status, answer } = await call("GET", "/loan-quotes/00000000-0000-0000-0000-000000000000");
  assert.equal(status, 404);
  assert.deepEqual(answer.Errors, ["No quote has the Id 00000000-0000-0000-0000-000000000000."]);
  assert.equal("RequestId" in answer, false);
});

test("read of an unknown id repeats the request id", async () => {
  const { status, answer } = await call("GET", "/loan-quotes/00000000-0000-0000-0000-000000000000?RequestId=123ABC");
  assert.equal(status, 404);
  assert.equal(answer.RequestId, "123ABC");
});

test("put changes the terms and recomputes the payment", async () => {
  const id = await createQuote();
  const { status, answer } = await call("PUT", `/loan-quotes/${id}`, { Amount: 10000, AnnualRate: 0.06, TermMonths: 24 });
  assert.equal(status, 200);
  assert.equal(answer.Id, id);
  assert.equal(answer.TermMonths, 24);
  assert.equal(answer.MonthlyPayment, 443.21);
  assert.equal(answer.Status, "Open");
});

test("put repeats the request id when one is sent", async () => {
  const id = await createQuote();
  const { status, answer } = await call("PUT", `/loan-quotes/${id}`, { RequestId: "123ABC", Amount: 10000, AnnualRate: 0.06, TermMonths: 24 });
  assert.equal(status, 200);
  assert.equal(answer.RequestId, "123ABC");
});

test("put to an unknown id answers 404", async () => {
  const { status, answer } = await call("PUT", "/loan-quotes/00000000-0000-0000-0000-000000000000", { Amount: 10000, AnnualRate: 0.06, TermMonths: 24 });
  assert.equal(status, 404);
  assert.deepEqual(answer.Errors, ["No quote has the Id 00000000-0000-0000-0000-000000000000."]);
});

test("put with a bad term answers 400 and keeps the quote", async () => {
  const id = await createQuote();
  const { status, answer } = await call("PUT", `/loan-quotes/${id}`, { Amount: 10000, AnnualRate: 0.06, TermMonths: 0 });
  assert.equal(status, 400);
  assert.ok(answer.Errors.includes("TermMonths must be between 1 and 600."));
  const after = await call("GET", `/loan-quotes/${id}`);
  assert.equal(after.answer.TermMonths, 12);
});

test("delete answers 204 and the quote is gone", async () => {
  const id = await createQuote();
  const { status, answer } = await call("DELETE", `/loan-quotes/${id}`);
  assert.equal(status, 204);
  assert.equal(answer, null);
  const after = await call("GET", `/loan-quotes/${id}`);
  assert.equal(after.status, 404);
});

test("delete repeats the request id in a header", async () => {
  const id = await createQuote();
  const response = await fetch(`${BASE}/loan-quotes/${id}?RequestId=123ABC`, { method: "DELETE" });
  assert.equal(response.status, 204);
  assert.equal(response.headers.get("RequestId"), "123ABC");
});

test("delete without a request id sends no header", async () => {
  const id = await createQuote();
  const response = await fetch(`${BASE}/loan-quotes/${id}`, { method: "DELETE" });
  assert.equal(response.status, 204);
  assert.equal(response.headers.get("RequestId"), null);
});

test("delete of an unknown id answers 404", async () => {
  const { status, answer } = await call("DELETE", "/loan-quotes/00000000-0000-0000-0000-000000000000?RequestId=123ABC");
  assert.equal(status, 404);
  assert.deepEqual(answer.Errors, ["No quote has the Id 00000000-0000-0000-0000-000000000000."]);
  assert.equal(answer.RequestId, "123ABC");
});

test("accept answers 200 with the accepted quote", async () => {
  const id = await createQuote();
  const { status, answer } = await call("POST", `/loan-quotes/${id}/acceptance`);
  assert.equal(status, 200);
  assert.equal(answer.Id, id);
  assert.equal(answer.Status, "Accepted");
});

test("accept twice answers 409", async () => {
  const id = await createQuote();
  await call("POST", `/loan-quotes/${id}/acceptance`);
  const { status, answer } = await call("POST", `/loan-quotes/${id}/acceptance`);
  assert.equal(status, 409);
  assert.deepEqual(answer.Errors, ["This quote has already been accepted."]);
});

test("put after accept answers 409", async () => {
  const id = await createQuote();
  await call("POST", `/loan-quotes/${id}/acceptance`);
  const { status, answer } = await call("PUT", `/loan-quotes/${id}`, { Amount: 10000, AnnualRate: 0.06, TermMonths: 24 });
  assert.equal(status, 409);
  assert.deepEqual(answer.Errors, ["An accepted quote can't be changed."]);
});

test("accept repeats the request id from the body", async () => {
  const id = await createQuote();
  const { status, answer } = await call("POST", `/loan-quotes/${id}/acceptance`, { RequestId: "123ABC" });
  assert.equal(status, 200);
  assert.equal(answer.RequestId, "123ABC");
});

test("accept of an unknown id answers 404", async () => {
  const { status, answer } = await call("POST", "/loan-quotes/00000000-0000-0000-0000-000000000000/acceptance");
  assert.equal(status, 404);
  assert.deepEqual(answer.Errors, ["No quote has the Id 00000000-0000-0000-0000-000000000000."]);
});
