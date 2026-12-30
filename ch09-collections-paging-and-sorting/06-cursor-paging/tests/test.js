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

async function createQuote(amount = 10000) {
  const { status, answer } = await call("POST", "/loan-quotes", { RequestId: "123ABC", Amount: amount, AnnualRate: 0.06, TermMonths: 12 });
  assert.equal(status, 201);
  return answer.Id;
}

async function ensureQuotes(minimum) {
  let { answer } = await call("GET", "/loan-quotes");
  while (answer.TotalCount < minimum) {
    await createQuote();
    ({ answer } = await call("GET", "/loan-quotes"));
  }
}

const SORT_MESSAGE = "sort must be Id, Amount, AnnualRate, TermMonths, or MonthlyPayment, with an optional leading -.";
const PAGE_MESSAGE = "page must be a whole number of 1 or more.";
const PAGE_SIZE_MESSAGE = "pageSize must be a whole number from 1 to 100.";

test("list answers with an array of quotes", async () => {
  const { status, answer } = await call("GET", "/loan-quotes");
  assert.equal(status, 200);
  assert.ok(Array.isArray(answer.Quotes));
});

test("the default page holds ten quotes", async () => {
  await ensureQuotes(10);
  const { answer } = await call("GET", "/loan-quotes");
  assert.equal(answer.Page, 1);
  assert.equal(answer.PageSize, 10);
  assert.equal(answer.Quotes.length, 10);
});

test("creating a quote raises the total count by one", async () => {
  const { answer: before } = await call("GET", "/loan-quotes");
  await createQuote();
  const { answer: after } = await call("GET", "/loan-quotes");
  assert.equal(after.TotalCount, before.TotalCount + 1);
});

test("the second page holds the next quotes", async () => {
  await ensureQuotes(20);
  const { answer: first } = await call("GET", "/loan-quotes?page=1&pageSize=10");
  const { answer: second } = await call("GET", "/loan-quotes?page=2&pageSize=10");
  assert.equal(second.Page, 2);
  assert.equal(second.Quotes.length, 10);
  const firstIds = new Set(first.Quotes.map((quote) => quote.Id));
  assert.ok(second.Quotes.every((quote) => !firstIds.has(quote.Id)));
});

test("a page past the end is empty", async () => {
  const { answer } = await call("GET", "/loan-quotes");
  const { status, answer: later } = await call("GET", `/loan-quotes?page=${Math.floor(answer.TotalCount / 10) + 2}`);
  assert.equal(status, 200);
  assert.deepEqual(later.Quotes, []);
  assert.equal(later.TotalCount, answer.TotalCount);
});

test("a page below one answers 400", async () => {
  const { status, answer } = await call("GET", "/loan-quotes?page=0");
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, [PAGE_MESSAGE]);
});

test("a page size below one answers 400", async () => {
  const { status, answer } = await call("GET", "/loan-quotes?pageSize=0");
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, [PAGE_SIZE_MESSAGE]);
});

test("a page size of one hundred is the largest allowed", async () => {
  await ensureQuotes(101);
  const { status, answer } = await call("GET", "/loan-quotes?pageSize=100");
  assert.equal(status, 200);
  assert.equal(answer.PageSize, 100);
  assert.equal(answer.Quotes.length, 100);
});

test("a page size above one hundred answers 400", async () => {
  const { status, answer } = await call("GET", "/loan-quotes?pageSize=101");
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, [PAGE_SIZE_MESSAGE]);
});

test("a page with more after it has a next link", async () => {
  await ensureQuotes(11);
  const { answer } = await call("GET", "/loan-quotes?page=1&pageSize=10");
  assert.equal(answer.Next, "/loan-quotes?page=2&pageSize=10");
});

test("following the next link reaches the next page", async () => {
  await ensureQuotes(11);
  const { answer: first } = await call("GET", "/loan-quotes?pageSize=10");
  const { status, answer: second } = await call("GET", first.Next);
  assert.equal(status, 200);
  assert.equal(second.Page, 2);
});

test("the next link keeps the sort", async () => {
  await ensureQuotes(11);
  const { answer } = await call("GET", "/loan-quotes?sort=Amount&pageSize=10");
  assert.equal(answer.Next, "/loan-quotes?sort=Amount&page=2&pageSize=10");
});

test("the last page has no next link", async () => {
  const { answer: first } = await call("GET", "/loan-quotes?pageSize=10");
  const last = Math.floor((first.TotalCount + 9) / 10);
  const { answer } = await call("GET", `/loan-quotes?page=${last}&pageSize=10`);
  assert.equal(answer.Next, null);
});

const CURSOR_START = "00000000-0000-0000-0000-000000000000";
const AFTER_BLANK_MESSAGE = "after must be the Id of a quote, not blank.";
const AFTER_PAGE_MESSAGE = "after can't be used with page. Send only the Next address to move through the list.";
const AFTER_SORT_MESSAGE = "after works only in Id order. Leave out sort, or use sort=Id.";

test("a cursor returns quotes after the given id in id order", async () => {
  const { answer } = await call("GET", `/loan-quotes?after=${CURSOR_START}&pageSize=5`);
  const ids = answer.Quotes.map((quote) => quote.Id);
  assert.equal(ids.length, 5);
  assert.deepEqual(ids, [...ids].sort((a, b) => a.localeCompare(b)));
  assert.equal(answer.Page, null);
});

test("the cursor next link continues without repeats", async () => {
  await ensureQuotes(12);
  const { answer: first } = await call("GET", `/loan-quotes?after=${CURSOR_START}&pageSize=5`);
  const { answer: second } = await call("GET", first.Next);
  assert.equal(second.Quotes.length, 5);
  assert.ok(second.Quotes[0].Id > first.Quotes[first.Quotes.length - 1].Id);
});

test("walking with next visits every quote once", async () => {
  await ensureQuotes(30);
  let { answer } = await call("GET", `/loan-quotes?after=${CURSOR_START}&pageSize=7`);
  const total = answer.TotalCount;
  const seen = [];
  for (;;) {
    seen.push(...answer.Quotes.map((quote) => quote.Id));
    if (answer.Next === null) break;
    ({ answer } = await call("GET", answer.Next));
  }
  assert.equal(seen.length, total);
  assert.equal(new Set(seen).size, total);
});

test("after with page answers 400", async () => {
  const { status, answer } = await call("GET", `/loan-quotes?after=${CURSOR_START}&page=2`);
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, [AFTER_PAGE_MESSAGE]);
});

test("after with a sort answers 400", async () => {
  const { status, answer } = await call("GET", `/loan-quotes?after=${CURSOR_START}&sort=Amount`);
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, [AFTER_SORT_MESSAGE]);
});

test("a blank after answers 400", async () => {
  const { status, answer } = await call("GET", "/loan-quotes?after=");
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, [AFTER_BLANK_MESSAGE]);
});

test("sort by amount puts the smallest first", async () => {
  const { answer } = await call("GET", "/loan-quotes?sort=Amount");
  const amounts = answer.Quotes.map((quote) => quote.Amount);
  assert.deepEqual(amounts, [...amounts].sort((a, b) => a - b));
});

test("sort by negative amount puts the largest first", async () => {
  const { answer } = await call("GET", "/loan-quotes?sort=-Amount");
  const amounts = answer.Quotes.map((quote) => quote.Amount);
  assert.deepEqual(amounts, [...amounts].sort((a, b) => b - a));
});

test("ties are broken by id", async () => {
  await createQuote(999999);
  await createQuote(999999);
  const { answer } = await call("GET", "/loan-quotes?sort=-Amount&pageSize=100");
  const ids = answer.Quotes.filter((quote) => quote.Amount === 999999).map((quote) => quote.Id);
  assert.ok(ids.length >= 2);
  assert.deepEqual(ids, [...ids].sort((a, b) => a.localeCompare(b)));
});

test("an unknown sort answers 400", async () => {
  const { status, answer } = await call("GET", "/loan-quotes?sort=Nope");
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, [SORT_MESSAGE]);
});
